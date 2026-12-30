using System.Diagnostics;
using System.IO.Pipes;
using System.Net;
using System.Text.Json;

namespace WidgetsForUniGetUI
{
    /// <summary>
    /// Thrown when there is no running UniGetUI session to talk to.
    /// </summary>
    internal class UniGetUINotRunningException : Exception
    {
        public UniGetUINotRunningException(string message, Exception? inner = null) : base(message, inner) { }
    }

    /// <summary>
    /// Client for UniGetUI's local automation API (/uniget/v1), which replaced the old
    /// /widgets/v1 API. See https://github.com/Devolutions/UniGetUI/blob/main/docs/IPC.md
    /// </summary>
    internal static class UniGetUIIpcClient
    {
        private const string API_ROOT = "/uniget/v1";
        private const int TRANSPORT_NAMED_PIPE = 1;
        private const int PIPE_CONNECT_TIMEOUT_MS = 5000;
        private static readonly TimeSpan RequestTimeout = TimeSpan.FromMinutes(2);

        private record Session(string Token, int ProcessId, DateTimeOffset PersistedAt, int Transport, int TcpPort, string PipeName);

        public static async Task<Package[]> GetUpdates()
        {
            string json = await Send(HttpMethod.Get, "/packages/updates");
            using JsonDocument document = JsonDocument.Parse(json);

            return document.RootElement.EnumerateArray()
                .Select(update => new Package(
                    name: GetString(update, "name"),
                    id: GetString(update, "id"),
                    version: GetString(update, "version"),
                    newVersion: GetString(update, "newVersion"),
                    source: GetString(update, "source"),
                    managerName: GetString(update, "manager")))
                .ToArray();
        }

        public static Task UpdatePackage(Package package) =>
            Send(HttpMethod.Post, "/packages/update",
                ("packageId", package.Id),
                ("manager", package.ManagerName),
                ("packageSource", package.Source),
                ("wait", "false"));

        public static Task UpdateAllPackages() =>
            Send(HttpMethod.Post, "/packages/update-all");

        public static Task UpdateAllPackagesForManager(string manager) =>
            Send(HttpMethod.Post, "/packages/update-manager", ("manager", manager));

        private static async Task<string> Send(HttpMethod method, string path, params (string Key, string Value)[] parameters)
        {
            // The token changes every time UniGetUI starts, so the session is looked up on each request
            Session session = FindSession()
                ?? throw new UniGetUINotRunningException("No running UniGetUI session was found");

            string query = "?token=" + Uri.EscapeDataString(session.Token);
            foreach ((string key, string value) in parameters)
                query += $"&{key}={Uri.EscapeDataString(value)}";

            using HttpClient client = CreateHttpClient(session);
            using HttpRequestMessage request = new(method, API_ROOT + path + query);

            HttpResponseMessage response;
            try
            {
                response = await client.SendAsync(request);
            }
            catch (HttpRequestException ex)
            {
                throw new UniGetUINotRunningException("Could not connect to UniGetUI: " + ex.Message, ex);
            }

            using (response)
            {
                string content = await response.Content.ReadAsStringAsync();
                if (response.StatusCode == HttpStatusCode.Unauthorized)
                    throw new UnauthorizedAccessException("UniGetUI rejected the session token");
                if (!response.IsSuccessStatusCode)
                    throw new InvalidOperationException($"{path} failed with code {(int)response.StatusCode}: {content}");
                return content;
            }
        }

        private static HttpClient CreateHttpClient(Session session)
        {
            SocketsHttpHandler handler = new() { UseProxy = false };
            bool usePipe = session.Transport == TRANSPORT_NAMED_PIPE;

            if (usePipe)
            {
                handler.ConnectCallback = async (_, cancellationToken) =>
                {
                    NamedPipeClientStream pipe = new(".", session.PipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
                    try
                    {
                        await pipe.ConnectAsync(PIPE_CONNECT_TIMEOUT_MS, cancellationToken);
                        return pipe;
                    }
                    catch
                    {
                        pipe.Dispose();
                        throw;
                    }
                };
            }

            return new HttpClient(handler)
            {
                BaseAddress = new Uri(usePipe ? "http://localhost/" : $"http://localhost:{session.TcpPort}/"),
                Timeout = RequestTimeout,
            };
        }

        /// <summary>
        /// Each UniGetUI session registers itself in a json file. Files of sessions that have
        /// ended may be left behind, so the newest one whose process still runs is used.
        /// </summary>
        private static Session? FindSession()
        {
            string directory = Path.Join(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "UniGetUI", "Configuration", "IpcApiEndpoints");

            if (!Directory.Exists(directory))
                return null;

            List<Session> sessions = [];
            foreach (string file in Directory.GetFiles(directory, "*.json"))
            {
                try
                {
                    using JsonDocument document = JsonDocument.Parse(File.ReadAllText(file));
                    JsonElement root = document.RootElement;
                    sessions.Add(new Session(
                        GetString(root, "token"),
                        root.GetProperty("processId").GetInt32(),
                        root.GetProperty("persistedAtUtc").GetDateTimeOffset(),
                        root.GetProperty("transport").GetInt32(),
                        root.GetProperty("tcpPort").GetInt32(),
                        GetString(root, "namedPipeName")));
                }
                catch (Exception ex)
                {
                    Logger.Log($"Ignoring unreadable UniGetUI session file {Path.GetFileName(file)}: {ex.Message}");
                }
            }

            return sessions
                .OrderByDescending(session => session.PersistedAt)
                .FirstOrDefault(session => IsProcessRunning(session.ProcessId));
        }

        private static bool IsProcessRunning(int processId)
        {
            try
            {
                using Process process = Process.GetProcessById(processId);
                return true;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        private static string GetString(JsonElement element, string property) =>
            element.TryGetProperty(property, out JsonElement value) && value.ValueKind == JsonValueKind.String
                ? value.GetString() ?? ""
                : "";
    }
}

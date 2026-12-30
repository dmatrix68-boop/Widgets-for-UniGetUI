using System.Diagnostics;
using System.Timers;
using WidgetsForUniGetUI.Templates;

namespace WidgetsForUniGetUI
{

    internal class WingetUIConnector
    {
        public event EventHandler<UpdatesCheckFinishedEventArgs>? UpdateCheckFinished;

        private bool update_cache_is_valid = false;
        private Package[] cached_updates = new Package[0];

        private System.Timers.Timer CacheExpirationTimer = new();

        // Maps each widget to the id UniGetUI's API uses for its package manager
        public Dictionary<string, string> WidgetSourceReference = new()
        {
            {Widgets.All, ""},
            {Widgets.Winget, "winget"},
            {Widgets.Scoop, "scoop"},
            {Widgets.Chocolatey, "chocolatey"},
            {Widgets.Pip, "pip"},
            {Widgets.Npm, "npm"},
            {Widgets.Dotnet, "dotnet-tool"},
            {Widgets.PowerShell5, "winps"},
            {Widgets.PowerShell7, "pwsh"},
            {Widgets.Cargo, "cargo"},
            {Widgets.Vcpkg, "vcpkg"},
            {Widgets.MsStore, "msstore"}
        };

        public WingetUIConnector()
        {
            CacheExpirationTimer.Elapsed += OnCacheExpire;
            CacheExpirationTimer.Interval = 15000;
        }

        public void ResetConnection()
        {
            ResetCachedUpdates();
        }

        public void ResetCachedUpdates()
        {
            cached_updates = new Package[0];
            update_cache_is_valid = false;
        }


        public void OnCacheExpire(object? source, ElapsedEventArgs? e)
        {
            ResetCachedUpdates();
            Logger.Log("Updates expired");
            CacheExpirationTimer.Stop();
        }

        async public void GetAvailableUpdates(GenericWidget Widget, bool DeepCheck = false)
        {
            Logger.Log("BEGIN GetAvailableUpdates(). Widget.Name=" + Widget.Name + ", DeepCheck=" + DeepCheck.ToString());
            UpdatesCheckFinishedEventArgs result = new(Widget);
            string AllowedSource = WidgetSourceReference[Widget.Name];
            Package[] found_updates;

            // Get fresh updates from the host if cached ones are not valid

            if (!update_cache_is_valid || DeepCheck)
            {
                try
                {
                    Logger.Log("GetAvailableUpdates: BEGIN retrieving updates from the host");

                    new Template_LoadingPage(Widget).UpdateWidget();

                    Logger.Log("Fetching updates from server");
                    cached_updates = await UniGetUIIpcClient.GetUpdates();
                    update_cache_is_valid = true;
                    CacheExpirationTimer.Stop();
                    CacheExpirationTimer.Start();
                    Logger.Log("GetAvailableUpdates: SUCCESS checking for updates successfully");
                }
                catch (Exception ex)
                {
                    Logger.Log("GetAvailableUpdates: ABORTED checking for updates: An exception was thrown.");
                    result.ErrorReason = ex switch
                    {
                        UniGetUINotRunningException => "NO_WINGETUI",
                        UnauthorizedAccessException => "UNAUTHORIZED",
                        _ => "CANNOT_FETCH_UPDATES: " + ex.Message
                    };
                    result.Succeeded = false;
                    if (UpdateCheckFinished != null)
                        UpdateCheckFinished(this, result);
                    Logger.Log("Failed to fetch updates!");
                    Logger.Log(ex);
                    Logger.Log("END of GetAvailableUpdates()");
                    return;
                }
            }

            // Handle the updates and return only the requested ones.

            try
            {
                Logger.Log("GetAvailableUpdates: BEGIN parsing updates");
                found_updates = cached_updates;

                Package[] valid_updates = new Package[found_updates.Length];

                int skippedPackages = 0;

                for (int i = 0; i < found_updates.Length; i++)
                {
                    if ((AllowedSource == "" && found_updates[i].ManagerName != "") || (AllowedSource != "" && AllowedSource == found_updates[i].ManagerName))
                    {
                        Logger.Log($"\"{found_updates[i].ManagerName}\"");
                        valid_updates[i - skippedPackages] = found_updates[i];
                    }
                    else
                        skippedPackages++;
                }

                Package[] updates = new Package[found_updates.Length - skippedPackages];
                for (int i = 0; i < found_updates.Length - skippedPackages; i++)
                    updates[i] = valid_updates[i];

                result.Updates = updates;
                result.Count = found_updates.Length - skippedPackages;
                result.Succeeded = true;
                result.ErrorReason = "";
                if (UpdateCheckFinished != null)
                    UpdateCheckFinished(this, result);
                Logger.Log("GetAvailableUpdates: SUCCESS parsing updates.");
                Logger.Log("END of GetAvailableUpdates()");
                return;

            }
            catch (Exception ex)
            {
                Logger.Log("GetAvailableUpdates: ABORT parsing updates due to an exception thrown.");
                result.ErrorReason = "CANNOT_PROCESS_UPDATES: " + ex.Message;
                result.Succeeded = false;
                if (UpdateCheckFinished != null)
                    UpdateCheckFinished(this, result);
                Logger.Log("Failed to process updates!");
                Logger.Log(ex);
                Logger.Log("END of GetAvailableUpdates()");
                return;
            }
        }

        public void OpenWingetUI()
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "unigetui://showUniGetUI",
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Logger.Log(ex.ToString());
                ResetConnection();
            }
        }

        public void ViewOnWingetUI()
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "unigetui://showUpdatesPage",
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Logger.Log(ex.ToString());
                ResetConnection();
            }
        }

        async public void UpdatePackage(Package package)
        {
            try
            {
                cached_updates = cached_updates.Where((val, idx) => val != package).ToArray(); // Remove that widget from the current list
                await UniGetUIIpcClient.UpdatePackage(package);
            }
            catch (Exception ex)
            {
                Logger.Log(ex.ToString());
                ResetConnection();
            }
        }

        async public void UpdateAllPackages()
        {
            try
            {
                await UniGetUIIpcClient.UpdateAllPackages();
            }
            catch (Exception ex)
            {
                Logger.Log(ex.ToString());
                ResetConnection();
            }
        }

        async public void UpdateAllPackagesForSource(string source)
        {
            try
            {
                await UniGetUIIpcClient.UpdateAllPackagesForManager(source);
            }
            catch (Exception ex)
            {
                Logger.Log(ex.ToString());
                ResetConnection();
            }
        }
    }

    public class Package
    {
        public string Name { get; set; }
        public string Id { get; set; }
        public string Version { get; set; }
        public string NewVersion { get; set; }
        public string Source { get; set; }
        public string ManagerName { get; set; }
        public string Icon { get; set; }

        public Package(string name, string id, string version, string newVersion, string source, string managerName)
        {
            Name = name;
            Id = id;
            Version = version;
            NewVersion = newVersion;
            Source = source;
            ManagerName = managerName;
            Icon = "https://marticliment.com/resources/widgets/package_color.png"; // The API does not list icons
        }
    }

    public class UpdatesCheckFinishedEventArgs : EventArgs
    {
        public Package[] Updates { get; set; }
        public int Count { get; set; }
        public bool Succeeded { get; set; }
        public GenericWidget widget { get; set; }
        public string ErrorReason { get; set; } = "";

        public UpdatesCheckFinishedEventArgs(GenericWidget widget)
        {
            Updates = new Package[0];
            this.widget = widget;
        }
    }
}

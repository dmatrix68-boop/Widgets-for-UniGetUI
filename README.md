# <img src="https://raw.githubusercontent.com/marticliment/WingetUI/main/media/icon.png" height="40">Widgets for UniGetUI (formerly WingetUI)

> [!NOTE]
> This is a fork of [Devolutions/Widgets-for-UniGetUI](https://github.com/Devolutions/Widgets-for-UniGetUI), which has been discontinued.
> It makes the widgets work again with current UniGetUI versions, where the original ones only show
> *"Could not communicate with UniGetUI"*. See the [changelog](CHANGELOG.md) for details.

This repository contains the code of a set of Windows Widgets that can be used to interact with UniGetUI (formerly WingetUI). The widgets can be displayed on the **Windows Widgets** pane and/or on **Dev Home**.

Please note that the widgets are **ONLY** compatible with Windows 10 and 11

## Compatibility

| Widgets version | UniGetUI version |
| --- | --- |
| 0.9.2 (this fork) | 2026.1.10 or newer (tested with 2027.1.0) |
| 0.9.1 and older (original) | Older versions, up to the removal of the `/widgets/v1` API |

The **Microsoft Store** widget requires UniGetUI 2027.1.0 or newer. With older versions it always reports that there are no updates.

UniGetUI must be running in the background for the widgets to work.

## Features

Currently, the widgets allow viewing available updates, updating specific packages, and bulk-updating everything. A widget for each Package Manager is available, as well as a widget that will list every available package without source distinction.

Supported package managers: WinGet, Microsoft Store, Scoop, Chocolatey, Pip, npm, .NET Tool, PowerShell 5.x, PowerShell 7.x, Cargo and vcpkg.

## Installation
1. Uninstall the original *Widgets for UniGetUI*, if it is installed. The fork is a separate package, so widgets have to be pinned again.
2. Download the `.msix` and `.cer` files from the [latest release](https://github.com/dmatrix68-boop/Widgets-for-UniGetUI/releases/latest).
3. The package is signed with a self-signed certificate, which Windows has to trust first. Run this in PowerShell **as administrator**, in the download folder:
   ```powershell
   Import-Certificate -FilePath .\Widgets-for-UniGetUI.cer -CertStoreLocation Cert:\LocalMachine\TrustedPeople
   ```
   Only do this if you trust this repository: Windows will then accept any package signed with this certificate.
4. Open the `.msix` file and install it. If Windows reports a missing dependency, install the [Windows App Runtime 1.6](https://learn.microsoft.com/windows/apps/windows-app-sdk/downloads-archive) (x64) first.
5. Open the Windows Widgets board and add the UniGetUI widgets.

The [releases of the original project](https://github.com/Devolutions/Widgets-for-UniGetUI/releases) do not contain the fixes of this fork and do not work with current UniGetUI versions. The original widgets are no longer available from the Microsoft Store.

## Screenshots

<img src="https://github.com/user-attachments/assets/87d0f263-b43f-4220-ade1-2af54581c7c0" width=800px></img>

<img src="https://github.com/user-attachments/assets/43a2fcae-420d-4c5d-a25b-9e6dd974221e" width=400px></img>
<img src="https://github.com/user-attachments/assets/5c21fa2a-19c3-4e4c-82d5-342efe5c250f" width=400px></img>

## More Screenshots:
<details>
<img src="src/Package/Images/WidgetCovers/winget_dark.png" width=400px></img>
<img src="src/Package/Images/WidgetCovers/winget_light.png" width=400px></img>

<img src="src/Package/Images/WidgetCovers/msstore_dark.png" width=400px></img>
<img src="src/Package/Images/WidgetCovers/msstore_light.png" width=400px></img>

<img src="src/Package/Images/WidgetCovers/scoop_dark.png" width=400px></img>
<img src="src/Package/Images/WidgetCovers/scoop_light.png" width=400px></img>

<img src="src/Package/Images/WidgetCovers/choco_dark.png" width=400px></img>
<img src="src/Package/Images/WidgetCovers/choco_light.png" width=400px></img>

<img src="src/Package/Images/WidgetCovers/pip_dark.png" width=400px></img>
<img src="src/Package/Images/WidgetCovers/pip_light.png" width=400px></img>

<img src="src/Package/Images/WidgetCovers/npm_dark.png" width=400px></img>
<img src="src/Package/Images/WidgetCovers/npm_light.png" width=400px></img>

<img src="src/Package/Images/WidgetCovers/dotnet_dark.png" width=400px></img>
<img src="src/Package/Images/WidgetCovers/dotnet_light.png" width=400px></img>

</details>
<br><br>

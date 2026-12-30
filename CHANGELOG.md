# Changelog

Changes made in this fork of [Devolutions/Widgets-for-UniGetUI](https://github.com/Devolutions/Widgets-for-UniGetUI).
For version 0.9.1 and older, see the [original releases](https://github.com/Devolutions/Widgets-for-UniGetUI/releases).

## 0.9.2 - 2026-12-30

Requires UniGetUI 2026.1.10 or newer. Tested with UniGetUI 2027.1.0.

### Added

- New widget: **Microsoft Store updates**. Requires UniGetUI 2027.1.0 or newer, the first version with a separate
  Microsoft Store package manager.

### Fixed

- Widgets no longer get stuck on *"Could not communicate with UniGetUI"* with current UniGetUI versions
  ([Devolutions/UniGetUI#4888](https://github.com/Devolutions/UniGetUI/issues/4888)).
- Widgets reconnect on their own after UniGetUI has been restarted.
- Package names and error messages with quotes or other special characters no longer break a widget.
- The MSIX package can be built again: four logo images now have the required dimensions.

### Changed

- The widgets now use UniGetUI's new local API (`/uniget/v1`, over a named pipe by default) instead of the
  removed `/widgets/v1` API on `localhost:7058`. UniGetUI versions that only offer the old API are no longer supported.
- The package has its own identity and is signed with a self-signed certificate. It does not replace the original
  package: uninstall that one first and pin the widgets again.

### Known issues

- All packages show the same generic icon, because the new API does not include icons in its list of updates.

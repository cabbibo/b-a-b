# Steam builds

In Unity: **Bird Island > Build Helper**. Pick a build, then **Build**, **Upload** or **Build + Upload**.

| Build   | Folder                 | Steam branch | Password  |
|---------|------------------------|--------------|-----------|
| Debug   | `Builds/SteamDebug/`   | `debug`      | `debug`   |
| Demo    | `Builds/SteamDemo/`    | default      | none      |
| Release | `Builds/SteamRelease/` | `release`    | `release` |

- **Strip For Build** (on by default) leaves out whatever in `Resources` / `StreamingAssets` the ticked scenes
  don't use, and puts it all back after the build. **Bird Island > Strip For Build (Dry Run)** lists what goes.
  If Unity dies mid-build, **Bird Island > Restore Stripped Build Assets** puts things back. See `Assets/Editor/BuildStrip.cs`.
- Debug is a development build. Game code can check `#if BUILD_DEBUG` / `BUILD_DEMO` / `BUILD_RELEASE`.
- Uploading runs `upload.bat <type>`, which runs `steamcmd` with `app_build_<type>.vdf`. `steamcmd.exe`
  (Steamworks SDK, `sdk\tools\ContentBuilder\builder`) must be on PATH.
- Debug and release uploads go live on their branch straight away. Steam doesn't allow uploads to set the
  **default** branch live, so after a demo upload, set it live by hand in Steamworks > SteamPipe > Builds.

## One-time setup in Steamworks

In App Admin > SteamPipe > Builds, click **Create new app branch** twice:
- `debug`, with password `debug`
- `release`, with password `release`

Then publish the change. Players get in through Steam > game Properties > Betas > enter the password.

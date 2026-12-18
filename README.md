# ZZZ Mod Launcher

A personal one-click mod manager for Zenless Zone Zero, sourcing mods from Nexus Mods
(not GameBanana) and launching through XXMI (the 3Dmigoto-based injector most ZZZ
character/texture mods are built for).

## How it works

- **Browse tab** — searches Nexus for mods in the configured game domain. Clicking
  "Open on Nexus" opens the mod's page in your default browser.
- **On the Nexus mod page** — click the green **Mod Manager Download** button. That
  fires an `nxm://` link which Windows hands straight to this app (once registered,
  see below), with a temporary download token — this works on a free Nexus account,
  not just Premium, because the token only exists after a real logged-in browser click.
- **This app** then resolves that link via the Nexus API, downloads the archive,
  unpacks it into your XXMI `Mods` folder as its own subfolder, and it shows up in
  the **Mods tab** immediately.
- **Mods tab** — toggle any installed mod on/off (renames its folder with a
  `DISABLED_` prefix, same convention XXMI itself understands) or uninstall it, and
  a **Launch** button to start the XXMI launcher with everything in place.

## First-time setup

1. **Settings tab**:
   - Paste your Nexus API key (Nexus account → Settings → API Keys → request a
     *Personal API Key*, free tier is fine).
   - Set the Nexus **game domain** slug this launcher should search/download from.
   - Set your XXMI **Mods** folder path and the **XXMI launcher executable** path.
   - Click **Save**, then **Validate key** to confirm it works.
2. Click **Register nxm:// handler** once — this points Windows' `nxm://` protocol
   at this app (stored under `HKCU\Software\Classes\nxm`, no admin rights needed).
3. Go to Nexus in your browser, find a mod, click **Mod Manager Download** — it
   should land back in this app and install automatically.

## Building

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download) on Windows.

```
build.bat
```

Output lands in `dist\ZzzModLauncher.exe` (self-contained single-file build, no
separate .NET runtime install needed on the machine that runs it).

For day-to-day development, `dotnet run --project src\ZzzModLauncher` works too.

## Notes

- Downloading mods automatically from a free Nexus account is only possible through
  the `nxm://` click-through flow above — Nexus's API only hands back a silent,
  no-browser-needed download link for Premium accounts. That's a Nexus-side
  limitation, not something this app can route around.
- This is a personal tool, not affiliated with HoYoverse, Nexus Mods, or the XXMI
  project.

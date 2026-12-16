# FloatingGlucose
FloatingGlucose is a Windows program that shows your current blood glucose live on your desktop.

This is a fork of [dabear/FloatingGlucose](https://github.com/dabear/FloatingGlucose) with a simpler, minimal look: a small rounded box that shows only your glucose value and a trend arrow. Everything else from the original (data sources, alarms, settings) still works.

## Screenshot
![FloatingGlucose minimal look](floatingglucose.png)

## What you see
* **The value and a trend arrow.** Arrows show the direction and speed of change: ⇈ ↑ ↗ → ↘ ↓ ⇊.
* **Colour shows your range.** Green is in range, yellow is at a warning level, red is urgent. The same colours are used when the data is stale.
* **"Stale"** appears when the last reading is too old, and **"N/A"** when no data could be fetched.
* **More detail is in the notification area icon.** Hover over it to see the value, the change since the last reading and how long ago it was taken.

## Window options
These are on the **Advanced** tab of the settings dialog:

| Option | What it does |
| --- | --- |
| Always show on top of other windows | Keeps the box above other windows. On by default. |
| Click-through | Mouse clicks pass through the box to whatever is behind it. Use the notification area icon to reach settings while this is on. |
| Lock window position | Stops the box from being moved or resized by accident. |
| Start with Windows | Starts FloatingGlucose when you sign in to Windows. |

You can also set the window's opacity, its scale and the refresh interval on the same tab.

## Moving and resizing
* Drag the box to move it.
* Drag any edge or corner to resize it. The text scales smoothly and the size is remembered.
* Both are disabled while **Lock window position** is on.

## Installation
This fork does not publish releases. To get it, build it from source (see below).

The original program's installer is still available from the [upstream releases page](https://github.com/dabear/FloatingGlucose/releases/), but it installs the original look, not this one.

## Building from source
You need Windows and Visual Studio 2022 (the free Community edition is fine) with the **.NET desktop development** workload, which includes the .NET Framework 4.8 targeting pack.

1. Clone the repository with its submodule:
   ```powershell
   git clone --recurse-submodules https://github.com/DarynHM/FloatingGlucose.git
   ```
2. Go into the cloned folder (the rest of the commands run from here):
   ```powershell
   cd FloatingGlucose
   ```
3. Restore the NuGet packages:
   ```powershell
   & "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" FloatingGlucose.sln -t:restore -p:RestorePackagesConfig=true
   ```
4. Build the app:
   ```powershell
   & "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" FloatingGlucose\FloatingGlucose.csproj -p:Configuration=Debug -p:PostBuildEvent=
   ```
5. Run `FloatingGlucose\bin\Debug\FloatingGlucose.exe`.

`-p:PostBuildEvent=` skips the original author's post-build step, which code-signs the exe and builds the installer. That step needs their signing certificate and Inno Setup, so it fails on other machines.

The restore step may warn that the ShareClientDotNet submodule uses an old Newtonsoft.Json. That project is not built: the app compiles the submodule's source files itself and uses Newtonsoft.Json 13.

If you plan to turn on **Start with Windows**, run the exe from the folder you want to keep it in: the startup entry remembers where it was started from. Only one copy of FloatingGlucose runs at a time; starting it again while it is running does nothing.

## Plugins
- **Dexcom Share**, by Bjørn Inge Vikhammermo. Connects to Dexcom Share servers (US and non-US) to fetch glucose data.
- **Nightscout**, by Bjørn Inge Vikhammermo. The original: fetches glucose from your Nightscout site.

## Running the program
Double-click the app. The first time, a settings dialog asks which data source (plugin) to connect to.

## Nice to know
* Right-click the box or the notification area icon to open the menu. From there you can open settings, reload, open your Nightscout site, snooze sound alarms or quit.
* If **Click-through** is on, the box ignores the mouse, so use the notification area icon instead.

## Debugging
Having trouble with crashes, or the display not updating? Turn on exception logging to stderr (on the Advanced tab of settings, or in the config file), then run the program from the command line:

```powershell
cd "C:\Program Files (x86)\FloatingGlucose"
.\FloatingGlucose.exe 2> glucose_log.txt
```

Then open glucose_log.txt. If you built it yourself, run it from your `bin\Debug` folder instead.

## Settings files
You can change all settings from inside the application. If you still need to open the config files directly, they are in either of these places:

* The folder containing FloatingGlucose.exe: open FloatingGlucose.exe.config
* %localappdata%\Bjorns_opensource_utils: find user.config

Values in user.config override the ones in FloatingGlucose.exe.config.

**Start with Windows** is not stored in these files. It is an entry named FloatingGlucose under `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`.

## Credits
The display font is [Monaspace Neon](https://github.com/githubnext/monaspace) by GitHub, under the SIL Open Font License 1.1. See [README_attributions.txt](FloatingGlucose/README_attributions.txt) for this and the other credits.

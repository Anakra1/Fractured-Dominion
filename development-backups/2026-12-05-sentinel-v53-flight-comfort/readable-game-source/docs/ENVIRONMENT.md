# Development environment inventory

Inspected 27 November 2026. Existing projects were left in place. New source, tools, packages and saves are under this project on G:.

| Component | Observed state |
| --- | --- |
| OS | Windows 11, build 22631, x64 |
| .NET SDK | 8.0.420, 9.0.315, 10.0.202 installed |
| .NET runtime | net8, net9 and net10 installed; ASP.NET Core runtimes present |
| Git | Available at C:/Program Files/Git/cmd/git.exe; repository initialised locally |
| Godot | No executable on PATH or under G:/Codex before setup; installed official 4.5.2 stable .NET locally under tools/engine |
| Blender | G:/Blender/blender.exe present with 5.2 data directory; not required for current procedural meshes |
| GPU | Godot graphical run reports NVIDIA GeForce GTX 1660 SUPER, OpenGL 3.3 Compatibility, driver 616.64 |
| SQLite | Microsoft.Data.Sqlite NuGet dependency and native runtime loaded successfully in Godot smoke test |
| PostgreSQL | Not required or configured for local slice; future deployment dependency |
| ASP.NET Core chat host | v0.1.1 runs a net8.0 loopback development host; real HTTP and Godot panel roundtrip verified |
| Visual Studio | Installation directory detected; exact workload inventory not needed for CLI build |

Target libraries use net8.0. Engine is pinned rather than tracking an unverified newest release. Official archive: https://godotengine.org/download/archive/4.5.2-stable/ . Engine binaries and NuGet packages are excluded from Git and can be restored by the setup/launch scripts. Configurable launcher cache and temporary paths point into this project. System-wide SDK installations remain unchanged.

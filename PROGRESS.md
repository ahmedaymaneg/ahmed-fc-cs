# AHMED FC (C#) — build state

Toolchain (all local, in /workspace):
- Godot 4.7.2 mono: /workspace/tools/Godot_v4.7.2-stable_mono_linux_x86_64/Godot_v4.7.2-stable_mono_linux.x86_64
- .NET 8 SDK: /workspace/dotnet (project currently targets net9.0 for the CI export; local build needs a matching SDK)
- Run a sim smoke test: DOTNET_ROOT=/workspace/dotnet PATH=/workspace/dotnet:$PATH dotnet build && xvfb-run -a $GODOT --path . --headless -- --simtest
- Screenshot: xvfb-run -a $GODOT --path . -- --shot  (writes /tmp/godot-shot.png)

Repo: github.com/ahmedaymaneg/ahmed-fc-cs (push with /workspace/push2.sh "message")
CI: .github/workflows/android.yml — installs Godot mono + templates + .NET + android workload, imports, builds, exports, uploads and publishes a release.

Status: engine ported and verified (Sim, SimStep, SimAi, Data: 24 teams, attributes, subs, set pieces, through/lob/finesse). Sim test: ~2.5 goals/match, possession 47-59%.

Remaining:
1. Fix the export: the last CI run showed two configuration errors — the "C#/.NET experimental" line plus "ETC2/ASTC texture compression is required". Added textures/vram_compression/import_etc2_astc=true to project.godot; re-run CI to confirm the APK builds.
2. Game presentation: MatchView (Godot _Draw port of the pitch, players, ball, HUD, touch controls, camera, replay), UI screens in Arabic RTL with the Cairo font, procedural audio (AudioStreamGenerator), save/load with ConfigFile.
3. Local verification screenshots at 900x414 landscape, then deliver the APK to main.

## CI status (updated)
APK export chain now reaches gradle. Fixed in order: ETC2/ASTC import setting, android build template extraction into res://android/build,
version marker at res://android/.build_version with content "4.7.2.stable.mono", JDK 17 for gradle (the runner's default JDK 25 breaks Gradle 8.11).
Latest run: waiting on the JDK-17 fix. If gradle succeeds, the APK lands in the release.

## Local state
- `dotnet build` (net8.0) works; xvfb run renders the match (see shot.png).
- MatchView: pitch, stripes, lines, goals, players (kit, shorts, head, chevron, number, shadow), ball with trail and spin, scoreboard, goal banner, replay recording.
- Still to do: touch controls (joystick + 5 buttons), match pause/full-time panels, menus (title, quick, squad, tournament groups, career, history, settings, about) with Arabic RTL, and wiring Main to drive them.

## MILESTONE: real .NET APK built (run 51784993007, commit 689832a5)
APK 97 MB, arm64, contains lib/arm64-v8a/libmonosgen-2.0.so + assets/.godot/mono/publish/arm64/AhmedFC.dll + GodotSharp.dll.
Root cause of the earlier "standard" (no C#) APK: GodotTools' export plugin returns the "dotnet" feature only when
File.Exists(ProjectSlnPath) -> AhmedFC.sln was missing. Adding the .sln (Debug/Release/ExportDebug/ExportRelease) fixed it.
Also needed: JDK 17 for gradle (runner default JDK 25 breaks Gradle 8.11).

## Remaining work
- Screens: title fits now (verify), quick/squad/tour/career/history/settings/about verified by screenshot; match screen + touch pad + pause/subs/result not yet screenshotted.
- Polish: quick-screen chips are a bit narrow ("دقيقتان" clipped), header/subtitle spacing.
- Then: final CI run, download APK, report to parent with the file.

## Current state (commit 267b6d4)
Screens verified by screenshot: title, quick match, tournament (4 groups), result, match (pitch + players + touch pad).
Fixed: missing `case Scr.Match` in Build (match screen was blank), duplicate AddChild(_page), result screen null sim, Arabic group letters.
Added: Android back button, no mouse-from-touch emulation, best-player line on result, closer camera.
Pending verification: squad / career / history / settings / about / pause+subs panels on a real device.

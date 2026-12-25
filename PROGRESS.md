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

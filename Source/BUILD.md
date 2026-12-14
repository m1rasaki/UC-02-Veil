# Building Veil

The distribution ZIP is sufficient to fly. This folder is for editing and local verification.

## Artwork

Veil.blend opens in Blender 5.3 and contains the 61 exterior meshes and 105 internal meshes and packed textures with a studio camera and lights. It is an editable visual export. The Unity geometry source is Editor/VeilBuild.cs. Editing the Blender scene alone does not rebuild the Unity meshes.

The four maps in ../Surface are 1536 × 2048. Alloy contains sRGB base color. Relief contains tangent-space normals. Finish stores metallic in red, ambient occlusion in green, the roughness reference in blue and Unity smoothness in alpha. Flux carries the emissive mask. The editor repacks normal X in alpha for the Windows texture format, compresses the textures and generates mipmaps. To inspect the skeleton in Blender, enable the Inner lattice collection and hide Armor. The hull uses shared projected UVs for a continuous pattern across independent parts. Upper and lower surfaces share details. Small end caps can stretch the pattern at close range.

## Blueprinter bundle

Use a separate prepared Blueprinter Editor project. The build used Unity 2022.3.62f2, the Blueprinter Editor package e67f8c0dae and locally generated 0.34.2 placeholders. See https://github.com/nikkorap/NOBlueprinter-Editor for project setup. Do not distribute game exports.

1. Copy ../Surface into the project root under the name VeilMaps. To recreate the four PNGs use Python with NumPy and Pillow and run Surface.py from the source folder.
2. Copy Editor/VeilBuild.cs into Assets/Editor. Ensure Assets/Blueprinter/Mods/Veil does not already exist. The builder refuses to overwrite it.
3. Run Unity in batch mode with -projectPath pointing at the project, -executeMethod VeilBuild.Run and -quit. The editor writes the bundle to VeilExport. Inspect the log and confirm the output file exists. Blueprinter resolves the references to the game at load time.
4. To modify an existing generated prefab, use the Blueprinter Mod Builder to rebuild it after edits.

## Runtime

Run Build.ps1 -Game "path to Nuclear Option" from PowerShell with the .NET SDK installed. It compiles Plugin.cs and Effect.cs to ../Veil.dll against the local Managed and BepInEx/core libraries. Use that DLL alongside the .nobp.

Probe.cs is an optional offline test harness, excluded from the release. Build.ps1 -Probe additionally produces VeilLab.dll here. Use only in a dedicated disposable test copy. It starts Free Flight automatically, spawns a plane, overrides control inputs for the test, exercises systems, records flight views and exits the game. It also spawns one separate native AI aircraft. After the player tests it requests 3x simulation speed for up to 90 additional simulated seconds. Never install VeilLab.dll for normal play. Tests on a local copy may still share the game's per-user settings.


## Runtime settings

The bundle retains its 20 g base setting. Before the first spawn the required DLL applies the 25 g aircraft rating, matching fly-by-wire target and reduced input smoothing to Veil only. The automatic pulse uses the native charge indicator during its cooldown. The game's actual power supply remains available for the repulsor system.

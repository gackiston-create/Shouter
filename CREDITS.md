# Credits and licences

No paid asset has been purchased for this project.

## Human character generation

- **Human character data:** MakeHuman, CC0 1.0.
- **Generator code:** 3d-gen-TU, MIT licence; repository commit pinned to `3d78dcad462feeeb64db7fe667a7c34105a10a45`.
- **Project use:** one generated tactical humanoid source, currently used for the enemy prototype. Full v7 player-body/first-person reuse and quality acceptance remain incomplete.
- The generator's source and licence files are checked out in CI from the pinned upstream repository; character textures/assets are generated from its CC0 data source.

## User-provided weapon

- **M4 Carbine model:** supplied by the project owner. The original source bundle is retained and the FBX is imported into Unity. This project does not claim a third-party licence for the user-provided asset.

## Legacy fallback source

- **Free Classic Weapons Pack** by Stein Games, CC0 1.0: https://steingames.itch.io/free-classic-weapons-pack
- This is referenced by the legacy M4A1 fallback conversion script only. The current build detects the user-provided M4 Carbine and skips downloading/using that fallback.

## Engine and render pipeline

- Unity 6000.3.31f1.
- Universal Render Pipeline 17.3.0, installed through the Unity Package Manager.
- Blender 5.2.5 LTS is provisioned in CI for source-art processing.

## Project-authored work

- Bodycam lens shader, blue-noise texture generation, colour grading, movement/weapon logic, environment generation, impact mesh pool, M4 audit tooling and gameplay scripts are authored in this repository.
- Runtime procedural textures and generated sounds are project-authored.

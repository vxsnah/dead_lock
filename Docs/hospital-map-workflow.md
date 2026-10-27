# Hospital map — how several people work on one building

The playable hospital lives in **one** scene:

`Assets/Maps/Hospital/HospitalMap.unity`

Do not place map geometry in `Assets/Scenes/SampleScene.unity` (Unity’s sample lighting scene) or in vendor demos such as `Abandoned_Asylum/Show.unity`. Those files will keep getting overwritten by packages and by other work.

## Hierarchy

```
Hospital
  Lighting/
  Floors/
    Floor1/     → instance of Prefabs/Floor1.prefab
    Floor2/     → instance of Prefabs/Floor2.prefab
    Basement/   → instance of Prefabs/Basement.prefab
  Archive/      → instance of Prefabs/Archive.prefab
                 (renamed from Section_Pending)
```

Edit **your floor prefab**, not a dump of loose objects in the shared scene. Prefab instances stay nested in `HospitalMap`. Further wings should be new prefabs under `Hospital/`, not a second competing scene.

## Naming

| What | Name |
|------|------|
| Playable scene | `HospitalMap.unity` |
| Floor / wing prefab | `Floor1`, `Floor2`, `Basement`, later `Archive` / `WingName` |
| Authoring snapshots | `Source_Floors12.unity`, `Source_Basement.unity`, `Source_Archive.unity` (read-only history) |
| Original floors scene from git | `Assets/больница.unity` |

Use ASCII folder names under `Assets/Maps/`. Cyrillic scene names are easy to lose in tools and diffs.

## Git

- One person, one prefab (or one additive scene) per branch. Merge prefabs; avoid merging two dirty copies of `HospitalMap.unity` unless you have Unity’s YAML merge tool configured (this repo already sets `merge=unityyamlmerge` on `.unity` / `.prefab` in `.gitattributes`).
- **Do not hand-merge unrelated scene YAML.** If two people edited `SampleScene` or the same `.unity` file, pick one scene as the winner and re-instance prefabs instead of stitching YAML.
- Large meshes/textures already go through **Git LFS** (`filter=lfs` on `.fbx`, `.png`, …). Keep using LFS for new archive meshes; do not commit 100+ MB binaries as regular git objects.
- Pull before you prefab-apply. Nested prefabs make “I overwrote your floor” the default Git conflict — talk before force-pushing map branches.

## Archive (integrated 2026-10-27)

Unpacked from `~/MyProjects/dead_lock/SampleScene_map_transfer` (do **not** copy that folder’s `Assets/Scenes/SampleScene.unity` over the project sample scene).

- Map work: `Source_Archive.unity` (copy of the archive SampleScene; ~496 instances, mostly `Map1stFloor`, plus `пол` / `потолок`, surgery props, `Tower_A`).
- Unique pack: `Assets/Mesh/` (ruined tower FBX/prefabs/materials). Abandoned Asylum GUIDs already matched; that library was not overwritten.
- Prefab: `Prefabs/Archive.prefab` instanced at `Hospital/Archive`.

`Hospital/Archive` parent offset:

`(-610.38, -1.97, -1580.01)`

That matches **all-child world centroids** to Floor1 (`(-607.25, 0.36, -1583.60)`). Archive was authored near the origin (`пол` / tiles around XZ 0). Window barriers sit near Y = 0 with Floor1 walls; the `пол` group is ~1.6 m below the VNB floor plates. Footprints were not authored together. Tweak the `Archive` parent only.

Do not invent extra rooms. The zip/`SampleScene_map_transfer` unpack folder is a transfer kit, not a second Unity project root — leave it out of git.

## Alignment used for Basement (2026-10-27)

Floors 1–2 were authored around world `(-607, 0..3, -1584)`.
Basement was authored around `(-2, 0.7, -11)`.

`Hospital/Floors/Basement` parent offset applied:

`(-604.82, -3.73, -1572.83)`

That matches **centroids** (XZ) and drops the basement by about one 3 m storey (`Y = -3` minus basement centroid Y). Footprints were **not** authored together; stairs may not meet. Tweak the `Basement` parent only — do not bake a new offset into every child.

Floor split: objects with world `Y < 1.5` → Floor1, else Floor2.

## Opening the map

Open `Assets/Maps/Hospital/HospitalMap.unity` in the Editor. Leave `SampleScene` as the URP sample. Keep `MCP_Test_Cube` (and any other MCP probes) out of `HospitalMap`.

## Materials / URP

This project uses **URP**. Built-in `Standard` shaders render magenta. Asylum `.mat` files were replaced with the URP versions from `SampleScene_map_transfer` (same GUIDs, textures unchanged). VNB Home Set palettes were upgraded with Unity’s Built-in→URP material upgrader. `Map1stFloor.fbx` is remapped to `Map1stFloor.mat` / `MapFrame.mat` so archive floor tiles use albedo maps instead of empty FBX stubs.

If new pack materials come in pink: convert to `Universal Render Pipeline/Lit` (or copy the archive `.mat` with the matching `.meta` GUID). Do not leave `Standard` on map prefabs.

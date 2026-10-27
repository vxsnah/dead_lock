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
  Section_Pending/   empty — drop the future archive section here
```

Edit **your floor prefab**, not a dump of loose objects in the shared scene. Prefab instances stay nested in `HospitalMap`, so a later archive unpacks as another child (`Section_Pending` or a new `Floors/WingX` prefab), not as a second competing scene.

## Naming

| What | Name |
|------|------|
| Playable scene | `HospitalMap.unity` |
| Floor / wing prefab | `Floor1`, `Floor2`, `Basement`, later `Archive` / `WingName` |
| Authoring snapshots | `Source_Floors12.unity`, `Source_Basement.unity` (read-only history) |
| Original floors scene from git | `Assets/больница.unity` |

Use ASCII folder names under `Assets/Maps/`. Cyrillic scene names are easy to lose in tools and diffs.

## Git

- One person, one prefab (or one additive scene) per branch. Merge prefabs; avoid merging two dirty copies of `HospitalMap.unity` unless you have Unity’s YAML merge tool configured (this repo already sets `merge=unityyamlmerge` on `.unity` / `.prefab` in `.gitattributes`).
- **Do not hand-merge unrelated scene YAML.** If two people edited `SampleScene` or the same `.unity` file, pick one scene as the winner and re-instance prefabs instead of stitching YAML.
- Large meshes/textures already go through **Git LFS** (`filter=lfs` on `.fbx`, `.png`, …). Keep using LFS for new archive meshes; do not commit 100+ MB binaries as regular git objects.
- Pull before you prefab-apply. Nested prefabs make “I overwrote your floor” the default Git conflict — talk before force-pushing map branches.

## Adding the future archive

The archive files are **not in the repo yet**. When they arrive:

1. Import the archive under `Assets/Maps/Hospital/Archive/` (or a pack folder the archive already uses).
2. Make **one prefab** for that section (`Prefabs/Archive.prefab` or `Prefabs/WingName.prefab`).
3. Instance it under `Hospital/Section_Pending` (rename the parent when the section has a real name).
4. Align with a parent transform. Record the offset in this file. Do not invent missing rooms.

Do not wait for the archive to “finish” the other floors. Empty `Section_Pending` is intentional.

## Alignment used for Basement (2026-10-27)

Floors 1–2 were authored around world `(-607, 0..3, -1584)`.
Basement was authored around `(-2, 0.7, -11)`.

`Hospital/Floors/Basement` parent offset applied:

`(-604.82, -3.73, -1572.83)`

That matches **centroids** (XZ) and drops the basement by about one 3 m storey (`Y = -3` minus basement centroid Y). Footprints were **not** authored together; stairs may not meet. Tweak the `Basement` parent only — do not bake a new offset into every child.

Floor split: objects with world `Y < 1.5` → Floor1, else Floor2.

## Opening the map

Open `Assets/Maps/Hospital/HospitalMap.unity` in the Editor. Leave `SampleScene` as the URP sample. Keep `MCP_Test_Cube` (and any other MCP probes) out of `HospitalMap`.

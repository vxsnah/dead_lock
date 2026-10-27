# Hospital map — how several people work on one building

Playable glue (do not edit YAML to place props):

`Assets/Maps/Hospital/HospitalMap.unity`

Each floor/wing is a **prefab** plus an **owner scene**. Edit those. The glue scene instances the prefabs; changing `Floor1.prefab` does not rewrite `HospitalMap.unity`.

Do not place map geometry in `Assets/Scenes/SampleScene.unity` or vendor demos (`Abandoned_Asylum/Show.unity`, pack demo scenes).

## Hierarchy (glue)

```
Hospital
  Lighting/
  Floors/
    Floor1/     → Prefabs/Floor1.prefab
    Floor2/     → Prefabs/Floor2.prefab
    Basement/   → Prefabs/Basement.prefab
  Archive/      → Prefabs/Archive.prefab
```

## Owner files (edit these)

| Owner scene | Prefab | In glue already? |
|-------------|--------|------------------|
| `Sections/Floor1.unity` | `Prefabs/Floor1.prefab` | yes |
| `Sections/Floor2.unity` | `Prefabs/Floor2.prefab` | yes |
| `Sections/Basement.unity` | `Prefabs/Basement.prefab` | yes |
| `Sections/Archive.unity` | `Prefabs/Archive.prefab` | yes |
| `Sections/Section_Template.unity` | (empty) | no — duplicate for a new wing |

Catalog: `Assets/Maps/Hospital/HospitalSectionCatalog.asset`.

### Editor menus (`Deadlock.Map.Editor`)

**Deadlock → Hospital Map**

- **Open Glue Scene (HospitalMap)** — playable view. Do not dump new rooms here.
- **Open Section / Floor1** (etc.) — your scene only. Prefab-apply when done.
- **Load Extra Sections Additive** — opens glue, then `EditorSceneManager.OpenScene(..., Additive)` for catalog rows with `loadAdditivelyOnGlue` and **not** `alreadyInGlueScene` (avoids duplicating Floor1–Archive).
- **Create Section From Template** — copies `Section_Template.unity`, appends a catalog row (`alreadyInGlueScene = false`, `loadAdditivelyOnGlue = true`). New geometry lives in that scene/prefab; glue YAML stays untouched.
- **Rebuild Owner Scenes From Prefabs** — regenerates `Sections/*.unity` from prefabs. Does not write `HospitalMap.unity`.

Runtime extras: `Deadlock.Map.HospitalSectionLoader` + catalog. Do **not** add it to HospitalMap for floors already in glue. Use it on a bootstrap object, or rely on the editor additive menu. Play-mode additive scenes must be listed in File → Build Settings.

Play / editor API:

```csharp
EditorSceneManager.OpenScene("Assets/Maps/Hospital/HospitalMap.unity", OpenSceneMode.Single);
EditorSceneManager.OpenScene("Assets/Maps/Hospital/Sections/Section_New.unity", OpenSceneMode.Additive);

SceneManager.LoadScene("Assets/Maps/Hospital/Sections/Section_New.unity", LoadSceneMode.Additive);
```

## Naming

| What | Name |
|------|------|
| Glue scene | `HospitalMap.unity` (locked merge) |
| Owner scene | `Sections/<Id>.unity` |
| Floor / wing prefab | `Floor1`, `Floor2`, `Basement`, `Archive`, later `WingName` |
| Authoring snapshots | `Source_*.unity` (read-only history) |

ASCII names under `Assets/Maps/`.

## Git / how merge works

- **One owner per prefab and its section scene.** Two people on `Floor1.prefab` will conflict; two people on Floor1 vs Basement will not.
- **Do not commit edits to `HospitalMap.unity`** for furniture. `.gitattributes` sets `merge=ours` on that file and on `Source_*.unity`, so glue wins if someone merges a dirty copy. Add a new wing via catalog + additive scene instead.
- Other `*.unity` / `*.prefab` request `merge=unityyamlmerge`. Point Git at Unity’s tool once per machine (Linux path on this PC):

```
git config merge.unityyamlmerge.name "Unity YAML merge"
git config merge.unityyamlmerge.driver "'/home/algoapi/Unity/Hub/Editor/6000.4.7f1/Editor/Data/Tools/UnityYAMLMerge' merge -p %O %A %B %L %P"
```

- **Do not hand-merge unrelated scene YAML.** If two people touched the same glue scene, keep ours and re-instance from prefabs.
- LFS: `*.fbx`, `*.png`, `*.tga`, `*.psd` already use `filter=lfs`. New archive meshes go through LFS.
- Keep map PRs and gameplay PRs on different files when you can. Code lives in asmdefs — see `Docs/code-collab.md`.

## Assemblies

| Assembly | Folder |
|----------|--------|
| `Deadlock.Gameplay.Runtime` | `Assets/Code/Gameplay/` |
| `Deadlock.Map.Runtime` | `Assets/Code/Map/` |
| `Deadlock.Map.Editor` | `Assets/Code/Map/Editor/` |

## Archive (integrated 2026-10-27)

Unpacked from `~/MyProjects/dead_lock/SampleScene_map_transfer` (do **not** copy that folder’s SampleScene over the project sample).

- `Source_Archive.unity`, `Prefabs/Archive.prefab` at `Hospital/Archive`
- `Assets/Mesh/` tower pack (LFS)
- Archive parent offset: `(-610.38, -1.97, -1580.01)` (centroids vs Floor1)

## Alignment used for Basement (2026-10-27)

`Hospital/Floors/Basement` parent: `(-604.82, -3.73, -1572.83)`

Floor split at authoring time: world `Y < 1.5` → Floor1, else Floor2.

## Materials / URP

URP project. Built-in `Standard` is magenta. Asylum mats came from the archive as URP Lit (same GUIDs). VNB palettes were upgraded to URP Lit. `Map1stFloor.fbx` remaps to `Map1stFloor.mat` / `MapFrame.mat`.

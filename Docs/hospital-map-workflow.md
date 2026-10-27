# Hospital map — how several people work on one building

This is the workflow that shipped on `cursor/hospital-map-unified-d533`. Glue geometry, prefabs, and textures are **not** edited as part of collab infra.

## Glue vs owner files

Playable glue (do **not** place props by editing this YAML):

`Assets/Maps/Hospital/HospitalMap.unity`

`.gitattributes` sets `merge=ours` on that file. Furniture goes in a **prefab** and its **owner scene**. Changing `Prefabs/Floor1.prefab` does not rewrite `HospitalMap.unity`.

Do not put map work in `Assets/Scenes/SampleScene.unity` or vendor demos (`Abandoned_Asylum/Show.unity`, pack demos).

### Glue hierarchy (already instanced — do not duplicate additively)

```
Hospital
  Lighting/
  Floors/
    Floor1/     → Prefabs/Floor1.prefab
    Floor2/     → Prefabs/Floor2.prefab
    Basement/   → Prefabs/Basement.prefab   parent offset (-604.82, -3.73, -1572.83)
  Archive/      → Prefabs/Archive.prefab    parent offset (-610.38, -1.97, -1580.01)
```

### Owner scenes (edit these)

| Owner scene | Prefab | Catalog flags (as shipped) |
|-------------|--------|----------------------------|
| `Sections/Floor1.unity` | `Prefabs/Floor1.prefab` | `alreadyInGlueScene`, **not** `loadAdditivelyOnGlue` |
| `Sections/Floor2.unity` | `Prefabs/Floor2.prefab` | same |
| `Sections/Basement.unity` | `Prefabs/Basement.prefab` | same; `glueParentOffset` as above |
| `Sections/Archive.unity` | `Prefabs/Archive.prefab` | same; `glueParentOffset` as above |
| `Sections/Section_Template.unity` | empty `SectionRoot` + `_README` | duplicate for a **new** wing |

Catalog asset: `Assets/Maps/Hospital/HospitalSectionCatalog.asset`  
(`glueScenePath` → HospitalMap, `templateScenePath` → Section_Template). Floor1–Archive ship with `owner: unassigned`.

**Load Extra Sections Additive does nothing for Floor1–Archive** — they are already in glue. Additive load is only for later catalog rows with `loadAdditivelyOnGlue` and not `alreadyInGlueScene`.

## Deadlock menus (shipped)

Assembly `Deadlock.Map.Editor` → Unity menu **Deadlock → Hospital Map**:

| Menu item | What it does |
|-----------|----------------|
| Open Glue Scene (HospitalMap) | `EditorSceneManager.OpenScene` glue, single |
| Open Section → Floor1 / Floor2 / Basement / Archive | Opens that `Sections/<Id>.unity` only |
| Load Extra Sections Additive | Opens glue, then additive-opens catalog extras (not Floor1–Archive) |
| Create Section From Template | Copies `Section_Template.unity`, appends catalog row: `alreadyInGlueScene = false`, `loadAdditivelyOnGlue = true`, `glueParentOffset = 0`. Glue YAML unchanged. Default prefab path `Prefabs/<Id>.prefab` (set it when the prefab exists). |
| Rebuild Owner Scenes From Prefabs | Recreates `Sections/*.unity` from prefabs at `glueParentOffset`. **Does not write HospitalMap.** |
| Ensure Catalog Asset | Creates/fills `HospitalSectionCatalog.asset` if missing |

Runtime extras: `Deadlock.Map.HospitalSectionLoader` (`loadOnAwake`, same catalog filters). Do **not** put it on HospitalMap for floors already in glue. Play-mode additive scenes must be in File → Build Settings.

```csharp
EditorSceneManager.OpenScene("Assets/Maps/Hospital/HospitalMap.unity", OpenSceneMode.Single);
EditorSceneManager.OpenScene("Assets/Maps/Hospital/Sections/Section_New.unity", OpenSceneMode.Additive);
SceneManager.LoadScene("Assets/Maps/Hospital/Sections/Section_New.unity", LoadSceneMode.Additive);
```

## Git / how merge works

- **One owner per prefab + matching `Sections/<Id>.unity`.** Floor1 vs Basement PRs do not collide.
- **`merge=ours`** (do not three-way-merge these):
  - `Assets/Maps/Hospital/HospitalMap.unity`
  - `Assets/Maps/Hospital/Source_Floors12.unity`
  - `Assets/Maps/Hospital/Source_Basement.unity`
  - `Assets/Maps/Hospital/Source_Archive.unity`
- Other `*.unity` / `*.prefab` use `merge=unityyamlmerge` (`.gitattributes` macro). Configure the driver once per machine; on this PC:

```
git config merge.unityyamlmerge.name "Unity YAML merge"
git config merge.unityyamlmerge.driver "'/home/algoapi/Unity/Hub/Editor/6000.4.7f1/Editor/Data/Tools/UnityYAMLMerge' merge -p %O %A %B %L %P"
```

- Do not hand-merge unrelated scene YAML. New wing = template + catalog, not a glue YAML stitch.
- LFS: `*.fbx`, `*.png`, `*.tga`, `*.psd` (`filter=lfs`).
- Gameplay vs map assemblies: `Docs/code-collab.md`.

## Assemblies (shipped)

| Assembly | Folder | Notes |
|----------|--------|--------|
| `Deadlock.Gameplay.Runtime` | `Assets/Code/Gameplay/` | References Map.Runtime. `GameplayAssembly` is an empty marker. |
| `Deadlock.Map.Runtime` | `Assets/Code/Map/` | Catalog + `HospitalSectionLoader`. autoReferenced. |
| `Deadlock.Map.Editor` | `Assets/Code/Map/Editor/` | Menus. `includePlatforms: Editor`. References Map.Runtime. |

## History on this PR (map already unified — do not re-author)

- Floors 1–2 from `sozdal-bolnitsy-pervie-2-etaja` (`больница.unity` / `Source_Floors12.unity`). SampleScene dump reverted.
- Basement from `Basement` (`Show_Assets` → `Source_Basement.unity`).
- Archive from `SampleScene_map_transfer` (`Source_Archive.unity`, `Assets/Mesh/`). Do not copy that kit’s SampleScene over the project sample.
- URP: asylum `.mat` GUIDs from the archive; VNB palettes upgraded to URP Lit; `Map1stFloor.fbx` remapped to `Map1stFloor.mat` / `MapFrame.mat`.

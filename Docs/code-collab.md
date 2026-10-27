# Code collab (Deadlock)

Shipped on `cursor/hospital-map-unified-d533`. Gameplay and map art use different assemblies so PRs do not fight over `HospitalMap.unity`. Collab infra did **not** change glue geometry, transforms, or textures.

## Assemblies (as in the repo)

| Assembly | Path | References | What goes here |
|----------|------|------------|----------------|
| `Deadlock.Gameplay.Runtime` | `Assets/Code/Gameplay/` | `Deadlock.Map.Runtime` | Player, AI, UI. `GameplayAssembly.cs` is an empty marker today. |
| `Deadlock.Map.Runtime` | `Assets/Code/Map/` | (none) | `HospitalSectionCatalog`, `HospitalSectionLoader`. autoReferenced. |
| `Deadlock.Map.Editor` | `Assets/Code/Map/Editor/` | `Deadlock.Map.Runtime` | **Deadlock → Hospital Map** menus. Editor-only (`includePlatforms: Editor`). |

Do not drop gameplay scripts under `Assets/Maps/` or vendor packs. Map YAML stays in `Assets/Maps/Hospital/`.

## Map files vs code files

- **Map owners:** one prefab + `Assets/Maps/Hospital/Sections/<Id>.unity`. Catalog: `HospitalSectionCatalog.asset`. Floor1–Archive are already in glue (`alreadyInGlueScene`); do not additive-load them on top of HospitalMap.
- **New wing:** Deadlock → Hospital Map → Create Section From Template (sets `loadAdditivelyOnGlue`). Do not edit HospitalMap YAML.
- **Code owners:** `Assets/Code/**` only. C# uses `diff=csharp`.

## Git merge (shipped `.gitattributes`)

`merge=ours` (glue / snapshots — first parent wins, no YAML stitch):

- `Assets/Maps/Hospital/HospitalMap.unity`
- `Assets/Maps/Hospital/Source_Floors12.unity`
- `Assets/Maps/Hospital/Source_Basement.unity`
- `Assets/Maps/Hospital/Source_Archive.unity`

All other `*.unity` / `*.prefab` request `merge=unityyamlmerge`. Driver (this PC):

```
git config merge.unityyamlmerge.driver "'/home/algoapi/Unity/Hub/Editor/6000.4.7f1/Editor/Data/Tools/UnityYAMLMerge' merge -p %O %A %B %L %P"
```

Never commit map work into `Assets/Scenes/SampleScene.unity`. Do not hand-merge unrelated scene YAML.

Keep map-prefab PRs and gameplay PRs on different files when you can.

Menus, additive load, and catalog flags: `Docs/hospital-map-workflow.md`.

## Unity MCP (IvanMurzak)

The project pulls `com.ivanmurzak.unity.mcp` **1.5.0** (plus animation / inputsystem / navigation / probuilder extras) from **OpenUPM**. `Packages/manifest.json` already has the scoped registry `https://package.openupm.com` for `com.ivanmurzak` and `extensions.unity`. After clone, let Unity resolve packages; first import needs network to OpenUPM.

Do **not** commit `.cursor/mcp.json`, MCP server tokens, or `Assets/Plugins/` NuGet dlls. Each machine configures Cursor MCP locally.

# Code collab (Deadlock)

Gameplay and map art are separate assemblies so PRs do not fight over `HospitalMap.unity`.

## Assemblies

| Assembly | Path | What goes here |
|----------|------|----------------|
| `Deadlock.Gameplay.Runtime` | `Assets/Code/Gameplay/` | Player, AI, UI, gameplay systems |
| `Deadlock.Map.Runtime` | `Assets/Code/Map/` | Section catalog, additive scene loader |
| `Deadlock.Map.Editor` | `Assets/Code/Map/Editor/` | `Deadlock/Hospital Map/` menus (Editor-only) |

Do not drop gameplay scripts under `Assets/Maps/` or vendor packs. Map YAML stays in `Assets/Maps/Hospital/`.

## Merge

- **Map owners** work on one prefab / one `Sections/*.unity` per person. Merge those files. `HospitalMap.unity` is glue (`merge=ours` in `.gitattributes`) — do not edit it to place furniture.
- **Code owners** work in `Assets/Code/**`. C# merges normally (`diff=csharp`).
- Do not hand-merge unrelated `.unity` YAML. If Unity YAML Merge is installed, `*.unity` / `*.prefab` already request `merge=unityyamlmerge` (binary at `Editor/Data/Tools/UnityYAMLMerge`).
- Never commit work into `Assets/Scenes/SampleScene.unity`.

PRs: keep map-prefab PRs separate from gameplay PRs when you can. Same branch is fine if files do not overlap.

See `Docs/hospital-map-workflow.md` for additive sections and Git LFS.

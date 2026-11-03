HospitalMap.unity is the glue / playable hospital scene. Do not dump new rooms into it or into SampleScene.

Edit owner files instead:
  Prefabs/Floor1, Floor2, Basement, Archive, ToiletKitchen
  Sections/<same name>.unity
  Deadlock → Hospital Map menus
  HospitalSectionCatalog.asset

New wing: Deadlock → Hospital Map → Create Section From Template (additive; glue YAML stays put).

Source_*.unity are history snapshots. Docs/hospital-map-workflow.md and Docs/code-collab.md.

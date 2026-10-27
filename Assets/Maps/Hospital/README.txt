HospitalMap.unity is the one playable hospital scene.

Prefabs/Floor1, Floor2, Basement, Archive — edit these, then pull the instance in HospitalMap.

Hospital/Archive — SampleScene_map_transfer (Map1stFloor wing + tower). Offset in Docs/hospital-map-workflow.md.

Source_Floors12.unity  = snapshot of sozdal-bolnitsy-pervie-2-etaja (Assets/больница.unity)
Source_Basement.unity  = snapshot of Basement branch (was dumped into Abandoned_Asylum/Show_Assets.unity)
Source_Archive.unity   = snapshot of SampleScene_map_transfer/Assets/Scenes/SampleScene.unity

Do not paste archive SampleScene over Assets/Scenes/SampleScene.unity.

Vendor demos (Show.unity, Map_Hosp1.unity, VNB demo, Mesh/Ruined Tower.unity) are not the team map.

See Docs/hospital-map-workflow.md for offsets, naming, LFS, and why not to merge scene YAML by hand.

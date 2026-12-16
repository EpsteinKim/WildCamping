# Hand-drawn map and hot stone: handover (2026-12-16)

Branch `worktree-agent-a8671a28f847801b5`, main merged up to cc26e72. Two feature commits (map, stone), small fixes after them.

## Done
- Map: second spread of the notebook (N opens, E turns over, N closes). Code in Assets/Scripts/Map: Chart (what is known, saved as part "map"), Pencil (strokes), SketchMap (drawing, looking), Marks (place drawings).
- A new place adds itself from Start or Awake: `SketchMap.Place("산속 온천", transform.position, Marks.Spring, reach: 30, seen: 600);`. `Marks.Spring` exists already.
- Stone: Assets/Scripts/Camp/HotStone.cs (hands, looks), Camp/Cooking/Platter.cs (what lies on it, saved as part "stone"). Heat is in FireSim (Slab, SlabHeat, SlabWet), flanks in CookingSim.Lie.
- `-campcheck` games quit at the first exception and after 180 s; check_polish.sh and check_camp.sh also kill them after 200 s.

## Left, in order
1. Read the last run: Logs/polish/last, last-stone, last-map (report-*.txt). It checks the fixes of the newest code commit: the name 정상 inside the page, fingertips over the stone while slices are fetched, pot stages 1 and 2 within 3 minutes.
2. Put the two lines into WorldBuilder.Build and rebuild the world. Generated files (Assets/World/stone_*, camp_slab, camp_fillet) are not committed.
3. When the hot spring is on main, add its one line above. It was not there yet.

## WorldBuilder.Build
After `BoatBuilder.Add(player, ground);` and before SaveScene:

    MapBuilder.Add(player, ground);
    StoneBuilder.Add(player, ground);

## Checks
- `Tools/unity.sh MapCheck.Logic "LOGIC CHECKED"`: tests of map, stone, cooking, pot, save.
- `Tools/unity.sh MapCheck.Run "MAP CHECKED"`: draws the map without a game, to Logs/map.
- `Tools/unity.sh MapCheck.Trial "TRIAL BUILT"`, then `APP=Trial Tools/check_polish.sh <new name> stone stone2 map map2 stoneeat`. stone2 and map2 need the stage before them under the same name.

## Known faults
- Stick turning is not made, only fingers. The stone cannot be taken off the fire again. Cutting a fish into two fillets is not shown.
- Fingertip bones came up to 9 mm under the stone's top on mushroom slices, before the newest fix.
- FrameCheck stage 4 says WRONG twice about "the first words": it walks off before the 16 s of Frame.FirstSight are over. Not from this work.
- The polish stage `minutes` plays longer than 3 minutes and will now be cut off.
- Nobody has played it by hand; sound was not listened to; frame time was not measured.

## Pictures (Logs/polish in this worktree, not in git)
final/map-1-empty.jpg, final/map-2-first-day.jpg, final/map-3-everywhere.jpg, final/map-4-old-save.jpg, final/cold.jpg, final/hot.jpg, final/half-done.jpg, final/done.jpg, final/eat-0-06.jpg, final/eat-2-06.jpg

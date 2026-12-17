# SFK map research (for the tile-grid cursor and scanner)

Root of all paths below: `game-source/Assembly-CSharp/` in this repo.
Short prefixes: `SFK/` = `SuperFantasyKingdom/`, `Clk/` = `SuperFantasyKingdom.Clickable/`, `Bld/` = `SuperFantasyKingdom.Buildings/`, `UI/` = `SuperFantasyKingdom.UI/`, `Spw/` = `SuperFantasyKingdom.Spawner/`.

Items marked **VERIFY** depend on scene or prefab data that is not in code; check them in the rig with `POST /eval`.

---

## 1. World geometry

### Tilemaps
Only two `Tilemap`s are referenced in code. Both are serialized on `RaceManager`, one set per race scene:
- `roadTilemap` (SFK/RaceManager.cs:121, getter `GetRoadTilemap()` :605). This is also the **walkability and speed map**.
- `fogTilemap` (:124, `GetFogTilemap()` :590) plus its `fogTilemapRenderer` (:127).
- Water, windy and windy-background exist only as `TilemapRenderer`s (:130, :133, :136), used for shaders (WeatherWind.cs:58-59). **No ground, water or cliff tilemap is read by game logic.** Water and cliffs are known only as "no road tile" (see below).

### World units per tile
- **One tile is one world unit.** `PathManager` uses integer world coordinates directly as road-tilemap cell coordinates: `roadTilemap.GetTile(new Vector3Int(i, j, 0))` over `cellBounds` (SFK/PathManager.cs:99-130), and `GetTileKey(Mathf.RoundToInt(pos.x), Mathf.RoundToInt(pos.y))` (:267-270). Paths come back as world points at integer coordinates (:225, :248). Wagons step tile by tile (SFK/Wagon.cs:115-130).
- Art is 16 px per unit: zoom level 1 sets `pixelPerfectCamera.assetsPPU = 16`, and higher levels use 32, 48, 64, 96 or 128 (SFK/GameCamera.cs:406-479).
- **VERIFY** the cell anchor with `roadTilemap.GetCellCenterWorld(Vector3Int.zero)` and `fogTilemap.cellSize`/`layoutGrid`. Code treats road cell (i,j) as world (i,j). `Witch` samples fog at `WorldToCell(pos - (0, 0.5))` (Clk/Witch.cs:27-29), which hints at a half-unit vertical offset between object pivots and fog cells.

### Road tile values (walk cost)
`PathManager.CreateGrid` (SFK/PathManager.cs:104-131) gives each cell a number:
- No tile → `0`, which is **impassable** (water, cliffs, off map).
- A tile named `X-N` → `N` (`tile.name.Split('-')[1]`). A tile without `-` → 100.
- `CheckNode` (:360-410): a cell is walkable if `0 < N < 106`. Cells with N ≥ 106 are walkable only for walkers allowed off road. Movement cost is `N/5`, and walkers move at speed/(N/100) (SFK/Wagon.cs:52-55, :128). So 100 is normal, lower is faster (stone roads), higher is slower.
- Names look like `Name_<shape>-<speed>`: RoadBuilder splits on `_` and `-` and takes `[1]` as the shape code 1..17 (SFK/RoadBuilder.cs:490, :544-604), while PathManager splits on `-` only and gets the speed. The tile `Roads-105` is a special "no road yet" value: AddRoadButton skips a road whose first cell is `Roads-105` (SFK/RoadBuilder.cs:421). A start tile below 90 means the new road gets upgraded to stone (:248, :298-301).
- Live overrides: `PathManager.GetTileSpeedModifier(x,y)` and `SetTileSpeedModifier` (:282-299). `JobRoad` sets 99 while upgrading a tile (SFK.Jobs/JobRoad.cs:58).
- Portals: `PathManager.RegisterPortal(pos)` (:176) is used by houses and graveyards (BuildingHouse.cs:38, BuildingGraveyard.cs:30, BuildingHouseGenerate.cs:18). Walkers may teleport between registered portals (:328-355).

### Castle position
- It is serialized: `RaceManager.castlePosition` (SFK/RaceManager.cs:427-428), getter `GetCastlePosition()` (:861). On a new run the castle is built there: `CityManager.Instance.Build("Buildings/<Race>Castle", RaceManager.Instance.GetCastlePosition())` (SFK/GameDataManager.cs:108). At run time use `CityManager.Instance.GetCastle()` (SFK/CityManager.cs:635). `GetBaseLocation()` truncates its position to a `Vector2Int` (:630-633, :743-746).
- **VERIFY** the value. Clues from code: on day 1 the camera is put at (0,0,-1) (SFK/RaceManager.cs:441-449) and the King at (0,0) (SFK/King.cs:81-87). The king flag defaults to (-1,-18) (SFK/CityManager.cs:34, SFK/GameDataManager.cs:109). Units with y < -4 count as "in the city" (SFK/InvasionManager.cs, `unitBase.transform.position.y < -4f`). Tab warps the camera to whichever of the castle and (0,6) is farther away (SFK/GameInputManager.cs:375-379). The castle is probably **not** at world (0,0); the mod's 0,0 is a translation.

### Map bounds
- Camera bounds come from `GameCamera.mapRenderer.bounds`, stored in private `m_MapMinX/MaxX/MinY/MaxY` (SFK/GameCamera.cs:79-86). They are clamped in `ClampCamera` (:489-500).
- The pathing bounds are `roadTilemap.cellBounds`, kept in private `PathManager.m_Bounds` (SFK/PathManager.cs:54, :99). Both are reachable through the publicized assembly.
- Battlefield rectangle (by camera centre), used to switch city spells and combat spells: x in (-20, 20), y in (-5, 17) (SFK/SpellManager.cs:257-275).
- Combat zone: `CombatManager.combatZone` is a serialized Vector2 (SFK/CombatManager.cs:21, `GetCombatZone()` :568).

### Fog of war
- `FogOfWarManager` (SFK/FogOfWarManager.cs) uses the fog tilemap. `RemoveFogOfWar(Vector3 position, int facing, int distance = 4)` (:22-26) clears tiles with `m_Fog.SetTile(pos, null)`. It recurses forward, left and right of `facing` (0=N, 1=E, 2=S, 3=W per Helper.cs:116-130) to depth `distance` (:28-40), which reveals a forward fan.
- **Revealed test:** `fogTilemap.GetTile(fogTilemap.WorldToCell(worldPos)) == null` means revealed. The game itself does this in Clk/Witch.cs:27-29.
- Callers: road building (SFK/RoadBuilder.cs:503-506, uses `road.distance`), wagons on expedition every tile (SFK/Wagon.cs:115-130), voyages (SFK/VoyageStep.cs:37-49, :70-82), the Seer's eye (Clk/BuildingEye.cs:37-40), and the old water arrow.
- Fog is **not saved**. It is rebuilt on load by replaying permanent roads (SFK/RaceDataManager.cs:831-838 → `RoadBuilder.LoadRoads`/`BuildWholeRoad` → `BuildNextRoadPart`).
- At night the fog renderer is only recoloured (SFK/DaytimeManager.cs:126-244).

---

## 2. Town building plots (`BuildingButton`)

- Class: `Clk/BuildingButton.cs`, extends `ClickableSprite`. Public field `BuildingSize size` (:11).
- Enumeration: `RaceManager.GetBuildingButtons()` returns a **Transform** (the container), not a list (SFK/RaceManager.cs:75, :513-516). Iterate its children. The container also holds the outside `BuildingSpotWorld`s: `WorldManager.SpawnRebuild` and `BuildingSpotWorld.Callback` find a spot through `RaceManager.GetBuildingButton(pos)` (SFK/WorldManager.cs:250-258, Clk/BuildingSpotWorld.cs:60-67). So filter by component type.
- Lookup by position: `RaceManager.GetBuildingButton(Vector2 position)` compares exact `Vector2.Equals(child.position)` (SFK/RaceManager.cs:518-528).
- **Empty or occupied:** a plot is empty when its GameObject is **active**.
  - `CityManager.Build(prototype, position)` instantiates the building at exactly the plot position and calls `RemoveBuildingButton(position)`, which does `SetActive(false)` (SFK/CityManager.cs:343-347, :496-503).
  - `RemoveBuilding` calls `EnableBuildingButton(building.transform.position)` (:494, :505-512).
  - `RepairableBuilding.Awake` (damaged veins or church) also hides the plot under it (Clk/RepairableBuilding.cs:24-29).
  - To find the occupant, match a `BuildingCity` in `CityManager.GetBuildings()` or `GetOutposts()` by position.
- **Locked or not yet available:** plots start inactive and are activated when a road reaches them. `RoadBuilder.SearchActivatableBuilding(roadEnd)` sets active any building button at the road end and makes any world building there interactable (SFK/RoadBuilder.cs:395-411, called from :507-510). A road's `gameObjectsToEnable` can also switch things on (:269-288, :512-525). An inactive plot can therefore mean either "occupied" or "not yet reached by a road". To tell them apart, check for a building at that position.
- Plot sizes: `BuildingSize` enum is `Small, Big, Special, Port, Trap, WorldSmall, WorldBig, WorldSpecial, Evolution, None` (Bld/BuildingSize.cs). Town plots use Small, Big, Special, Port and Trap. World spots use WorldSmall, WorldBig, WorldSpecial and Evolution. `RaceManager.GetBuildings(size)` returns `worldBuildingPrototypes` for World* sizes and `buildingPrototypes` otherwise (SFK/RaceManager.cs:489-496). The selection lists only prototypes whose `GetBuildingSize() == size` (UI/UIOverlayBuildingSelection.cs:167).
  - **There is no tile footprint in code.** A plot is a single anchor point; the size is a category. The only size cues are visual: the build puff is scale 1 for Small and 1.5 otherwise (SFK/Helper.cs:574-577), and the selection icon scale is 32 for Small/WorldBig and 24 otherwise (UI/UIOverlayBuildingSelection.cs:200-204, :224). **VERIFY** footprints from each plot's `boxCollider2D.size` (`ClickableSprite.boxCollider2D`, Clk/ClickableSprite.cs:26) or the sprite bounds.
- **Opening building selection:** click → `ClickableSprite.OnPointerClick` (Clk/ClickableSprite.cs:128-150) → `OnClick` (:166-180, which may run a DialogueCollection cutscene first) → `BuildingButton.AfterDialogue` (Clk/BuildingButton.cs:38-61):
  - With no tavern yet: a Big plot offers to build the tavern (`BuildTavern`, :63-70). Other plots show "tavernImpossible".
  - Otherwise: `OverlayManager.Instance.OpenBuildingSelection(gameObject, transform.position, size)` (SFK/OverlayManager.cs:508-519) → `UIOverlayBuildingSelection.GenerateSelection` (UI/UIOverlayBuildingSelection.cs:61-92).
  - The overlay has four tabs: Basic, Industrial (Processing), Special and Military (Buff) (:94-115, :262-290).
  - Each entry is a `Button`. It is non-interactable when `!building.CanBeBuilt()` (kingdom level or cost, Bld/BuildingCity.cs:219-226). Its click calls `ButtonClicked(pos, building)` → `ResourceManager.SpendResources` + `CityManager.Build(building, pos)` (:316-325).
  - `CannotBeClicked` blocks the plot during tutorial forced pause once a tavern and a wood building exist (Clk/BuildingButton.cs:29-36). Base `CannotBeClicked` blocks any click during forced pause (Clk/ClickableSprite.cs:157-164).
- Placed buildings: `BuildingCity : Building : MonoBehaviour` is **not** a ClickableSprite. Clicks go to a sibling `UIBuildingOverlay` component (a ClickableSprite; UI/UIBuildingOverlay.cs:12). `OnClick` (:73-127) handles worship and specialist modes and `BuildingCity.OnClick()`, then `Open()` → `OverlayManager.OverlayVariable(building, buttons, title)` (:182-191). Code opens it with `building.GetComponent<UIBuildingOverlay>().Open(force: true)` (SFK/CityManager.cs:517).
- Name: `Building.GetTitle()` (Bld/Building.cs:50-53); variants add a resource sprite. Size: `BuildingCity.GetBuildingSize()`; type: `GetBuildingType()`. Standing point: `GetPosition()` = position + `standingOffset` (Bld/BuildingCity.cs:228-231).

---

## 3. World outside town

### Classes (ClickableSprite hierarchy, from the decompiled `class X : Y`)
- `ClickableSprite` → `BuildingBoard, BuildingButton, BuildingCloudColor, BuildingSpotWorld, BuildingTutorial, BuildingWorld, Chest, DragItem, Ranker, RepairableBuilding, Sign, Trap, TrapOLD, UIBuildingOverlay, UnitQuest, UnlockKingdomHero, WorldGuestPlaceholder, WorldMarker`
- `BuildingWorld` → `BuildingExperience, BuildingEye, BuildingGuildOld(→BlackMarket), BuildingHospital, BuildingMiniBoss(→BuildingWorldCamp, Giant), BuildingMonsterHunter, BuildingObjectShop(→ItemShop(→Forge, KingdomShop, Tailor, TargetingShop), RelicShop(→AmayaShop), SpellShop, UnitShop(→Guilds, SiegeShop, BuildingWorldPortal)), BuildingPiratesOLD, BuildingQuest(→BuildingDungeon(→BuildingSchool)), BuildingRandomItem, BuildingShop, BuildingSuperPortal, BuildingTrade, BuildingTradingPost, BuildingTrainingGrounds, BuildingUnitDwelling, BuildingWitch, BuildingWizardTower, BuildingWorldGeneral, BuildingWorldGuest(→BuildingGate, GuestBuilder, GuestDemolisher, GuestDoctor, GuestGnomes, GuestMerchant, GuestResearcher, GuestWizard), BuildingWorldMonsterBell, BuildingWorldPirates, BuildingWorldStartingResource(→Witch), BuildingWorldTrapper, BuildingWorldWonder, GloryBuilder, Oracle, RaceUnlockablePlaceholder, UIArrowRoad, UIArrowWaterOLD`
- `WorldMarker` → `Destroyable(→WorldTask), Drop(→DropChest(→DropBossChest(→DropKingdomChest, DropWorkerChest)), DropRelic, DropResource, DropUnit), PermanentReward, WorldApple, WorldEncounter(→WorldHermit, WorldHero, WorldItem, WorldRelic, WorldRewardGiver, WorldSuperMetal, WorldUnit), WorldMonster, WorldResource, WorldSpell`
- `UIBuildingOverlay` → `UIBuildingOverlayFarm, UIBuildingOverlayLumberyard, UIBuildingOverlayVein, UIBuildingWorldOverlay`
- Non-ClickableSprite pointer handlers: `ResourceDeposit` (hover only, SFK/ResourceDeposit.cs:8), `Rebuild` (hover only, SFK/Rebuild.cs), `DroppedShard` (hover **collects**, SFK/DroppedShard.cs:206-209), `PetClickable` (SFK/PetClickable.cs:8), `UIGridButton` (drag and drop, UI/UIGridButton.cs:11).

### Enumerating world things
- `WorldManager.GetBuildingsWorld()` is the list of every `BuildingWorld`, filled by `RegisterWorldBuilding` in `BuildingWorld.Awake/Start` (SFK/WorldManager.cs:152-175, Clk/BuildingWorld.cs:13-25). **It includes the road arrows (`UIArrowRoad`).**
- `RaceManager.GetWorldBuildings()` is the scene container of fixed world buildings (SFK/RaceManager.cs:87, :545). Children are named `"<int x>x<int y>"` (Bld/BuildingResourceWorld.cs:32). They become interactable when a road reaches them (SFK/RoadBuilder.cs:397-402).
- `WorldBuildingSpawner.Instance.transform` children are randomly spawned world buildings, placed at `possiblePositions` (Spw/WorldBuildingSpawner.cs:70-117).
- `WorldResourceSpawner.Instance.transform` children are `WorldResource`s (save loop SFK/GameDataManager.cs:752-766).
- `WorldMonsterSpawner.Instance.transform` children are `WorldMonster`s (:736-750).
- `DepositManager.GetAllCollections()` is a `Dictionary<int(JobType), List<ResourceDeposit>>` (SFK/DepositManager.cs:370; save loop GameDataManager.cs:802-842). It holds trees, wheat, berry, stone, ore, thicket, corpse, tracks and fish. `GetResourceCollection(JobType)`. Each deposit is named `"<x>x<y>"` (DepositManager.cs:322).
- `DepositManager.GetRepairableBuildings()` holds damaged stone and ore veins and the damaged church (:285-309).
- `DepositManager.GetFreeSpots()` holds free town tiles for deposits. `WorldManager` keeps a separate free-spot list for world events (`xSpots`, SFK/WorldManager.cs:217-229, :484-515).
- `CityManager.GetOutposts()` holds WorldBig `BuildingCity` outposts (SFK/CityManager.cs:42, :537-541). **WorldSmall and WorldSpecial `BuildingCity`s are in no list** (AddBuilding returns early at :533-536). Find them as children of the CityManager transform, which is the parent passed in `Build` (:345).
- `AnimalSpawner.GetAnimals()` (Spw/AnimalSpawner.cs:98), `CollectableResourceManager.GetPackets()` (ground resource packets, SFK/CollectableResourceManager.cs:44), `ItemManager.GetDragItems()` (items lying on the map, GameDataManager.cs:710).
- `UIManager.GetMarkerContainer()` (SFK/UIManager.cs:200) holds one `UIMarker` per "new thing to click". `UIMarker.GetTargetPosition()` (UI/UIMarker.cs:33). Markers are spawned by `WorldMarker.OnPosition` and by BuildingQuest, Board, Pirates, MonsterBell, Wonder, Trap, Witch and Villain (`UIManager.SpawnMarker`, :615). Tab, `WarpCameraToNearest`, jumps to the nearest marker (SFK/GameInputManager.cs:349-381).
- Specific getters on WorldManager: `GetQuestBuildings()`, `GetResourceCamp()`, `GetTradeBuilding()`, `GetBuildingHospital()`, `GetKraken()`, `GetWorldHero()`, `GetGeneral()`, `GetRanker()`, `GetGuest()` and the guest getters (SFK/WorldManager.cs:177-215, :363-406).

### Activation (all through `ClickableSprite.OnPointerClick` → `OnClick` → `AfterDialogue`)
- `BuildingSpotWorld` (Clk/BuildingSpotWorld.cs): for `WorldSmall` it asks to "rebuild" a resource for Shards (1 + total rebuilds), then `WorldManager.SpawnRebuild` (SFK/WorldManager.cs:250-330). That destroys the spot and instantiates a tree, stone, wheat, ore, berry, banish or glory prototype, and the result is permanent (`RaceDataManager.AddWorldSpotResource`). Other sizes open `OpenBuildingSelection` with outpost prototypes, or with units for Evolution (UI/UIOverlayBuildingSelection.cs:61-92, :117-157, :303-314). Hidden in challenges (:23-30).
- `RepairableBuilding` (veins and damaged church) overrides `OnClick` (Clk/RepairableBuilding.cs:41-55): pay `cost`, then `CityManager.Build(toSpawn, position)`.
- `BuildingVein` (Bld/BuildingVein.cs) is a `BuildingCity`, added to `CityManager` in Awake (:31-34). Its upgrade builds tracks (`DepositManager.SpawnDeposit(JobType.Train, …)`, :291-381).
- `BuildingResourceWorld` (Bld/BuildingResourceWorld.cs) is an outside resource building with its own `WorkerOutside`. It sends wagons to the castle and destroys the `worldBuildings` child at its tile (:32-37).
- `BuildingWorldCamp` (Clk/BuildingWorldCamp.cs): a mini-boss camp. Click → `Bla(miniBossToSpawn)` → mini-boss fight at (0,13) (Spw/MonsterSpawner.cs:94-108). It spawns deposits at `spawnPoints` (:76-102).
- Most other world buildings show an `OverlayMessage` with accept and cancel, or the merchant screen (`OverlayManager.GetMerchantScreen()`) or `OverlayVariable`. List of AfterDialogue overrides: BuildingBoard:281, Dungeon:139, Experience:25, Eye:27, GuildOld:85, Guilds:84, Hospital:26, MonsterHunter:34, ObjectShop:163, Quest:217, RandomItem:55, Shop:65, SuperPortal:120, Trade:32, TrainingGrounds:47, UnitDwelling:61, WizardTower:52, WorldCamp:136, WorldGeneral:68, WorldGuest:81, MonsterBell:46, Pirates:135, StartingResource:71, Trapper:50, Wonder:32, Chest:23, Destroyable:119, DropBossChest:21, DropChest:36, DropRelic:22, DropResource:45, DropUnit:19, Giant:36, GloryBuilder:87, Oracle:85, PermanentReward:46, RaceUnlockablePlaceholder:101, Ranker:53, Sign:5, Trap:23, UnitQuest:80, UnlockKingdomHero:73, WorldApple:25, WorldGuestPlaceholder:23, WorldHermit:21, WorldHero:131, WorldItem:60, WorldMonster:74, WorldRelic:60, WorldResource:59, WorldRewardGiver:18, WorldSpell:28, WorldSuperMetal:21, WorldUnit:69.
- `WorldResource` click spawns `DroppedShard`s that auto-fly to the UI, then destroys itself (Clk/WorldResource.cs:59-66).
- `WorldMonster` click offers "provoke" for the night (Clk/WorldMonster.cs:74-116).
- Expeditions: `BuildingWorld.StartExpedition` sends a `Wagon` from the castle, or a `Ship` if `pier` is set. The wagon pathfinds on roads only and reveals fog (Clk/BuildingWorld.cs:71-92, SFK/Wagon.cs:47-58).

### Display names
There is no uniform name API.
- `BuildingWorld.GetTitle()` is virtual and returns "" by default (Clk/BuildingWorld.cs:35-38). Only BuildingQuest:183 and BuildingTradingPost:20 override it. `UIBuildingWorldOverlay.Open` uses it as the overlay header (UI/UIBuildingWorldOverlay.cs:12-19).
- Many classes have a private `LocalizedString stringTitle`: BuildingGuildOld, BuildingMiniBoss (protected), BuildingShop, BuildingObjectShop, BuildingQuest, BuildingSuperPortal, BuildingWorldPirates, BuildingWorldStartingResource, Ranker, Trap, WorldItem, WorldRelic, and `title` in TradingPost.
- `Building.GetTitle()` serves city and outpost buildings. `ResourceDeposit.GetTitle()` (protected, SFK/ResourceDeposit.cs:370). `ResourceData.GetName()` gives the resource names for WorldResource, spots and rebuilds. `Entity.GetName()` (SFK/Entity.cs:133) serves units and monsters.

---

## 4. The player: no walking avatar
- **There is no player-controlled walker.** `King : Worker` (SFK/King.cs) is an NPC tax collector. In work time he wanders between `wanderLocations` (:107-116) and moves toward the king flag (`ChangeFlagPosition` :47-53, `KingFlag`, `CityManager.SetKingFlagPosition`). His speed is `FaithManager.GetKingMovementSpeed()`. The C key (`King` action) toggles the active spell (SFK/GameInputManager.cs:550-579).
- The hero (`Hero : UnitBase`) is a stationary army unit on the formation grid. Losing it loses the run (SFK/UnitManager.cs:874-878).
- No action requires walking to a place. Clicks act at once; expeditions send wagons or ships.
- **The camera pans.** Input action `Navigate` (WASD, left stick) → `GameInputManager.Navigation` → `GameCamera.SetCurrentNavigationVelocity` (SFK/GameInputManager.cs:722-728). `GameCamera.Update` moves at `cameraSpeed`, a quarter of that with Left Shift, then clamps to map bounds (SFK/GameCamera.cs:379-391). Mouse drag with the left or right button also pans (:337-378).
  - Default bindings are from the asset strings in `sharedassets0.assets`. Players can rebind them.
- `GameNavigation` (mouse scroll, right stick) is **not** movement. With a highlighted building that has workers, up or right adds a worker and down or left removes one. Otherwise y zooms (SFK/GameInputManager.cs:383-436). ZoomIn `]` and ZoomOut `\` (:450-464).
- Other GameCamera members:
  - `WarpTo(pos, speed)` (:231-241) and `SetTarget` (:223-229) glide the camera. `SetPosition` (:267-273) jumps it.
  - `StartCutscene(targetPos, speed, callback, …, forced)` (:107-127) hides the UI, forces a pause and glides. `EndCutscene` (:145-160) undoes that. `Skip` (:129-143).
  - Zoom levels 1-5 (6 above 1080p). `ChangeZoomLevel(dir)` stores PlayerPrefs "Zoom" (:400-487).
  - `DefaultZoom` picks a level from screen height (:162-183). `ResetZoom` restores the level from before a cutscene (:185-193). `ResetZoomToPlayer` restores the player's saved PlayerPrefs zoom after a forced change (:195-208).
- Cursor world position: `GamepadManager.GetCursorWorldPosition()` (SFK/GamepadManager.cs:78-86). It is the mouse, or the screen centre with a gamepad. The gamepad cursor magnet uses `Physics2D.OverlapCircle(camPos, 0.15f, LayerMaskUI)` (UI/UIGamepadCursor.cs:207-219), so world clickables' colliders are on layer "UI" (SFK/ShaderParameters.cs:23).

---

## 5. Click and hover path
- World clickables use the EventSystem pointer interfaces on `BoxCollider2D` sprites, through a 2D physics raycaster on the camera (scene config). There is no `OnMouseDown`.
  - `ClickableSprite` implements `IPointerClickHandler, IPointerDownHandler, IPointerEnterHandler, IPointerExitHandler` and the drag handlers (Clk/ClickableSprite.cs:9).
  - Click flow: `OnPointerClick` ignores the right button, `!IsInteractable()` and dragging. It plays an error sound if `CannotBeClicked()`, then `OnClick()` → optional `DialogueCollection` cutscene → `AfterDialogue(true)` (:128-197).
- Interactable state:
  - `IsInteractable()` = `isInteractable && UIManager.IsWorldInteractable()` (:85-92). `IsWorldInteractable` = UI not hidden, no overlay, no pause menu, not unloading (SFK/UIManager.cs:363-370).
  - `SetInteractable(bool)` toggles the collider (:99-126). `IsActive()`/`SetNotActive()` mark things that are consumed (:64-77).
  - In road mode all highlightable clickables are hidden (`OnRoadMode`, :289-295).
- Hover: `OnEnter` tints the sprite and sets `CursorType.Point` (:199-209).
  - `CursorManager` only swaps the cursor texture (`CursorType` Default, Grab, Hand, Point, Down, Aim, Spell; SFK/CursorManager.cs:162-, SFK/CursorType.cs). It carries no text.
  - Tooltips go through `TooltipManager.Display(text, pos)` (SFK/TooltipManager.cs:80) and `Hide()` (:159).
- What hovering shows:
  - City and outpost building: `UIBuildingOverlay.OnEnter` → `CityManager.m_HighlightedBuilding` (SFK/CityManager.cs:125-133; used by E/Q/Z/X/scroll) + `Building.OnEnter` tooltip = `GetTitle()` (Bld/Building.cs:198-206) + building popup and warnings (UIBuildingPopupManager, UIBuildingWarnings).
  - `ResourceDeposit`: title plus "(n/m)" remaining, and a fixed keyword description tooltip. It also sets `DepositManager.SetHighlightedDeposit` (SFK/ResourceDeposit.cs:375-423).
  - `Rebuild`: "1x <resource sprite>" (SFK/Rebuild.cs).
  - `UIArrowRoad.OnMouseEnterArrow`: required glory, kingdom level or stars, plus cost (UI/UIArrowRoad.cs:165-192).
  - Plots, spots and most world buildings show **no tooltip**.
- **Hover side effects to watch out for:**
  - `DroppedShard.OnPointerEnter` collects the shard.
  - `Destroyable.OnEnter` **destroys an `onlyOnce` object** (Clk/Destroyable.cs:55-69).
  - `KingFlag.Update` shows king controls when the cursor is within 1.5 units (SFK/KingFlag.cs:62-70).

---

## 6. Roads
- Roads are not free-placed. They are predefined `Road` objects in `RoadBuilder.roadCollection` (SFK/RoadBuilder.cs:127). A road has `Id`, `parts` (a list of `PositionDirection`: Position + Direction, where 0..3 = N, E, S, W and 4..7 = bridges), `distance` (fog reveal), `cost`, `requiredGlory`, `requiredKingdomLevel`, `requiredStars`, `city`, `pier`, and `gameObjectsToEnable`/`gameObjectsToDisable` (SFK/Road.cs).
- The player buys an expansion by clicking a `UIArrowRoad`, a `BuildingWorld` placed one tile past a road's first part. Arrows are instantiated under `UIManager.GetRoadButtons()` (SFK/RoadBuilder.cs:413-437).
  - `AfterDialogue` shows the cost and requirements and blocks at night (UI/UIArrowRoad.cs:101-149).
  - `RoadCallback` spends, then `WagonReached` → cutscene → `RoadBuilder.BuildRoad(id)` (:151-163, :90-100).
  - `BuildOneRoad` lays tiles one per 0.15 s, reveals fog, enables plots and world buildings at the end, and records the road **permanently** in RaceData (`RaceDataManager.AddRoad`) (SFK/RoadBuilder.cs:238-305).
- Arrows are shown when `MaybeActive()` is true: day > 1 or no glory requirement, and the requirements are met (UI/UIArrowRoad.cs:84-88). They are dimmed when unaffordable (:59-70).
- Road mode, the R key (`RoadMode` → `UIManager.StartBuildMode`, SFK/UIManager.cs:260-292), shows all arrows, hides buildings and outposts, and forces a pause. It is off at night and in challenges without `canBuildRoads`.
- Stone upgrades come from `JobRoad` workers: `RoadBuilder.TryToUpgrade(Vector2Int)` (SFK/RoadBuilder.cs:536-607; SFK.Jobs/JobRoad.cs:211-235). They are listed in `GetUpgradedRoads()` and saved per run.

---

## 7. Units, enemies and the night flow
- Army: `UnitManager.GetAllUnits()` returns `UnitBase[40]`, indexed by identifier, with nulls (SFK/UnitManager.cs:16, :306). `GetHero()` (:123). Units stand still on formation spots (`UIGridButton`s in the world canvas, `RaceManager.GetGridButtons()`).
  - `GridManager.GetGridButtonPosition(n)` (SFK/GridManager.cs:183). `UnitBase.GetGridPosition()` (SFK/UnitBase.cs:443).
  - Spots 1-45 are a 5×5 battle grid: tens digit = column 0-4, units digit = row 1-5 (GridManager.cs:355-365, :485-492). 70-80 are city spots (:241). 98 is a special spot (hungry). 100 is "new unit waiting for a spot" (:163-166).
  - Spot types are `GridButtonType` Normal, Tower, Tent, Inside, Graveyard, Elemental, Wall, None, Item (UI/GridButtonType.cs).
  - Locked spots cost coins (`UIGridButton.price`, `GridManager.CheckForLocked` :494-513).
- Workers: `JobManager.GetWorker()` (SFK/JobManager.cs:80). King: `RaceManager.GetKing()`. Animals: `AnimalSpawner.GetAnimals()`. Guest: `WorldManager.GetGuest()`.
- Enemies: `CombatManager.GetAllMonsters()` returns `List<MonsterBase>` (SFK/CombatManager.cs:91, :356). Monsters register themselves (SFK/MonsterBase.cs:43). Events are `OnMonsterSpawn/Death/Reached`, `OnCombatStart/End` (:245-291).
- **Spawning (no gates or portals):** `MonsterSpawner.FixedUpdate` (Spw/MonsterSpawner.cs:226-290) places each monster on the edge of the combat zone (`m_CameraEdges = -combatZone - 0.1`, :85-90).
  - 70%: the top edge (y = combatZone.y + 0.1, random x).
  - 30%: the left or right edge (x = ±(combatZone.x + 0.1), y random in [minY, top]). Then y = |y|.
  - So enemies enter from the north and the sides of the battlefield.
  - Mini-bosses spawn at (0,13) (:94-108). Bosses come from `BossSpawner` and villains from `VillainSpawner` (serialized positions); provoked world monsters from `ProvokedSpawner`.
- Day flow (SFK/DaytimeManager.cs:14-23, :253-312): Loading → Morning → Day → Sunset → Evening → Night.
  - **Monsters spawn during Day and Sunset** (`IsSpawnTime`, :472-483; `CanMonstersSpawn` :485-496). Combat therefore runs while the town works.
  - Combat starts when monsters exist in spawn time (SFK/CombatManager.cs:321-328). At Evening remaining monsters "get angry" (:331-353).
  - Evening waits while monsters remain or there is no tavern, and the hero is pinned (DaytimeManager.cs:280-292). Then comes Night, with the tavern, and the formation grid is hidden (GridManager.cs:784-804).
  - Enter (`EnterTavern`) calls `GameManager.EndDay` (SFK/GameInputManager.cs:106-112).
  - The run is lost when the hero dies (SFK/UnitManager.cs:874-878). The wall absorbs hits (`WallManager.WallGetsHit`, SFK/WallManager.cs:200-235).
  - On game over, `InvasionManager` sends monsters into the town (SFK/InvasionManager.cs).
- Day 29 is endless. Days that are multiples of 7 are boss days.

---

## 8. "List of all things" APIs for a scanner
- **CityManager** (SFK/CityManager.cs):
  - `GetBuildings()` (:824): city buildings, castle and veins.
  - `GetOutposts()` (:829): WorldBig.
  - `GetBuilding(BuildingType)` (:748), `GetBuilding(int id)` (:812), `GetCastle()`, `GetTavern()`, `GetChurch()`, `GetPort()`, `GetVein(ResourceType)` (:725), `GetBaseLocation()`, `GetHighlightedBuilding()`, `GetKingFlagPosition()` (:867), `GetPet()`.
  - Events `OnBuildingBuilt/Removed/Upgrade` (:94-104), `WorkerToggle`.
- **WorldManager** (SFK/WorldManager.cs): `GetBuildingsWorld()` (:172), specific getters (:177-215, :363-406), `GetCurrentInteractablePosition()` (:413), free spots (:484-515), `GetGlory()`. Events `OnRebuild`, `OnGuestArriving/Leaving`.
- **RaceManager** (SFK/RaceManager.cs): `GetBuildingButtons()` (Transform, :513), `GetBuildingButton(pos)` (:518), `GetWorldBuildings()` (:545), `GetGridButtons()` (:484), `GetRoadTilemap()`, `GetFogTilemap()`, `GetCastlePosition()`, `GetFreeSpots()` (:473), `GetKing()`, `GetResourceData(type).GetName()`.
- **DepositManager** (SFK/DepositManager.cs): `GetAllCollections()`, `GetResourceCollection(JobType)`, `GetRepairableBuildings()`, `GetFreeSpots()`, `IsFreeSpot(...)`, `GetTracks(JobType)`, `GetVeinPosition(JobType)`, `GetHighlightedDeposit()`, event `OnSpawn`.
- **PathManager**: `GetTileSpeedModifier(x,y)`, `GetPath(...)`, `GetPathLength(...)`, `GetTileKey`.
- **RoadBuilder**: `GetRoad(id)`, `GetRoadAmount()`, `GetUpgradedRoads()`, `GetVoyages()`, `GetCost(id)`; arrows under `UIManager.GetRoadButtons()`; event `AfterBuild`.
- **UIManager**: `GetMarkerContainer()`, `GetRoadButtons()`, `IsWorldInteractable()`, `IsInRoadMode()`, `StartBuildMode()`/`EndRoadMode()`, event `OnRoadMode`.
- **UnitManager**: `GetAllUnits()`, `GetHero()`. **CombatManager**: `GetAllMonsters()`, `IsCombat()`, `GetCombatZone()`. **JobManager**: `GetWorker()`. **AnimalSpawner**: `GetAnimals()`. **CollectableResourceManager**: `GetPackets()`. **ItemManager**: `GetDragItems()`. Spawner transforms: WorldResourceSpawner, WorldMonsterSpawner, WorldBuildingSpawner.
- **GridManager** is the army formation only (`GetGridButton(n)`, `GetUnitByGridPosition(n)`).
- **Save code as a checklist:** the `Save*` methods in SFK/GameDataManager.cs:666-900 enumerate every persistent thing: world buildings, world monsters, world resources, collectables, animals, deposits, repairables, units and buildings.

## Runtime values to read in the rig (eval)
- `RaceManager.Instance.GetCastlePosition()` and `CityManager.Instance.GetCastle().transform.position`
- `RaceManager.Instance.GetRoadTilemap().cellBounds`, `.cellSize`, `.GetCellCenterWorld(Vector3Int.zero)`, and the same for the fog tilemap
- `GameCamera.Instance.m_MapMinX/MaxX/MinY/MaxY`, `CombatManager.Instance.GetCombatZone()`
- The children of `RaceManager.Instance.GetBuildingButtons()`: type, `size`, position, `activeSelf`, `boxCollider2D.size`

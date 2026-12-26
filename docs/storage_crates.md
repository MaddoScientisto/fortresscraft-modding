# Storage Crates for FortressCraft: Phoenix

## Conclusion

Phoenix still ships `StorageCrate` and `StorageCrateWindow`, but direct construction of `StorageCrate` is not sufficient for a mod block. The built-in constructor tags the entity as `eSegmentEntity.StorageCrate`, while a mod terrain block is loaded as `eSegmentEntity.Mod`; the prior save-load error is consistent with that mismatch. The built-in grouping code also hardcodes cube `526` and looks up `eSegmentEntity.StorageCrate`, so it cannot discover dynamically assigned mod cubes. The adapter uses a `ModStorageCrate` subclass that retains the built-in inventory and persistence while identifying as `Mod` and grouping adjacent mod crates by their assigned cube type. The user has confirmed that adjacent mod crates show shared inventory while using the modern Toolkit UI. The recipe sets `CraftTime` to `0.1`; that yields about one second in the Company plant and 0.1 seconds in standard/Basic plants before speed multipliers. The plugin registers Phoenix's exact built-in `StorageCrateWindow` so it passes the Machine Toolkit allowlist. Earlier interconnection failures and logs describe prior builds; the current confirmation is user-reported runtime evidence, not a fresh log trace. Sorting is not implemented. Automation isolation and save/reload behavior remain unverified.

Phoenix's build also contains a mod manager and a plugin API. Its exact compatibility contract is less certain: the installed API PDF is for FortressCraft Evolved (Patch 23), not Phoenix, and the developer described Phoenix modding as groundwork for future support. Treat the PDF as a useful starting reference, not a Phoenix guarantee; verify against this installed build in a disposable single-player world.

## Prototype status

A mod project is in [`../mods/storage-crates`](../mods/storage-crates). It defines the author-prefixed `MaddoScientisto.StorageCrate` terrain and value keys, sets `ObjectName` and `IconName` to `StorageCrate`, and declares a five-`WoodenPlanks` recipe gated by `Base Building` with `CraftTime=0.1`. At the Company plant's nominal `CraftWorkRate` of `0.1`, this is a one-second recipe; standard/Basic plants at rate `1.0` take about 0.1 seconds before speed multipliers. The user manually confirmed that the data-only version loads, crafts, and places, but the crate was not interactable. The pre-fix `Player-prev.log` confirms the mod was added and records a failure to create a `Mod` entity while loading a saved segment. It does not show a plugin-load exception or plugin security-confirmation error. The pre-fix `Player.log` also reported that the source subfolder `plugin` had no mod configuration file; that folder was inside the deployed mod through the workspace symlink. Plugin sources have been moved to the sibling [`../mods/storage-crates-plugin`](../mods/storage-crates-plugin) project, leaving only the version package in the scanned mod directory. The adapter verifies the terrain key before registering, emits registration/entity diagnostics, and returns a `ModStorageCrate` tagged as the generic mod entity type. its group search uses the mod's runtime cube ID rather than legacy cube `526`. The user confirmed that the modern crate UI opens and adjacent crates interconnect with it. The final confirmation is user-reported; logs cited below are from earlier failure states. Automation isolation and save/reload remain unverified.

An on-disk comparison with the official Workshop example **Brain Maker** (item `3853119022`) confirms that our mod uses the same core `ModConfiguration` fields and `Xml\ManufacturerRecipes.xml` / `ArrayOfCraftData` recipe layout. The example uses `<ChangeNode>`; the crate mod now matches that Phoenix-specific spelling instead of the legacy guide's `<ChangeNote>`. Brain Maker has no `TerrainData.xml`, so it does not validate the crate block schema, texture fields, or entity binding. Its Workshop item is also flattened at the item root; the local crate project remains in the versioned folder layout described by the legacy mod guide.

## Holographic-map orientation failure

In the Phoenix `1.03c` log, opening the holographic map caused repeated
`IndexOutOfRangeException`s while the game generated a hologram for a
`StorageCrate`. Static inspection traced the throw to the game's
`SegmentCustomRenderer.GetFaceQuaternion`; the modded crate inherits the
built-in `StorageCrate.CreateHolobaseEntity` implementation.

The plugin now catches only an `IndexOutOfRangeException` whose throwing method
is `SegmentCustomRenderer.GetFaceQuaternion`. It logs one warning for that
crate, returns `null` so Phoenix skips its hologram, and caches that result for
the entity lifetime. The crate's stored flags and inventory are not changed;
other entities and successfully generated crate holograms still use Phoenix's
normal path. This is a defensive workaround for the observed game-code failure,
not a fix to Phoenix's rotation lookup. It has been built but not yet manually
verified in-game; the affected crate may be absent from the holographic map.

## What was inspected

- Phoenix: Steam AppID `1038080`; the current `Player.log` reports `1.00 - Early Access`; Unity Mono `6000.2.7f2`.
- The folder supplied as “original FortressCraft” is **FortressCraft Evolved**, Steam AppID `254200`, not FortressCraft Classic.
- Earlier REA reconnaissance inspected both games' managed assemblies without loading or executing them. The Phoenix snapshot then had SHA-256 `d88e33bc388ee6cf9a7731e5773e6cadee6f74c7a390f8073c7bdc6c956bafd9`; Evolved had `fa07f3883968d023edaec36b48d3487a5080826b3d7d86345bd5518799dfa42c`. Earlier UI method evidence used Phoenix assembly SHA-256 `4c07e8b59d60a1cf6b78959a764b2acf0e9ce48fba5d09e3fc054f1c44c2038a`, MVID `bfd95e6b-6a2c-4b77-bc99-99f91b07b40f`. The current lifecycle inspection used the installed assembly SHA-256 `4f8528c0e9206a53d3e72ca6d113ff6a8fad5553f79aba7ccaa52f9e52e3e1a6`, MVID `6ed5297f-bdf9-4732-8786-8ae34835a109`.
- The agent did not launch the game or change installed game files, saves, or user data. The user manually confirmed that the latest crate UI opens.

## The original crate's behavior

The Evolved data defines a `StorageCrate` terrain entry with an entity, plus color values. Its manufacturer recipe makes one crate from five `WoodenPlanks`, requires `Base Building`, and describes it as small storage that cannot be automated; neighboring crates can be connected to grow the shared capacity. The color variants are optional follow-up content and use a crate plus colored canvas.

Relevant installed files:

- `SteamLibrary\steamapps\common\FortressCraft\64\Default\Data\TerrainData.xml` — `StorageCrate` entry near line 9793, including legacy cube type `526`, default value `3801`, and color values.
- `SteamLibrary\steamapps\common\FortressCraft\64\Default\Data\ManufacturerRecipes.xml` — simple-crate recipe near line 4267.

The Evolved crate's `IconName` is the string `StorageCrate`; its texture fields use Evolved index `173`. Phoenix's `TerrainUV` uses a 14-column, 28-row atlas with 146-pixel pitch, so the earlier 16-by-32 contact-sheet labels were not Phoenix terrain indices. Phoenix's shipped `WoodenCrate` entry uses index `145`, which the mod now uses for its top, side, bottom, and GUI textures. Index `198` is used by Phoenix's `TitaniumOre` entry and produced the wrong appearance in the user's in-game test. No Evolved artwork was extracted or copied into the package. The Evolved mod API documentation says mod IDs are mapped per world and assigned by the game; use stable keys, not hand-assigned numeric IDs.

## What Phoenix already has

REA found these types and enum values in Phoenix's shipped assembly:

- `StorageCrate` and `MassStorageCrate`
- `StorageCrateWindow` and `MassStorageCrateWindow`
- `eSegmentEntity.StorageCrate` and `eSegmentEntity.MassStorageCrate`

The simple `StorageCrate` declares 11 fields: `STORAGE_CRATE_SIZE` (constant `2`), `mItems` (`ItemBase[]`), `mState`, `mbIsCenter`, `mConnectedCrates`, `mConnectedCenter`, `mnConnectedX/Y/Z`, `mbLinkedToGO`, and `mnUpdates`. This is two physical item slots per crate plus state for its connected group and game-object/update lifecycle. Its methods cover crate-group discovery, center selection, joining/splitting, deletion, save/load, network updates, and hologram creation. Its public constructor accepts the segment, coordinates, cube type, orientation, value, and a boolean flag. `StorageCrateWindow` is a separate class with item-add, remove, slot, and drag/drop behavior.

### Phoenix and Evolved `StorageCrate` comparison

A static comparison of the installed Phoenix and FortressCraft: Evolved x64
assemblies found the same 11 declared `StorageCrate` fields, with matching
types and the same two-slot constant. The classes share 23 exact-signature
methods, but all 23 have different decoded CIL bodies; Phoenix also declares a
`DropGameObject` method with no matching Evolved member. This supports a shared
class layout and purpose, not a drop-in identity. CIL differences establish
different compiled implementations, but do not by themselves prove that every
method behaves differently. The comparison used Phoenix `Assembly-CSharp.dll`
SHA-256 `b3eff0cff3e6132d3af68f25abab2636daea265e7150fc1db5bf1a2f49f04463`
(MVID `1f50d8de-a9f8-43bd-a3ff-2644082f0576`) and Evolved x64
`Assembly-CSharp.dll` SHA-256
`fa07f3883968d023edaec36b48d3487a5080826b3d7d86345bd5518799dfa42c`
(MVID `180898b1-9c0a-4a2c-a858-c6952ee5f775`); REA comparison evidence is
`ev_9bc154ea7b298fe4f701cd1e67b9f9116dd40e7c63a7ca25afbb858f4df9d9`.
Assemblies were inspected statically, not loaded or executed.

The mod deliberately subclasses Phoenix's class and calls its constructor to
retain the built-in inventory and persistence behavior; it replaces the
stock-only grouping assumptions because those rely on cube `526` and
`eSegmentEntity.StorageCrate`, whereas mod crates have dynamically assigned
cube IDs and must remain `eSegmentEntity.Mod`. Registering the built-in
`StorageCrateWindow` likewise preserves its slot and drag/drop behavior. The
subclass also inherited `CreateHolobaseEntity`, which is why the holographic
map reached the game's faulty face-rotation lookup; see
[Holographic-map orientation failure](#holographic-map-orientation-failure)
for the observed failure and the current defensive workaround.

By contrast, Phoenix's `MassStorageCrate` is a separate connected-network system. In the inspected build, `StoreInNetwork(ItemBase)` is public, `StoreItem(ItemBase, int)` is protected, and `RemoveNetworkItem(int, int)` plus `RemoveNetworkCube(ushort, ushort, int)` return `0` without removing anything. The `MassStorageIOPort` exposes `TryExtract` and `TryDeliverItem`; the output-port window can list network items and select an output exemplar. Treat those port APIs as the relevant access path, and verify their player-facing behavior in-game. This matches the distinction the mod needs to preserve: manually managed crates, not another mass-storage endpoint.

The default Phoenix data does not appear to expose the simple crate:

- `SteamLibrary\steamapps\common\FortressCraft  Phoenix\Default\Data\TerrainData.xml` has no `StorageCrate` terrain key.
- `SteamLibrary\steamapps\common\FortressCraft  Phoenix\Default\Data\ManufacturerRecipes.xml` has the mass-storage recipe, but no simple `StorageCrate` craft entry.
- Phoenix still has `WoodenPlanks` and `Base Building`, so the old recipe's ingredients and research are available as possible inputs; the exact recipe category/progression should still be checked in game.

The installed assembly contains the classes and enum values. The user has confirmed that the new crate UI opens and that adjacent crates share inventory. Automation isolation and save/reload behavior are not verified.

## Modern Logistics Hopper UI: findings and crate implications

The high-resolution, blue-background presentation described by the user is the game's **Machine Toolkit UI Toolkit overlay**, not merely the normal-size NGUI `AddIcon` slot controls. The installed `StorageHopperWindowNew.SpawnWindow` selects the `"LogisticsHopper"` title for hopper value `2`; `GenericMachinePanelScript` then attempts to present eligible machine windows through the Toolkit.

### Identified rendering path

1. `GenericMachinePanelScript.TryShow` selects and spawns the window registered for the entity, then calls `TryShowToolkitMachine`.
2. `TryShowToolkitMachine` proceeds only when `MachineReadoutSource.Supports(currentWindow)` returns true. `Supports` compares `window.GetType()` against an exact built-in type allowlist; it is not an assignability check.
3. That allowlist includes `StorageHopperWindowNew` and `StorageCrateWindow`, but not the mod's `ModStorageCrateWindow`. Thus the built-in Logistics Hopper is eligible for the new presentation, while the custom crate window is not.
4. `MachineToolkitSurface` creates a Unity UI Toolkit `UIDocument` from the `MachineRuntime` `VisualTreeAsset`, `ResearchIconAtlas`, and `MainMenuInformationTheme`. The panel settings are cloned from `InventoryPanelSettings` and configured for `ScaleWithScreenSize` at a 1920x1080 reference resolution. `MachineToolkitView` binds the `machine-screen`, `machine-scroll`, and `machine-panel` elements and reads controls through `MachineReadoutSource`.
5. Once that surface is active, `GenericMachinePanelScript.LateUpdate` sets the legacy NGUI panel and its background alpha to zero. This is the presentation layer that replaces the grainy, scaled NGUI panel with the themed Toolkit panel.

### Using the modern UI

The former plugin registration used `ModStorageCrateWindow`, a distinct class derived directly from `BaseMachineWindow`; its contained `StorageCrateWindow` was only a helper. `MachineReadoutSource.Supports` checks the current window's exact runtime type, so the helper did not qualify the wrapper and the Toolkit surface was not created.

The plugin now registers the exact built-in `StorageCrateWindow` for the mod terrain key. Its `SpawnWindow` casts the target to `StorageCrate` and reads the center crate's `mConnectedCrates`; `ModStorageCrate` derives from `StorageCrate`, and its group scan fills that inherited list with adjacent mod crates. The built-in window therefore retains its own slot rendering and drag/drop/network handlers while passing the Toolkit's exact-type check. The custom `ModStorageCrateWindow` class remains in the plugin source but is no longer registered or used.

The prior `Player.log` confirmed this built-in window was dispatched, then recorded `Error, crate had no centre? Panic! Panic!` from `StorageCrateWindow.SpawnWindow` twice. The mod added a provisional singleton center so the built-in window could open before the real group resolved; the user confirmed that the modern UI now opens.

The earlier interconnection failure was traced to `Segment.UnityUpdate` dispatching only entities whose `mbNeedsUnityUpdate` flag is true; Phoenix's `StorageCrate` constructor sets `mbNeedsLowFrequencyUpdate`, but not that Unity flag. The adapter now enables `mbNeedsUnityUpdate` when a mod crate is created or needs a rebuild, runs its throttled mod-aware scan there, clears the flag after a complete scan, and retries incomplete scans. Changed crates set `mbNetworkUpdated` so the built-in window refreshes its slots. The user has since confirmed that adjacent crates show shared inventory with the Toolkit UI. This is manual runtime confirmation; no matching fresh log was provided, and older logs predate the final fix.

### Crate behavior that must be preserved

- Each simple crate has two physical `mItems` slots. A group must continue displaying the center crate and connected crates in deterministic order, with empty slots retained as valid drag/drop destinations.
- The registered built-in window reads slots from the center crate and its `mConnectedCrates`, and its own drag/drop handlers mutate the inherited `mItems` arrays and use the `StorageCrateWindow.SetSlot` interface command. Before a group scan resolves, the mod supplies a provisional single-crate center; verify the UI opens immediately and later updates to the full group after placement and loading.
- The hopper-specific `TakeItems`, `StoreItems`, permissions, vacuuming, and mass-storage network actions are not applicable to simple crates and have not been added.
- `CraftData.CraftTime` is `0.1`; the Company plant's `0.1` work rate gives a nominal one-second craft, while rate-`1` variants take about 0.1 seconds.

### Quick-transfer behavior

**Status:** Implemented as narrowly scoped Harmony patches while retaining the exact built-in `StorageCrateWindow` and its Toolkit presentation. Ctrl-clicking an occupied mod-crate slot withdraws the full stack, limited by player-inventory capacity; any remainder stays in the crate. Shift-click withdraws up to 10 items and Ctrl+Shift-click withdraws one. Inventory-to-crate Ctrl-click already transfers the full stack when capacity permits; Shift-click deposits up to 10 and Ctrl+Shift-click deposits one. Deposits merge compatible stacks first, then use empty slots in the connected group, and leave any unaccepted remainder in the inventory. Normal clicks retain the existing drag interaction.

The Toolkit binds each machine item slot to `MachineItemSource.Click`; its primary click dispatches to the registered window's `ButtonClicked`. The withdrawal patch intercepts Ctrl- and Shift-clicks on the mod's crate group. On clients it sends a `QuickTake` interface command; the patched `StorageCrateWindow.HandleNetworkCommand` validates the target group, item snapshot, player range, and inventory capacity before adding the item and updating the selected crate slot through `StorageCrateWindow.SetSlot`. Remote-player inventory insertion uses Phoenix's confirmed-item path. For deposits, patches intercept Shift pointer-down on the Toolkit inventory slot before Phoenix's drag handler, Shift+Ctrl through its quick-move callback, and Shift press on the legacy inventory icon when that presentation is active. They act only while this mod's crate window is open, validate the source inventory slot snapshot, plan capacity across the connected group, and use the existing inventory removal and crate slot-update paths.

The Shift quantity mirrors the installed hopper window's 10-item transfer. Ctrl+Shift preserves the one-item behavior; Ctrl-only uses the inventory UI's full-stack behavior. Static inspection used the installed `Assembly-CSharp.dll` (SHA-256 `b8a6198d9b77d3fd2b37d313e15bb798f5056a8c9c8e8787b50e7b83f3cbe605`, MVID `268df2a7-df7d-4b3b-9a18-2abf85f506eb`; REA managed-member evidence `ev_9ed042b9ca558dd5a312cc2cbd032759710f7413d1a6579950021589dafbc015` and `ev_5dbdec821c9a1292bdaf20550ba447a6cd00535fc4ef6783a222b1fe83480bbf`). The feature has not been tested in-game.

The terrain entry sets both `isColorised` and `isPaintable` to `true`; the paint tool still needs manual verification.

Manual testing should cover full-stack Ctrl-clicks in both directions, including partial and full capacity; Shift transfers of stacks smaller and larger than 10; Ctrl+Shift single-item transfers; connected crates; ordinary drag behavior; painting a placed crate; and save/reload. Confirm that any amount not accepted stays in its source inventory or crate slot.

### Sort-button feasibility

**Conclusion:** Sorting crate contents is technically possible, but the installed native mod UI registration has no supported way to add a crate-specific Toolkit button and action. No sort button or sorting behavior has been implemented.

The existing `InventoryPanelSortButton` is not reusable as-is. Its `OnPress` reads `WorldScript.mLocalPlayer.mInventory` and calls `PlayerInventory.SortByType`, `SortByQuantity`, or `SortByName`. Those methods consolidate and rearrange the player's `maItemInventory` grid; they do not operate on a crate's `mItems` array or a connected crate group.

The modern UI path imposes an additional constraint:

- `MachineReadoutSource.Supports` admits `StorageCrateWindow` by exact runtime type. A custom window or subclass would fail that check and lose the current Toolkit presentation.
- `MachineReadoutSource` discovers controls by scanning the existing `GenericMachineManager.mWindowContents` objects for `GenericMachineEntryScript` entries. `MachineToolkitView` can render discovered controls as Toolkit buttons, but its button callback dispatches the control ID to the bound machine window.
- `GenericMachineManager.AddButton` is public, but creating a button alone does not provide a sort action. Toolkit dispatch ends at `StorageCrateWindow.ButtonClicked`, which returns `false`; the crate window currently creates no generic button controls.
- `RegisterEntityUI(string, BaseMachineWindow)` registers a window instance, not custom Toolkit controls or button callbacks. Replacing the registered window with a custom class would also fail the exact-type Toolkit check.

Therefore a modern sort button would need plugin-side UI injection into the existing Toolkit presentation, or a runtime patch/hook that preserves the exact built-in `StorageCrateWindow` type and handles a new action ID. Both are internal, version-sensitive workarounds rather than documented native mod extension points. Adding a normal legacy `AddButton` control is insufficient by itself. Neither workaround has been prototyped or runtime-tested.

If implemented, sort the **whole connected group** as one inventory: snapshot the `ItemBase` references from each crate's two slots in deterministic center/group order, sort occupied entries, place empty slots last, and write every resulting slot back without consolidating or modifying stacks. Phoenix exposes `StorageCrateWindow.SetSlotAndSendNetworkUpdate(Player, StorageCrate, int, ItemBase)`, which marks crate/UI state dirty and sends the slot interface command from a client. A plugin action should avoid sorting during an active drag and must validate the complete group before writing; network synchronization, item counts, UI refresh, and save/reload still require manual verification. The desired sort criterion (type, quantity, or alphabetical) remains a product choice; the stock player-inventory sort modes are references for behavior, not safe crate APIs.

### Evidence and remaining work

Earlier REA UI evidence IDs refer to assembly SHA-256 `4c07e8b59d60a1cf6b78959a764b2acf0e9ce48fba5d09e3fc054f1c44c2038a`; they identify the Toolkit allowlist and window rendering path. Current lifecycle evidence is REA ID `ev_4e5856899cb77ba1b1a0cf43b23a62f3ac5cd606f1feb6b2162136f392d38d8c` for Phoenix assembly SHA-256 `4f8528c0e9206a53d3e72ca6d113ff6a8fad5553f79aba7ccaa52f9e52e3e1a6`, MVID `6ed5297f-bdf9-4732-8786-8ae34835a109`; it confirms entity update dispatch is separate from the low-frequency scheduler. The sort-button inspection used REA managed-member evidence `ev_05c52fbe8b8f96b3aa8876a6af4825e7532fc05994869af32a9a9e869ddee383` (`MachineReadoutSource`, `StorageCrateWindow`, `InventoryPanelSortButton`, and registration types), `ev_119191110e575b06076b72d8228cf951afa4f18b5fd4a0130a503c9f1ae1f9f5` (`MachineToolkitView`), and `ev_6190e2baf104b1e1c6c0aa28e48f97f18113fd594e9990242cc3176be470e842` (`GenericMachineManager`, `GenericMachinePanelScript`, and `BaseMachineWindow`), all against the current assembly hash/MVID above. The user confirms that the current UI and adjacent-crate inventory work; no fresh log accompanies that confirmation. The Toolkit theme/color contents were not extracted; the blue presentation is user-observed. The assistant did not launch or control the game. Automation isolation, save/reload, and any sort-button workaround remain unverified.

## Phoenix terrain parser contract from REA

Earlier REA parser inspection used an `Assembly-CSharp.dll` snapshot with SHA-256
`d88e33bc388ee6cf9a7731e5773e6cadee6f74c7a390f8073c7bdc6c956bafd9`
and MVID `4ba6f739-0e36-4aa2-b3a7-76dd1a351d9b`. The current installed assembly
has a different identity, recorded above; the parser contract has not been
revalidated against that snapshot in this UI investigation.
The method and type evidence establishes:

- `TerrainData.LoadEntries` calls `XMLParser.ReadXML(string, Type)` for the
  mod's `TerrainData.xml` and deserializes an array of
  `OverrideTerrainDataEntry`. It then routes records through
  `OverrideExistingTerrainEntry` or `AddNewTerrainEntryFromMod`; the latter
  takes a `ModConfiguration` and an `OverrideTerrainDataEntry`.
- `XMLParser.ReadXML` calls `DeserializeObject`, which creates a .NET
  `XmlSerializer` for the supplied type and calls `Deserialize`.
- `OverrideTerrainDataEntry` is annotated
  `[XmlType(TypeName = "TerrainDataEntry")]`; its `Values` list is annotated
  `[XmlArray]` and `[XmlArrayItem("ValueEntry")]`. Thus the file's
  `ArrayOfTerrainDataEntry` root, `TerrainDataEntry` records, and nested
  `ValueEntry` elements are correct even though the actual mod parser uses the
  distinct override wrapper.
- New cube and cube-value keys must start with a unique author ID followed by
  `.` and the remaining key. Value keys must be globally unique; hardcoded
  numeric values are rejected for normal mods. The parser auto-assigns
  cube/value IDs. An existing entry is ignored unless `IsOverride` is set, and
  an override for a missing key is ignored.
- The runtime `ModEntityHandler` fields on standard terrain/value entries are
  marked `[XmlIgnore]`. The override wrapper instead exposes `ObjectName`,
  including on each value. However, `TerrainData.AddNewTerrainEntryFromMod`
  does not read this field when registering a new cube. The loader registers
  the cube key and `hasEntity` flag, then registers cube/value keys for runtime
  IDs; `ObjectName` is not passed to those mapping helpers. Thus setting
  `ObjectName=StorageCrate` does not select the retained entity or UI for this
  new namespaced entry.

This supersedes the earlier uncertainty about the XML root and element names.
The XML is sufficient for crafting and placement, but a plugin is needed to
connect the new mod key to an entity handler.

## Entity creation and UI binding from REA

The Phoenix assembly uses two different routes for mod entities:

- `ModManager.AddNewCubeType(string, bool)` records a mod cube key and its
  `hasEntity` flag. `AddNewCubeValue(string, ushort, string)` records
  namespaced cube/value keys against game-assigned numeric IDs. These methods
  do not bind an `ObjectName` to a built-in `eSegmentEntity` class.
- `ModManager.HandleEntityRegistrations` copies plugin registrations into the
  runtime-only `TerrainDataEntry.ModEntityHandler` or
  `TerrainDataValueEntry.ModEntityHandler` fields. `ModManager.CreateSegmentEntity`
  checks those fields and calls the plugin's
  `FortressCraftMod.CreateSegmentEntity(parameters, results)` callback.
- `ModRegistrationData` exposes `RegisterEntityHandler(string)` and
  `RegisterEntityUI(string, BaseMachineWindow)`. The UI registration takes a
  window instance. `StorageCrate` and `StorageCrateWindow` are public types in
  this build, so the intended adapter can register the mod key, construct the
  existing crate class, and register a mod-aware wrapper around
  `StorageCrateWindow`.

The installed `StorageCrate` constructor explicitly sets its entity type to
`StorageCrate`, and its neighbor lookup checks cube `526` and calls
`FetchEntity(eSegmentEntity.StorageCrate, ...)`. Phoenix assigns mod terrain
the generic `Mod` entity type and allocates cube IDs dynamically. The workspace
adapter in `mods/storage-crates-plugin/StorageCratesPlugin.cs` passes the
public callback fields `Segment`, `X`, `Y`, `Z`, `Cube`, `Flags`, `Value`, and
`LoadFromDisk` to `ModStorageCrate`. The subclass changes `mType` to `Mod`,
reuses the built-in crate's inventory and serialization, and recomputes
connected groups using the dynamic cube ID and mod entity lookup. It also
rebuilds group membership after network updates and deletion. The user has
confirmed that the mod loads, its crate UI opens, and adjacent crates share
inventory. The project targets .NET Standard 2.1 and builds against the
installed Phoenix managed assemblies.

### Adjacent-crate grouping diagnosis and current status

The original neighbor-scan failure was traced to
`ModStorageCrate.GetConnectedCrates()`. It called
`WorldScript.instance.GetSegment(x, y, z)` directly and skipped a neighbor when
that returned `null`. Phoenix's retained
`StorageCrate.SearchForCrateNeighbours` tries the inherited
`MachineEntity.AttemptGetSegment(x, y, z)` first, then falls back to
`WorldScript.instance.GetSegment`. `AttemptGetSegment` can query the machine's
own frustum cache and request a missing segment; on a client,
`WorldScript.GetSegment` instead looks through the player's frustum. The
mod's earlier scan omitted the lookup path used by the game's own crate search.

This matches a boundary case in the current `Player.log`: two adjacent crate
creation records have X coordinates ending in `...6991` and `...6992`. Phoenix
segments are 16 cubes wide, so those positions have local X values 15 and 0
and lie in different segments. The log also shows the UI initializing each
crate as a center, consistent with the crates being treated as separate
singletons. The log does not record the result of each neighbor lookup, so the
specific null return is a high-confidence explanation, not a directly observed
runtime trace.

The fix now uses that same lookup order and verifies that the resolved segment
is in a good state. If any adjacent segment is unavailable, or a matching mod
cube has not yet produced its `ModStorageCrate` entity, the scan marks the
result incomplete. `LowFrequencyUpdate()` then returns without changing group
membership or clearing the crate's low-frequency-update flag. A confirmed
different cube is treated as an empty neighbor.

At the time of this log check, the user still did not see neighboring
inventory. There was no usable log from that run: the current `Player.log` was
empty (0 bytes), and `Player-prev.log` was last written on Dec 18, before the
updated DLL was built on Dec 19. That previous log shows the plugin registering,
two crate entities loading from disk at X coordinates ending in `...6992` and
`...6991`, and the generic machine window opening twice. It contains no
per-scan or group-result diagnostics. After the later network-state/UI fix, the
user confirmed that adjacent crates do show shared inventory; no newer log was
provided, so that success is user-reported runtime evidence rather than a
log-verified trace.

Static inspection identified a second group-state loss path. Phoenix's
`StorageCrate.ReadNetworkUpdate` restores center membership using hard-coded
cube `526` and `eSegmentEntity.StorageCrate` lookups. The earlier mod override
called `ResetGroup()` immediately after that base deserialization, discarding
the received center/link state before its asynchronous mod-aware rescan. The
crate window then called `EnsureWindowCenter()`, which could turn an unresolved
crate into a singleton center; `StorageCrateWindow.DrawWindow` only adds slots
from the center's `mConnectedCrates`.

The user previously confirmed a build using this mod-aware scan and group-state
synchronization: adjacent crates displayed shared inventory. Switching to the
built-in window made the modern Toolkit UI work, but initially exposed a missed
`mbNeedsUnityUpdate` gate. The current code enables that flag for mod crates
while their group is unresolved or dirty, runs the throttled, bounded neighbor
scan from `UnityUpdate`, and clears the flag after a complete scan. Incomplete
scans retry; changed crates are marked for the built-in window to refresh. A
completed multi-crate scan logs its group size. The user has now manually
confirmed that adjacent crates interconnect with the current Toolkit UI. This
is user-reported runtime evidence; older logs predate the final fix. Save/reload
and automation isolation remain unverified.

## Phoenix mod support and installation route

### Native manager found in the installed build

The Phoenix assembly contains `ModManager`, `ModConfiguration`, `ModConfigurations`, `ModMappings`, `ModRegistrationData`, `FortressCraftMod`, `ServerMod`, and Workshop UI/status types. REA inspection of `ModManager` found:

- `GetModPath`, `LoadClientMods`, `LoadModConfiguration`, `RegisterModHandlers`, and `LoadPlugins`.
- `LoadModConfiguration` reads `mod.config` and deserializes a `ModConfiguration`; configuration fields include ID, name, version, local/server-only flags, path, and Workshop metadata.
- `LoadPlugins` searches for `plugin_*.dll`, checks whether that mod's plugin has been security-confirmed, loads assemblies, finds `FortressCraftMod` subclasses, and adds them to a game object.
- `FortressCraftMod.Register()` and `ModRegistrationData` entity-handler and entity-UI registration methods are present. `ModManager` also has automatic item/cube registration methods and Workshop subscribe/upload code.

The Windows path is derived by Phoenix's `GetModPath` from `LocalApplicationData`, the game's company/product names, and `Mods`. For this install that resolves to:

```text
%LOCALAPPDATA%\ProjectorGames\FortressCraftPhoenix\Mods
```

That folder exists and was empty when inspected. This is separate from the supplied save/data root under `%USERPROFILE%\AppData\LocalLow\ProjectorGames\FortressCraftPhoenix`. The `Injections` folders are also separate: the installed `Default\Injections` contains `.schematic` and `.biome.xml` content, and the user-data `Injections\Basic` folder was empty. These injection files are not evidence of the code-mod API.

### Documentation and public-support caveat

The Phoenix install ships `Default\FortressCraft Evolved Modding API.pdf` (Patch 23). It documents a package shaped like `Mods\<ModId>\<Version>\mod.config`, with XML under the version folder and optional `plugin_*.dll` files beside `mod.config`. It describes plugins as `FortressCraftMod` subclasses and documents entity-handler and machine-UI registration. Its Windows path and .NET 3.5 instructions are specifically for Evolved; do not assume the framework target or every XML convention transfers unchanged to Phoenix.

The Phoenix binary provides stronger evidence that a native manager exists in this build than the old PDF does. However, the developer's April 2025 Steam discussions describe Phoenix as having infrastructure laid for future modding/custom assets, and note that not all planned features would be in the first Early Access version. There is no Phoenix-specific API guide in the installed files. Therefore:

- Prefer the built-in manager over installing BepInEx/MelonLoader; neither external loader was found in the game install.
- Develop and test as a local mod first. The native Workshop submit/update path is present, but this mod has not been uploaded. See the release checklist below.
- Compile against the current Phoenix managed assemblies only after confirming the supported target/framework for this build. Do not reuse Evolved's .NET 3.5 target without testing.

### Workshop procedure and Storage Crates readiness

Static inspection of the installed Phoenix assembly found a native
`ModManager` Workshop dialog and upload path. It creates a new Workshop item or
starts an update to an existing one, sets the listing metadata/content, and
submits it through Steam UGC. It also checks Steam/author setup, requests
code-of-conduct acceptance, and looks for a preview named `SteamPreview.png`.
This is static evidence only; the exact menu path and a successful upload have
not been verified in-game.

For a first submission:

1. Build the plugin against the installed Phoenix Managed assemblies and test
   the mod locally in a disposable world.
2. Use Phoenix's native Workshop submit action, follow its author and
   code-of-conduct prompts, and create a new item. Add the Workshop title,
   description, tags, visibility, and `SteamPreview.png`.
3. Check the published item's content root: `mod.config` must be at the root,
   alongside `Xml\` and `plugin_MaddoScientisto.StorageCrates.dll`; avoid an
   extra `1\` directory layer. The inspected Workshop example is flat at item
   root, while this source project uses `mods\storage-crates\1\` for local
   installation.
4. Record the Workshop item ID generated by Phoenix. Use the existing item for
   later updates, then verify the listing's public visibility and subscribe to
   it for a clean install test.

The current package contains `mod.config`, both XML files, and the plugin DLL.
The Workshop-facing README is staged at
[`../mods/storage-crates/1/README.md`](../mods/storage-crates/1/README.md);
the publisher payload must also include it. The published Workshop item is
[Storage Crates](https://steamcommunity.com/sharedfiles/filedetails/?id=3861198883)
(ID `3861198883`), now recorded in the version 2 `mod.config` for updates. A
successful update through Phoenix has not been verified. A `SteamPreview.png`
is present at the mod root and must be included separately from versioned
content.
The code license and a project-specific AI/model disclosure are also not yet
specified and must be settled before a public release.

The plugin build completed with zero warnings and errors, and
`um publish check .\mods\storage-crates --game "<Phoenix install folder>"`
reported six files, zero failures, and zero warnings. These checks do not
validate in-game behavior, the Workshop preview, or the final Steam content
layout. The package is build/lint clean, but is not yet fully release-ready.

## Recommended implementation

1. **Keep the data entry and recipe.** They already provide the craftable, placeable block. Keep author-prefixed keys and do not include Evolved's cube/value/texture numbers.
2. **Use the adapter already in the project.** `mods/storage-crates-plugin/StorageCratesPlugin.cs` registers the mod terrain key with `RegisterEntityHandler`, checks that the terrain key resolves, creates `ModStorageCrate` with the supplied callback parameters, and registers Phoenix's built-in `StorageCrateWindow` for that key. `ModStorageCrate` preserves the generic `Mod` entity type and handles adjacency using the assigned mod cube ID; the built-in class's `526`/`StorageCrate` group lookup cannot be used directly for a mod block. Its scan follows Phoenix's `AttemptGetSegment`/`GetSegment` lookup order, retries incomplete neighbor lookups on entity updates, and logs pending/resolved scans. Its `.NET Standard 2.1` project builds against the Phoenix Managed directory supplied through `FortressCraftPhoenixManagedDir`.
3. **Validate in a disposable single-player world.** If Phoenix asks to security-confirm the plugin, review and approve the local plugin before enabling it. Check that the crate opens and supports manual item transfer, neighboring crates group correctly, automation cannot transfer items, and contents survive save/reload.
4. **Add variants only after the base crate works.** Use unique stable keys and recipes, and test with the same mod version on all participants before multiplayer use.

### Acceptance checks

- Recipe appears at the intended progression point and crafts one crate.
- Placing it opens the simple inventory UI; the user confirmed the UI opens, but item transfer has not been separately confirmed.
- Adjacent crates display shared inventory; the user confirmed that the group-state/UI synchronization fix works. Automation isolation is still unverified.
- Contents and grouping survive save/reload; placement, pickup, and destruction do not lose items.
- No Evolved numeric IDs, game assemblies, extracted game assets, or decompiled source are included in the mod package.

## Unknowns to resolve in the first prototype

- Do the confirmed adjacent groups and slot updates persist across save/reload and across segment boundaries?
- The adapter's adjacency scan has no explicit numeric crate-count cap, but very large groups have not been tested and the practical game/UI maximum is unknown. How should the panel handle a group whose physical slots no longer fit?
- Do automation isolation and save/reload behavior work as intended?
- Are Phoenix's old crate model, textures, and icon still present and correctly referenced?
- Does this build require a specific activation/order setting for XML mods in multiplayer?

## Sources and evidence quality

**Primary, installed artifacts:** Phoenix and Evolved `Assembly-CSharp.dll`; both games' `Default\Data\TerrainData.xml` and `ManufacturerRecipes.xml`; the shipped Evolved Patch 23 API PDF. REA inspected the current Phoenix managed assembly without loading or executing it; the current UI evidence IDs and assembly identity are listed above. The exact runtime type allowlist, Toolkit overlay setup, scale configuration, and NGUI suppression were also checked against the installed assembly. An earlier `Player.log` recorded built-in-window dispatch followed by `StorageCrateWindow.SpawnWindow` warnings because `GetCenter()` returned null; that predates the provisional-center fix. The user later confirmed that the modern Toolkit UI opens and adjacent crates share inventory. This is runtime confirmation reported by the user; no matching fresh log was provided. The Toolkit theme/color contents were not extracted, so the blue background is user-observed and the 1920x1080 scaling configuration is static evidence. The assistant did not launch or control the game. Automation isolation and save/reload remain unverified.

**Primary, public:** [Phoenix Steam store page](https://store.steampowered.com/app/1038080/FortressCraft_Phoenix/) lists Steam Workshop. Developer posts: [“What's the difference between Phoenix and Evolved?”](https://steamcommunity.com/app/1038080/discussions/0/604152368068619836/) and [“Why should I buy Phoenix when I have Evolved?”](https://steamcommunity.com/app/1038080/discussions/0/604152368068619858/), both posted April 2, 2025. These describe development intent, not the current mod API contract.

**Historical/community reference:** The Evolved PDF points to [FCE_Mod_Tutorial](https://github.com/steveman0/FCE_Mod_Tutorial), a public FortressCraft: Evolved tutorial/template. It is not a Phoenix-validated starter project.

**Searches and gaps:** Checked the local modding knowledge base, searched web queries for Phoenix modding/loaders and GitHub repositories, and searched Steam discussions for “modding.” The GitHub repository search for [`"FortressCraft: Phoenix" mod`](https://github.com/search?q=%22FortressCraft%3A+Phoenix%22+mod&type=repositories) returned no repositories. Google search pages were JavaScript-only in this fetch, so Steam and GitHub pages were used directly. No screenshot or Toolkit theme asset was inspected for this UI investigation.
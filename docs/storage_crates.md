# Storage Crates for FortressCraft: Phoenix

## Conclusion

Phoenix still ships `StorageCrate` and `StorageCrateWindow`, but direct construction of `StorageCrate` is not sufficient for a mod block. The built-in constructor tags the entity as `eSegmentEntity.StorageCrate`, while a mod terrain block is loaded as `eSegmentEntity.Mod`; the prior save-load error is consistent with that mismatch. The built-in grouping code also hardcodes cube `526` and looks up `eSegmentEntity.StorageCrate`, so it cannot discover dynamically assigned mod cubes. The adapter uses a `ModStorageCrate` subclass that retains the built-in inventory and persistence while identifying as `Mod` and grouping adjacent mod crates by their assigned cube type. The user confirmed that the crate inventory opens and that adjacent crates now show their shared inventory after the group-state/network synchronization fix. The latest build compiled successfully. Automation isolation and save/reload behavior remain unverified.

Phoenix's build also contains a mod manager and a plugin API. Its exact compatibility contract is less certain: the installed API PDF is for FortressCraft Evolved (Patch 23), not Phoenix, and the developer described Phoenix modding as groundwork for future support. Treat the PDF as a useful starting reference, not a Phoenix guarantee; verify against this installed build in a disposable single-player world.

## Prototype status

A mod project is in [`../mods/storage-crates`](../mods/storage-crates). It defines the author-prefixed `MaddoScientisto.StorageCrate` terrain and value keys, sets `ObjectName` and `IconName` to `StorageCrate`, and declares a five-`WoodenPlanks` recipe gated by `Base Building`. The user manually confirmed that the data-only version loads, crafts, and places, but the crate was not interactable. The pre-fix `Player-prev.log` confirms the mod was added and records a failure to create a `Mod` entity while loading a saved segment. It does not show a plugin-load exception or plugin security-confirmation error. The pre-fix `Player.log` also reported that the source subfolder `plugin` had no mod configuration file; that folder was inside the deployed mod through the workspace symlink. Plugin sources have been moved to the sibling [`../mods/storage-crates-plugin`](../mods/storage-crates-plugin) project, leaving only the version package in the scanned mod directory. The adapter verifies the terrain key before registering, emits registration/entity diagnostics, and returns a `ModStorageCrate` tagged as the generic mod entity type. Its group search uses the mod's runtime cube ID rather than legacy cube `526`. The user confirmed that the crate UI opens and that adjacent crates now display their shared inventory. The latest code preserves group state through network updates, scans mod entities before opening the window, and emits pending/resolved scan diagnostics. Automation isolation and save/reload remain unverified.

An on-disk comparison with the official Workshop example **Brain Maker** (item `3853119022`) confirms that our mod uses the same core `ModConfiguration` fields and `Xml\ManufacturerRecipes.xml` / `ArrayOfCraftData` recipe layout. The example uses `<ChangeNode>`; the crate mod now matches that Phoenix-specific spelling instead of the legacy guide's `<ChangeNote>`. Brain Maker has no `TerrainData.xml`, so it does not validate the crate block schema, texture fields, or entity binding. Its Workshop item is also flattened at the item root; the local crate project remains in the versioned folder layout described by the legacy mod guide.

## What was inspected

- Phoenix: Steam AppID `1038080`; installed build reported as `0.57a - Convey Or Die!`; Unity Mono `6000.2.7f2`.
- The folder supplied as “original FortressCraft” is **FortressCraft Evolved**, Steam AppID `254200`, not FortressCraft Classic.
- REA inspected managed metadata and selected members from both games' `Assembly-CSharp.dll` files without loading or executing them. Phoenix assembly SHA-256: `d88e33bc388ee6cf9a7731e5773e6cadee6f74c7a390f8073c7bdc6c956bafd9`; Evolved: `fa07f3883968d023edaec36b48d3487a5080826b3d7d86345bd5518799dfa42c`.
- The agent did not launch the game or change installed game files, saves, or user data. The user manually confirmed that the latest crate UI opens.

## The original crate's behavior

The Evolved data defines a `StorageCrate` terrain entry with an entity, plus color values. Its manufacturer recipe makes one crate from five `WoodenPlanks`, requires `Base Building`, and describes it as small storage that cannot be automated; neighboring crates can be connected to grow the shared capacity. The color variants are optional follow-up content and use a crate plus colored canvas.

Relevant installed files:

- `SteamLibrary\steamapps\common\FortressCraft\64\Default\Data\TerrainData.xml` — `StorageCrate` entry near line 9793, including legacy cube type `526`, default value `3801`, and color values.
- `SteamLibrary\steamapps\common\FortressCraft\64\Default\Data\ManufacturerRecipes.xml` — simple-crate recipe near line 4267.

The Evolved crate's `IconName` is the string `StorageCrate`; its texture fields use Evolved index `173`. The prototype references the icon name but keeps Phoenix's existing texture index `4` as a placeholder. Do **not** copy Evolved numeric IDs or texture indices into Phoenix. The Evolved mod API documentation says mod IDs are mapped per world and assigned by the game; use stable keys, not hand-assigned numeric IDs.

## What Phoenix already has

REA found these types and enum values in Phoenix's shipped assembly:

- `StorageCrate` and `MassStorageCrate`
- `StorageCrateWindow` and `MassStorageCrateWindow`
- `eSegmentEntity.StorageCrate` and `eSegmentEntity.MassStorageCrate`

The simple `StorageCrate` has an item-array field and crate-group methods (finding a center, joining/splitting groups, and save/load). Its public constructor accepts the segment, coordinates, cube type, orientation, value, and a boolean flag. `StorageCrateWindow` has a public parameterless constructor and exposes item-add, remove, slot, and drag/drop methods. By contrast, `MassStorageCrate` has explicit network storage methods such as `StoreInNetwork`, `StoreItem`, and `RemoveNetworkItem`, along with its mass-storage inventory and port types. This matches the distinction the mod needs to preserve: manually managed crates, not another mass-storage endpoint.

The default Phoenix data does not appear to expose the simple crate:

- `SteamLibrary\steamapps\common\FortressCraft  Phoenix\Default\Data\TerrainData.xml` has no `StorageCrate` terrain key.
- `SteamLibrary\steamapps\common\FortressCraft  Phoenix\Default\Data\ManufacturerRecipes.xml` has the mass-storage recipe, but no simple `StorageCrate` craft entry.
- Phoenix still has `WoodenPlanks` and `Base Building`, so the old recipe's ingredients and research are available as possible inputs; the exact recipe category/progression should still be checked in game.

The installed assembly contains the classes and enum values; the user has confirmed that the mod's retained crate UI opens and that adjacent crates display shared inventory. Automation isolation, save/reload behavior, and a replacement UI are not verified.

## Hopper-style crate UI: findings and implementation requirements

The current UI is a deliberate registration, not a UI accidentally supplied by the mod package. In `GenericMachineManager.FillWindows`, Phoenix maps built-in `StorageCrate` entities to `StorageCrateWindow` and built-in `StorageHopper` entities to `StorageHopperWindowNew`. `GenericMachinePanelScript` invokes the selected window's `SpawnWindow`. The plugin registers `ModStorageCrateWindow` for the mod key; this class currently checks/rebuilds the crate group and delegates drawing to Phoenix's retained `StorageCrateWindow`. The user has confirmed that this UI opens and that the grouped inventory works.

### What the two windows actually model

- **Crates are physical slots, not a compact item list.** `StorageCrate.STORAGE_CRATE_SIZE` is `2`, and its constructor creates `mItems` with two entries. A group therefore has two real slots per crate. The retained window displays the center crate and each connected crate, using control names of the form `crate{groupIndex}item{slotIndex}`. Keeping empty slots visible is important: each slot belongs to a specific crate and is a valid destination for a manual drag/drop.
- **The retained crate window already implements crate-specific transfers.** `GetDragItem`, `RemoveItem`, and `HandleItemDrag` read/write the appropriate crate's `mItems`; drag/drop supports moving and merging stacks. Its `ButtonClicked` returns `false`, so it does not implement the hopper's click-to-take behavior. Client edits use the `StorageCrateWindow` / `SetSlot` interface command; the built-in handler targets a `StorageCrate`, updates its slot, and marks the crate dirty. `ModStorageCrate` is a `StorageCrate` subclass, so this preserves the correct crate storage and network path.
- **The hopper window presents a different data model.** `StorageHopperWindowNew` reads the hopper's `maItemInventory`, counts non-null entries with `CountUnique`, and maps visible item positions back through `GetNthItemSlot`. Its panel shows item icons and stack counts in a five-column arrangement, plus capacity/status information. The hopper's `TotalCapacity` and `UsedCapacity` describe hopper storage; they are not valid crate capacity fields.
- **The hopper window also adds hopper-only actions.** Left-click and right-click take hopper items in different quantities; drag/drop stores items through hopper-specific methods. Its network handler validates that the target is a `StorageHopper`. It additionally handles permissions, vacuuming, capacity, and other hopper behavior. Registering `StorageHopperWindowNew` directly for the crate is therefore unsafe, and its `TakeItems`, `StoreItems`, and network handler cannot be reused for a crate.
- **The visual controls are reusable.** Both windows use `BaseMachineWindow` and `GenericMachineManager`. The installed manager exposes layout operations such as `AddIcon`, `UpdateIcon`, `AddLabel`, `UpdateLabel`, `AddBigLabel`, `AddButton`, and `AddTabButton`; `BaseMachineWindow` exposes virtual spawn, update, redraw, click, hover, and drag/drop methods. A new Unity canvas or separate UI framework is not needed.

### Recommended design

1. Keep the existing mod UI registration and `EnsureWindowGroup()` check. Modernize `ModStorageCrateWindow` itself (or replace it with a crate-specific `StorageCrateWindow` subclass); do not register `StorageHopperWindowNew`.
2. Render the group's center and connected crates in the same deterministic order as the working group scan. Keep two visible slots per crate and preserve the `crate{groupIndex}item{slotIndex}` names. This allows the inherited crate-specific drag, drop, hover, and slot parsing code to address the correct physical crate. Use `GenericMachineManager` icons/labels to adopt the hopper-style machine-panel presentation and show each occupied stack's count.
3. If showing a summary, report occupied slots out of total slots (`2 × group size`) rather than using hopper `UsedCapacity` / `TotalCapacity`. The group UI must refresh its layout when group membership changes, and refresh icons, stack-count labels, and the summary after crate slot/network updates. `StorageCrateWindow.UpdateMachine` redraws on `mbNetworkUpdated` and refreshes icons when its item-dirty state is set; any added labels need corresponding refresh logic as well.
4. Preserve crate networking and save behavior. Reuse the retained crate drag/drop and `StorageCrateWindow.SetSlot` route where possible; do not mutate `mItems` from a new client-only path without the existing dirty/network handling. If a click-to-take action is desired, implement and validate it as a crate-specific transfer rather than calling hopper transfer methods.
5. Keep the crate non-automatable: do not add hopper permissions, vacuuming, crafting-into-storage, or storage-network endpoints. Start by changing presentation and keeping existing manual drag/drop semantics; click-based take amounts are a separate behavioral change.
6. Manually verify the panel with one crate, a multi-crate group (including a segment boundary), empty and stacked slots, transfers in both directions, and a network/update refresh. Very large group layout/scroll behavior has not been established statically and must be checked before promising unlimited visible slots.

The current retained UI remains in place; no hopper-style redesign has been implemented. The user-confirmed group behavior validates the data model and neighbor enumeration needed for the redesign, but does not validate any new window layout or interaction.

**Evidence for this comparison:** The installed Phoenix `Assembly-CSharp.dll` has SHA-256 `d88e33bc388ee6cf9a7731e5773e6cadee6f74c7a390f8073c7bdc6c956bafd9`. `GenericMachineManager.FillWindows`, `GenericMachinePanelScript`, `StorageCrate.STORAGE_CRATE_SIZE`, `StorageCrateWindow` spawn/update/drag/network methods, `StorageHopperWindowNew` layout/transfer methods, `BaseMachineWindow`, and `ModRegistrationData.RegisterEntityUI` were inspected without executing game code. The REA MCP process exited before initialization during this latest inspection, so the detailed UI comparison is attributed to local ILSpy decompilation, not new REA evidence. Static inspection does not prove a custom window will render or behave correctly at runtime.

## Phoenix terrain parser contract from REA

REA inspected the installed `Assembly-CSharp.dll` (SHA-256
`d88e33bc388ee6cf9a7731e5773e6cadee6f74c7a390f8073c7bdc6c956bafd9`,
MVID `4ba6f739-0e36-4aa2-b3a7-76dd1a351d9b`) without loading or executing it.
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
confirmed that the mod loads and its crate UI opens; adjacent crates do not
currently merge. The project targets .NET Standard 2.1 and builds against the
installed Phoenix managed assemblies.

### Current adjacent-crate merge failure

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

The latest fix removes that unconditional group reset, queues the mod-aware
rescan after network reads, and performs a complete mod-aware scan before
opening the inventory. It no longer promotes an unresolved crate to a
singleton: if a neighbor segment or matching crate entity is unavailable, the
window is deferred and the unresolved reason is logged once per distinct
reason for that crate. A changed complete group logs its center and crate
count. This build compiled against the installed Phoenix managed assemblies
with zero warnings and errors, and the user subsequently confirmed that the
adjacent-crate inventory now works. No fresh log was provided to correlate that
manual result with the diagnostic messages.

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
- Develop and test as a local mod first. The Workshop API is present, and Steam lists Workshop as a feature, but publishing is not needed for this mod.
- Compile against the current Phoenix managed assemblies only after confirming the supported target/framework for this build. Do not reuse Evolved's .NET 3.5 target without testing.

## Recommended implementation

1. **Keep the data entry and recipe.** They already provide the craftable, placeable block. Keep author-prefixed keys and do not include Evolved's cube/value/texture numbers.
2. **Use the adapter already in the project.** `mods/storage-crates-plugin/StorageCratesPlugin.cs` registers the mod terrain key with `RegisterEntityHandler`, checks that the terrain key resolves, creates `ModStorageCrate` with the supplied callback parameters, and registers `ModStorageCrateWindow` for that key. The window opens only after a complete mod-aware group scan; it defers when neighbor data is unresolved rather than initializing a false singleton. `ModStorageCrate` preserves the generic `Mod` entity type and handles adjacency using the assigned mod cube ID; the built-in class's `526`/`StorageCrate` group lookup cannot be used directly for a mod block. Its scan follows Phoenix's `AttemptGetSegment`/`GetSegment` lookup order, preserves received group state, and logs pending/resolved scans. Its `.NET Standard 2.1` project builds against the Phoenix Managed directory supplied through `FortressCraftPhoenixManagedDir`.
3. **Validate in a disposable single-player world.** If Phoenix asks to security-confirm the plugin, review and approve the local plugin before enabling it. Check that the crate opens and supports manual item transfer, neighboring crates group correctly, automation cannot transfer items, and contents survive save/reload.
4. **Add variants only after the base crate works.** Use unique stable keys and recipes, and test with the same mod version on all participants before multiplayer use.

### Acceptance checks

- Recipe appears at the intended progression point and crafts one crate.
- Placing it opens the simple inventory UI; the user confirmed the UI opens, but item transfer has not been separately confirmed.
- Adjacent crates display shared inventory; the user confirmed that the group-state/UI synchronization fix works. Automation isolation is still unverified.
- Contents and grouping survive save/reload; placement, pickup, and destruction do not lose items.
- No Evolved numeric IDs, game assemblies, extracted game assets, or decompiled source are included in the mod package.

## Unknowns to resolve in the first prototype

- Will the crate-specific hopper-style panel layout and its extra count/status labels render and refresh correctly at runtime?
- How should the redesigned panel handle very large crate groups if all physical slots do not fit?
- Do automation isolation and save/reload behavior work as intended?
- Are Phoenix's old crate model, textures, and icon still present and correctly referenced?
- Does this build require a specific activation/order setting for XML mods in multiplayer?

## Sources and evidence quality

**Primary, installed artifacts:** Phoenix and Evolved `Assembly-CSharp.dll`; both games' `Default\Data\TerrainData.xml` and `ManufacturerRecipes.xml`; the shipped Evolved Patch 23 API PDF. REA previously inspected parser and mod API metadata/CIL without executing code. The detailed UI and grouping comparisons use local ILSpy decompilation; the REA MCP process again exited before initialization during the latest UI inspection. The user confirmed the current crate UI opens and that adjacent crates display shared inventory. The populated `Player-prev.log` predates the latest build, and the current `Player.log` was empty during the earlier diagnosis; no fresh log verifies the latest successful test. A hopper-style crate UI has not been implemented or runtime-tested. Automation isolation and save/reload remain unverified.

**Primary, public:** [Phoenix Steam store page](https://store.steampowered.com/app/1038080/FortressCraft_Phoenix/) lists Steam Workshop. Developer posts: [“What's the difference between Phoenix and Evolved?”](https://steamcommunity.com/app/1038080/discussions/0/604152368068619836/) and [“Why should I buy Phoenix when I have Evolved?”](https://steamcommunity.com/app/1038080/discussions/0/604152368068619858/), both posted April 2, 2025. These describe development intent, not the current mod API contract.

**Historical/community reference:** The Evolved PDF points to [FCE_Mod_Tutorial](https://github.com/steveman0/FCE_Mod_Tutorial), a public FortressCraft: Evolved tutorial/template. It is not a Phoenix-validated starter project.

**Searches and gaps:** Checked the local modding knowledge base, searched web queries for Phoenix modding/loaders and GitHub repositories, and searched Steam discussions for “modding.” The GitHub repository search for [`"FortressCraft: Phoenix" mod`](https://github.com/search?q=%22FortressCraft%3A+Phoenix%22+mod&type=repositories) returned no repositories. Google search pages were JavaScript-only in this fetch, so Steam and GitHub pages were used directly. No screenshot was captured for the hopper-style UI comparison.
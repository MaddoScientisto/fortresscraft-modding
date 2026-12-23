# FortressCraft: Phoenix Modding

## Scope and compatibility

FortressCraft: Phoenix is Steam AppID `1038080`, built on Unity Mono. The
installed `PhoenixGameVersion.txt` reports `1.03c - Scrumping for cars`. The
latest available `Player.log` records an older session at
`1.02b - The morning after` on Unity `6000.2.7f2`; it is not runtime
confirmation of the installed `1.03c` build. The currently installed managed
game assembly is at
`SteamLibrary\steamapps\common\FortressCraft  Phoenix\FortressCraftPhoenix_Data\Managed\Assembly-CSharp.dll`
(SHA-256 `b3eff0cff3e6132d3af68f25abab2636daea265e7150fc1db5bf1a2f49f04463`,
MVID `1f50d8de-a9f8-43bd-a3ff-2644082f0576`; REA Evidence
`ev_59cc0d41a2f3b2fe0422c12b9c60c6012c013ceafce870d143a3dfd103a9f850`).

The supplied `SteamLibrary\steamapps\common\FortressCraft` installation is
FortressCraft Evolved (AppID `254200`), not FortressCraft Classic. Evolved and
Phoenix are separate games with separate assemblies and content data. Phoenix
contains an Evolved Patch 23 modding API PDF, but it is historical guidance,
not a Phoenix API contract. Do not copy Evolved numeric IDs, assets, framework
targets, or unverified XML assumptions into Phoenix.

## Locations

| Purpose | Path |
|---|---|
| Phoenix installation | `SteamLibrary\steamapps\common\FortressCraft  Phoenix` |
| Phoenix default data | `SteamLibrary\steamapps\common\FortressCraft  Phoenix\Default\Data` |
| Local Mods root | `%LOCALAPPDATA%\ProjectorGames\FortressCraftPhoenix\Mods` |
| User data and saves | `%USERPROFILE%\AppData\LocalLow\ProjectorGames\FortressCraftPhoenix` |
| Workshop content | `SteamLibrary\steamapps\workshop\content\1038080` |

Phoenix's `ModManager.GetModPath` resolves the local Mods root from
`LocalApplicationData` and the game's company/product names. This is separate
from the LocalLow user-data folder and the Steam Workshop content root. Keep
the game installation and user data read-only. Keep mod source and build
outputs in the workspace.

### Local workspace deployment

For a local workspace mod, expose the package root through a directory
symbolic link in the native Mods root. Name the link exactly as the `Id` in
`mod.config`; target the outer package directory containing its version
directory, not the version directory or plugin source project. This keeps
source and build output in the workspace and avoids copying files into the
game installation.

Check `<ModsRoot>\<ModId>` first. If it is already a directory symbolic link
resolving to the intended workspace package, verify its version files and make
no change. If any different entry exists at that name, stop and ask; do not
overwrite, remove, or repoint it. Create a link only when the entry is absent
and the user explicitly requests deployment:

```powershell
$modsRoot = Join-Path $env:LOCALAPPDATA 'ProjectorGames\FortressCraftPhoenix\Mods'
$packageRoot = '<absolute workspace package root>'
$modId = '<exact Id from mod.config>'
$linkPath = Join-Path $modsRoot $modId
New-Item -ItemType SymbolicLink -Path $linkPath -Target $packageRoot
```

Verify the resulting `LinkType` and `Target`, then confirm the version's
`mod.config` and any required `plugin_*.dll` resolve through the link. Workshop
mods use a separate path. Restart Phoenix and have the user enable and test
local mods manually; do not launch the game as part of deployment.

The Evolved guide documents a local package layout of
`<ModsRoot>\<ModId>\<Version>\mod.config` with XML under `Xml\` and an optional
plugin DLL beside the manifest. Phoenix has a native local Mods root and XML
loaders. A local version-folder package has loaded successfully in the current
installation, confirming that layout for this tested setup but not every
discovery or override rule. Workshop content is installed separately. One
inspected Phoenix Workshop item has `mod.config` directly at the item root;
this is an observed Workshop layout, not a reason to flatten local packages.

## Native mod API

Phoenix's managed assembly contains `ModManager`, `ModConfiguration`,
`ModConfigurations`, `ModMappings`, `FortressCraftMod`, `ServerMod`, and
`ModRegistrationData`. `ModManager` includes configuration loading, client-mod
loading, handler registration, plugin loading, and Workshop operations.
`mod.config` is deserialized as a `ModConfiguration`; observed configuration
fields include mod ID, name, version, local/server-only flags, and Workshop
metadata.

For code extensions, `LoadPlugins` searches for `plugin_*.dll`, applies the
game's plugin security confirmation, loads plugin assemblies, and attaches
classes derived from `FortressCraftMod` to a game object. `FortressCraftMod`
and `ModRegistrationData` expose entity-handler and entity-UI registration
surfaces. Prefer native XML data when it can use existing game behavior; use a
plugin only when the required behavior needs code.

The game's officially supported .NET target is undocumented. A plugin project
in this workspace targets .NET Standard 2.1, builds against the current
Phoenix managed assemblies, and has loaded in the user's test; treat that as a
working combination for this build, not a universal compatibility guarantee.
No BepInEx or MelonLoader installation was found in the inspected game folder;
an external loader is not required by the native mechanism described above.

### Supporting multiple game versions in code plugins

For future mods that need to patch internal game methods across Phoenix
releases, one possible approach is to keep a local, version-labeled copy of each
supported build's `FortressCraftPhoenix_Data\Managed` folder. Use these
snapshots as read-only references outside the deployed mod package. When the
game updates, compare the old and new `Assembly-CSharp.dll`, focusing on the
signatures and behavior of methods the mod actually patches.

At runtime, reflection can identify which target method signature is present
and select the corresponding version-specific patch implementation. A single
mod DLL can therefore support multiple method shapes without assuming that
every build exposes the same API. For Harmony transpilers, match meaningful
instruction patterns rather than fixed IL instruction positions, and report
clearly when the expected pattern is absent or ambiguous.

Compile against the oldest supported assembly set first to avoid accidental
dependencies on newer-only APIs, then compile against each newer set to check
for API drift. Compilation and assembly comparison are static checks, not proof
that a patch works at runtime; manually validate each supported game version.
This is a compatibility strategy, not a Phoenix-supported patching contract:
verify that Harmony itself can be resolved and used with the native plugin
loader for every target build. See the [Harmony project](https://github.com/pardeike/Harmony).

### Steam Workshop submission

The currently inspected Phoenix assembly contains a native Workshop
submit/update flow in `ModManager` (`ShowWorkshopSubmitDialog`,
`BeginSubmission`, and `UploadMod`). Static inspection found Steam UGC calls to
create an item or update one, set its title, description, visibility, tags and
content directory, and submit the update. The upload code looks for a preview
named `SteamPreview.png`; the assembly also contains author-ID validation and
code-of-conduct acceptance paths. This establishes that a native publisher is
implemented in this build, not that a submission has succeeded.

The Workshop loader reports a missing `mod.config` when it is absent from the
Workshop item's root. The inspected Workshop example is flat at that root, while
local mods use a version subfolder. When submitting a local versioned mod,
ensure the uploader sends the version folder's contents so the item root has
`mod.config`, `Xml\`, `README.md`, and any `plugin_*.dll` directly inside it;
verify the resulting Workshop item before making it public.

`SteamPreview.png` is selected separately as the Workshop preview, not from
the version content folder. Static inspection of `ModManager.UploadMod` shows
the game looks for this exact PNG filename in the mod root, beside the version
folder and outside it. For a versioned local mod the layout is:

```text
Mods\<ModId>\
  SteamPreview.png
  1\
    mod.config
    README.md
    plugin_<ModId>.dll
```

In this workspace, that means `mods\pinned-recipes\SteamPreview.png`, not
`mods\pinned-recipes\1\SteamPreview.png` beside `mod.config`. The Steamworks
primary-preview call supports PNG; no fixed pixel dimensions are specified in
the inspected API documentation. Use Phoenix's native uploader, retain the
Workshop ID it creates for future updates, and confirm the final item
visibility on Steam. Exact menu labels and a successful end-to-end upload have
not been manually verified.

The localized `Workshop_Not_A_Workshop_Mod` message says submission must be
started from the world-select screen. The separate
`Workshop_Author_Instructions` message is the author-allowlist gate:
`ModManager.PerformDefaultWorkshopAction` derives the author prefix from the
mod ID (the portion before the first `.`), reads lines from
`MyAuthorIds.txt` under `ModManager.GetModPath()` (the local Mods root), and
checks for that prefix. This is a local allowlist, not the numeric Steam ID
and not part of the Workshop payload. For example, an ID like
`AuthorName.ModName` requires `AuthorName` as a line in that file. These
conditions are established by static inspection; an end-to-end upload has not
been manually tested.

## Unity AssetBundles and rendering

The native plugin loader loads `plugin_*.dll`; this does not imply that Phoenix
automatically loads arbitrary AssetBundles found in a mod package. In a
plugin-based asset mod, keep the bundle in the versioned package and have the
plugin resolve its path relative to its own assembly location, then call
`AssetBundle.LoadFromFile` and `LoadAsset<T>`. Check both results and report
failures explicitly. Treat the bundle subfolder and asset names as the
plugin's own package contract, not Phoenix loader conventions.

Build the bundle for the target platform and use the Unity Editor version
reported by the game. Match the game's active render pipeline as well as its
package: having HDRP installed in the build project is not enough if no
`HDRenderPipelineAsset` is active in `GraphicsSettings`. A bundle built with
HDRP materials while the build project has no active HDRP pipeline may load
its meshes but render the materials magenta. For HDRP/Lit materials, assign
their color textures to the expected property (for example, `_BaseColorMap`)
and validate the shader and texture references in the built prefab.

Use the game's runtime log to identify the active graphics API instead of
assuming the Windows default. Phoenix was observed forcing Vulkan, so its
Windows bundle build had to include Vulkan in `PlayerSettings` graphics APIs.
For compiler-platform errors, resolve the reported number against the matching
Unity Editor enum; in the tested Unity version, platform `18` is Vulkan. Restore
the project's previous automatic/explicit API selection after bundle
generation.

A `-nographics` AssetBundle build can check serialization and asset references,
but cannot prove that a shader renders in Phoenix. A visible mesh with a
magenta surface is not successful material validation. Restart the game to
load the rebuilt bundle, inspect the fresh `Player.log` for shader diagnostics,
and verify the appearance in-game. The [asset-mod README](../mods/madoka-player-model/README.md)
and [MODLOG](../mods/madoka-player-model/MODLOG.md) record the concrete test
and its limits; do not treat its package paths or shader choices as universal
loader contracts.

## Machine windows and the modern Toolkit UI

The current build has both the legacy NGUI machine-window system and a modern
Unity UI Toolkit overlay called the **Machine Toolkit**. The Toolkit is not
simply a scaled version of an NGUI panel: `MachineToolkitSurface` creates a
`UIDocument` from the game's `MachineRuntime` visual tree, `ResearchIconAtlas`,
and `MainMenuInformationTheme`. Its panel settings are cloned from
`InventoryPanelSettings` and use `ScaleWithScreenSize` with a 1920x1080
reference resolution. When the Toolkit is active, `GenericMachinePanelScript`
hides the legacy NGUI panel. The blue-background appearance is user-observed;
the theme assets were not extracted.

Toolkit eligibility is decided by `MachineReadoutSource.Supports`, which
compares the window's exact runtime type against a built-in allowlist. The
current list includes `StorageHopperWindowNew` and `StorageCrateWindow`, but
not arbitrary mod-defined windows or subclasses. Recheck the allowlist against
the installed assembly when supporting another game build; inheritance from
an allowed class is not sufficient in this version.

`MachineReadoutSource` builds its controls from existing
`GenericMachineManager.mWindowContents` entries. `MachineToolkitView` presents
those controls and dispatches button IDs back to the bound `BaseMachineWindow`
callbacks. The native `RegisterEntityUI(string, BaseMachineWindow)` API
registers a window instance; it does not register custom Toolkit elements or
actions. `GenericMachineManager.AddButton` can create a legacy control, but it
does not supply a new action handler: the Toolkit still dispatches to the
window's button callback. Thus, a window being eligible for the modern
presentation does not imply that a plugin can extend its Toolkit controls
through a supported API. A custom control or callback would require a
plugin-side UI injection or runtime patch, which is version-sensitive and not
covered by the native registration contract.

For a mod that can reuse an eligible built-in window, registering that exact
window type preserves the built-in Toolkit path. Use this only when its entity
and data behavior are compatible; otherwise, document the UI extension as an
unsupported workaround and manually verify it. For a current-build example and
evidence, see [Storage Crates analysis](./storage_crates.md).

## Entity handlers and update scheduling

For code-backed entities, `hasEntity` and `ObjectName` in terrain XML do not
bind a mod key to a game entity class. `ModManager.AddNewCubeType` records a
mod cube key and its entity flag; `ModManager.HandleEntityRegistrations`
applies plugin handler registrations to runtime-only terrain/value fields.
`ModManager.CreateSegmentEntity` then calls the registered
`FortressCraftMod.CreateSegmentEntity` callback. Phoenix assigns mod terrain
the generic `Mod` entity type and allocates its numeric IDs dynamically.
Inspect built-in entity code before reusing it: hard-coded standard entity
types or numeric cube IDs may not recognize mod-assigned IDs.

The current build also gates `Segment.UnityUpdate` on the entity's
`mbNeedsUnityUpdate` flag. `mbNeedsLowFrequencyUpdate` is a separate scheduling
flag and does not request `UnityUpdate` dispatch. A plugin that relies on
`UnityUpdate` must request that dispatch while work is pending and clear the
flag when it has completed; retry unresolved world/entity lookups rather than
marking an incomplete operation complete. This behavior is static evidence
from the current assembly (REA `ev_4e5856899cb77ba1b1a0cf43b23a62f3ac5cd606f1feb6b2162136f392d38d8c`),
not proof of a particular mod's runtime result.

`CubeHelper.IsCubeSelectable` accepts object-backed terrain (`hasObject`) even
when it is non-solid, and `PlayerBlockPicker.PickBlock` resolves the entity at
the selected voxel. This allows selectable, passable objects without setting
`isSolid=true`. However, `SegmentMeshRenderer.RenderSegment` can request an
entity's `SpawnGameObject` through `SegmentEntity.RequestGameObject` on its
render worker. Custom overrides must defer Unity object creation to the
main-thread `UnityUpdate` path rather than calling Unity APIs directly.

In the current Phoenix build, `EntityManager.DeleteEntity` calls `CleanUp` and
`OnDelete`, clears `mWrapper` if present, and removes the entity; it does not
call `DropGameObject`. Custom Unity visuals held outside `mWrapper` therefore
need explicit cleanup from `OnDelete`. If deletion can occur off the Unity
main thread, enqueue that cleanup for a main-thread callback rather than
destroying Unity objects directly from `OnDelete`.

The Icon Signs projector provides a user-confirmed runtime example on this
build: Build Gun removal cleared its separately anchored hologram after
`OnDelete` queued cleanup for the plugin's Unity `Update` callback. This
validates the cleanup pattern for that entity; see the
[Icon Signs analysis](./icon-signs-analysis.md) for its scope and remaining
verification.

## XML data formats

`XMLParser.ReadXML(string, Type)` uses .NET `XmlSerializer`. The native mod
loader does not load every XML file found in `Default\Data`; it has specific
paths and types:

| Mod file | Deserialized type | Root and record element | Notes |
|---|---|---|---|
| `mod.config` | `ModConfiguration` | `ModConfiguration` | Mod metadata. |
| `Xml\Items.xml` | `OverrideItemEntry[]` | `ArrayOfItemEntry` / `ItemEntry` | Supported by the inspected Phoenix 1.03c loader; new keys need the author's ID prefix and Phoenix assigns numeric IDs. |
| `Xml\TerrainData.xml` | `OverrideTerrainDataEntry[]` | `ArrayOfTerrainDataEntry` / `TerrainDataEntry` | Wrapper type keeps the base terrain element names. |
| `Xml\Ores.xml` | `ModCustomOreGenerationParams[]` | Expected `ArrayOfModCustomOreGenerationParams` / `ModCustomOreGenerationParams` | Type/root are inferred from the loader's `ReadXML` type argument; no shipped Ores example was found to verify the serialized root. |
| `Xml\<FileName>` from the base `RecipeSets.xml` | `OverrideCraftData[]` | `ArrayOfCraftData` / `CraftData` | Only recipe-set filenames already defined by the game are iterated. |
| `Xml\Handbook\Materials\*.xml` | `Handbook.MaterialEntry` | `MaterialEntry` | Separate `HandbookXML` loader scans mod material entries and resolves their keys against the loaded item/terrain catalogues. |
| `Xml\Handbook\{Survival,Creative,AvailableResearch,CompletedResearch}\*.xml` | `Handbook.Chapter` | `Chapter` | Separate `HandbookXML` loader scans these mod handbook chapter folders. |

Do not treat arbitrary XML files as supported mod inputs. The inspected
Phoenix 1.03c `ModManager` path loads mod `Items.xml`, but does not load mod
`Research.xml` or `RecipeSets.xml`; those remain base-data inputs. Recipes may
refer to existing research and scan names, but the inspected XML route does not
add research definitions. Handbook files are a separate, explicit path in
`HandbookXML`, not a general `ModManager` XML input. Handbook page paragraphs
contain literal text and structured links; the XML schema does not provide a
runtime calculation or placeholder language.

### `mod.config`

The root is `<ModConfiguration>`. The serialized type exposes these fields:

| Field | Type |
|---|---|
| `Id`, `Name`, `Description` | string |
| `Version` | integer |
| `IsLocalMod`, `IsServerOnlyMod`, `IsWorkshopMod` | boolean |
| `ChangeNode`, `Visability`, `Path`, `Tags` | string |
| `WorkshopModId` | Steam published-file ID |

`Visability` is the spelling in the assembly. The fields are observed on the
configuration type; the required fields and defaults for a hand-authored
manifest have not all been established.

### `Xml\TerrainData.xml`

The mod loader deserializes `OverrideTerrainDataEntry[]`, whose
`XmlType(TypeName = "TerrainDataEntry")` preserves the base file's root and
record names. `Values` uses the `ValueEntry` array item name. The minimal
shape is:

```xml
<ArrayOfTerrainDataEntry>
  <TerrainDataEntry>
    <Key>AuthorId.BlockName</Key>
    <Name>Example block</Name>
    <Values>
      <ValueEntry>
        <Key>AuthorId.ItemName</Key>
        <Name>Example item</Name>
      </ValueEntry>
    </Values>
    <tags>
      <tag>Voxel</tag>
    </tags>
  </TerrainDataEntry>
</ArrayOfTerrainDataEntry>
```

The mod wrapper's fields (optional value types are nullable, so omission can
be distinguished from `false` or zero) are:

| Group | Fields |
|---|---|
| Identity and display | `Key`, `CubeType`, `Name`, `IconName`, `ObjectName`, `Description` |
| Material and appearance | `ResearchValue`, `Hardness`, `MaxStack`, `DecomposeValue`, `Fuel`, `Values`, `DefaultValue`, `LayerType`, `TopTexture`, `SideTexture`, `BottomTexture`, `GUITexture`, `Stages`, `Hidden` |
| Behavior flags | `isSolid`, `isTransparent`, `isHollow`, `isGlass`, `isGarbage`, `isPassable`, `isColorised`, `isPaintable`, `isReinforced`, `hasObject`, `hasEntity`, `isMultiBlockMachine`, `isLegacyMod` |
| Drops and classification | `PickReplacement`, `TypeDroppedOnDig`, `ItemDroppedOnDig`, `QuantityDroppedOnDig`, `Category`, `OreType`, `AudioWalkType`, `AudioBuildType`, `AudioDestroyType` |
| Mod/custom data | `Custom`, `tags`, `removeTags`, `IsOverride` |

Nested records:

- Each `Values` item is a `ValueEntry`. Its fields are `IsOverride`, `Value`,
  `Key`, `Name`, `IconName`, `ObjectName`, `Description`, `ResearchValue`,
  `Hardness`, `TypeDroppedOnDig`, `ItemDroppedOnDig`, `QuantityDroppedOnDig`,
  and `Custom`.
- `Fuel` has `Energy`, `ParticleEffect`, `ParticleLifetime`, and
  `ParticleColor`.
- Each `Stages` item is a `Stage` with `Id`, `RangeMinimum`, `RangeMaximum`,
  `TopTexture`, `SideTexture`, `BottomTexture`, and `GUITexture`. Its override
  wrapper also has `Delete` and `IconName`.
- `Custom` contains a `Values` list of `CustomXmlValue` records with `Key` and
  `Value`. No stock terrain entry using this structure was found.

Terrain parser behavior observed in Phoenix:

- New cube and cube-value keys start with a unique author ID, then a period,
  then the rest of the key. Value keys must be globally unique.
- The game assigns cube and value IDs. Omit `CubeType` and `Value` for new
  entries rather than hardcoding numeric IDs.
- Set `IsOverride` when overriding an existing entry. An override for an
  absent key is ignored; a duplicate new key is ignored unless marked as an
  override. `removeTags` removes tags from an overridden entry.
- `ModEntityHandler` is runtime-only and marked `[XmlIgnore]`; it is not an XML
  class-name field. `ObjectName` is accepted by the wrapper. `IconName` names
  an icon key, not an image path. In the inspected Phoenix build,
  `ModManager.LoadBlockPreviewIconData` reads PNGs from each mod version's
  `BlockPreview` folder and uses each filename without extension as the key.
  `ResearchIconAtlas.Resolve` checks those custom textures before the built-in
  atlas. Set the terrain entry's `IconName` (and a value entry's `IconName`
  when it has its own icon) to the matching basename, such as
  `MaddoScientisto.IconSign` for `BlockPreview\MaddoScientisto.IconSign.png`.
  Use transparent 64x64 PNGs to match the game's icon cells. `GUITexture`
  remains a separate terrain-atlas index and does not select this UI icon.
  This loader path is static evidence from `ModManager` and
  `ResearchIconAtlas` in the current assembly (REA
  `ev_526a8abd03a2263c568bf9af932ef394c8596fe7f5cd4d73087d5b2673a5f2c4`);
  verify the resulting icon in-game.

### Recipe XML

`CraftData.LoadEntries` reads the game's `Default\Data\RecipeSets.xml`, then
checks each listed `FileName` under each mod's `Xml` directory. A mod cannot
add a recipe set by supplying its own `RecipeSets.xml`. The inspected base
file defines:

| Set ID | File |
|---|---|
| `Manufacturer` | `ManufacturerRecipes.xml` |
| `BasicMissileAssembler` | `BasicMissileAssemblerRecipes.xml` |
| `Coiler` | `CoilerRecipes.xml` |
| `Extruder` | `ExtruderRecipes.xml` |
| `PCBAssembler` | `PCBAssemblerRecipes.xml` |
| `PipeExtruder` | `PipeExtruderRecipes.xml` |
| `Refinery` | `RefineryRecipes.xml` |
| `ResearchAssembler` | `ResearchAssemblerRecipes.xml` |
| `Smelter` | `SmelterRecipes.xml` |
| `Stamper` | `StamperRecipes.xml` |
| `BlastFurnace` | `BlastFurnaceRecipes.xml` |

Each recipe file uses `ArrayOfCraftData` with `CraftData` records. The mod
loader reads them through `OverrideCraftData[]`, which maps to the same
element name. The wrapper fields are `Key`, `Delete`, `IsOverride`,
`Category`, `Tier`, `CraftedKey`, `CraftedName`, `CraftedAmount`,
`RecommendedBatches`, `CraftTime`, `Costs`, `ResearchRequirements`,
`RemoveResearchRequirements`, `ScanRequirements`, `RemoveScanRequirements`,
`ResearchCost`, `RequiredModule`, `Description`, `Hint`, `CanCraftAnywhere`,
`CanBeAutomated`, `MasterRecipe`, and `Custom`. The selected filename
determines the recipe set; the wrapper has no `RecipeSet` field.

Nested recipe elements use the names shown in the shipped data:

```xml
<ArrayOfCraftData>
  <CraftData>
    <Key>AuthorId.RecipeName</Key>
    <Category>example</Category>
    <Tier>0</Tier>
    <CraftedKey>ExistingItemKey</CraftedKey>
    <CraftedAmount>1</CraftedAmount>
    <Costs>
      <CraftCost>
        <Key>ExistingCostKey</Key>
        <Amount>2</Amount>
      </CraftCost>
    </Costs>
    <ResearchRequirements>
      <Research>ExistingResearchName</Research>
    </ResearchRequirements>
    <ScanRequirements>
      <Scan>ExistingScanName</Scan>
    </ScanRequirements>
  </CraftData>
</ArrayOfCraftData>
```

The mod cost wrapper accepts `Key`, `Name`, `Delete`, and nullable `Amount`.
The base `CraftCost` runtime type also has `ItemType`, `CubeType`, and
`CubeValue`; these are not fields on the mod override wrapper. Use a unique
author-prefixed recipe key and references that resolve to game item/value
keys. The `IsOverride` and `Delete` controls are present in the wrapper; exact
conflict precedence has not been independently characterized.

### `Xml\Ores.xml`

`ModManager.LoadModXmlOres` checks this exact mod-relative path, calls
`XMLParser.ReadXML`, then passes ore records to `BiomeLayer.AddNewOre`. The
record type is `ModCustomOreGenerationParams`; its fields are:
`MinDepth`, `MaxDepth`, `CubeNum`, `CubeKey`, `Zoom`, `ZoomH`, `Seed`,
`IsStretched`, `CanSpawnInAir`, `IsExposed`, `OreRange`, `OreDensity`,
`PlentifulDensity`, `RapidDensity`, `ProbabilityScalar`, and `OreMin`.

The loader's validation strings require `CubeKey` or `CubeNum`, `MinDepth`,
`MaxDepth`, and `Zoom`; `ZoomH` is additionally required when `IsStretched`
is true. The array root shown in the loader table is inferred from its type
argument and the default `XmlSerializer` array naming convention, not
validated against a shipped mod example. Units, numeric bounds, and defaults
for optional ore fields remain unverified.

### Evidence and limits

These formats were recovered by static inspection of an earlier Phoenix
`Assembly-CSharp.dll` snapshot (SHA-256
`d88e33bc388ee6cf9a7731e5773e6cadee6f74c7a390f8073c7bdc6c956bafd9`; MVID
`4ba6f739-0e36-4aa2-b3a7-76dd1a351d9b`) and comparison with
`Default\Data\TerrainData.xml`, `RecipeSets.xml`, and the shipped recipe XML.
Relevant code includes `XMLParser.ReadXML`, `ModManager.LoadModXmlOres`,
`TerrainData.LoadEntries`, and `CraftData.LoadEntries`. Static type metadata
proves accepted field names and loader paths, not that every entry or
optional field works at runtime. The parser contract was not revalidated
against the current assembly recorded above. The user has manually confirmed
that one local mod's terrain and recipe XML load, craft, and place a block; that
does not validate every field or optional parser path. See the
[Storage Crates analysis](./storage_crates.md) for the tested example.

## Textures

The mod texture loader references a `Textures` folder with
`terrain-diffuse.png` and `terrain-normal.png`, and logs that it assigns diffuse
and normal maps to terrain. This is not evidence that mods can add arbitrary
UI icons; the supported UI-icon route uses the separate `BlockPreview` folder
described above. Terrain texture indices and atlas layout are Phoenix-specific;
do not copy Evolved indices.

## Verification and limits

These findings combine static inspection of installed assemblies/data with a
limited user-run test of one local mod. The assistant did not launch or control
the game. Static presence of a loader or registration method does not prove
that every package, plugin, UI path, or data entry works at runtime. Test
changes in a disposable single-player world, check the game's log on failure,
and verify multiplayer requirements before sharing a mod.

Public references:

- [FortressCraft: Phoenix on Steam](https://store.steampowered.com/app/1038080/FortressCraft_Phoenix/)
- [Developer discussion: Phoenix and Evolved](https://steamcommunity.com/app/1038080/discussions/0/604152368068619836/)
- [Developer discussion: Phoenix modding plans](https://steamcommunity.com/app/1038080/discussions/0/604152368068619858/)

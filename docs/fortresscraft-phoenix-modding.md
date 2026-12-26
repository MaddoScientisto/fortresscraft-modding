# FortressCraft: Phoenix modding

## Start here

First check the installed Phoenix version and its managed assemblies. Use the
XML sections for items, terrain, and recipes. Use a plugin only when the
native data formats cannot provide the behavior you need. Before sharing a
mod, follow the package and verification guidance below.

## Scope and compatibility

FortressCraft: Phoenix is Steam AppID `1038080` and runs on Unity Mono. The
installed `PhoenixGameVersion.txt` reports `1.03c - Scrumping for cars`.
The newest available `Player.log` is from an older `1.02b` session on Unity
`6000.2.7f2`. It does not confirm runtime behavior on `1.03c`.

The installed managed assembly is
`SteamLibrary\steamapps\common\FortressCraft  Phoenix\FortressCraftPhoenix_Data\Managed\Assembly-CSharp.dll`.
Its SHA-256 is
`b3eff0cff3e6132d3af68f25abab2636daea265e7150fc1db5bf1a2f49f04463`, and its
MVID is `1f50d8de-a9f8-43bd-a3ff-2644082f0576`. REA recorded it as evidence
`ev_59cc0d41a2f3b2fe0422c12b9c60c6012c013ceafce870d143a3dfd103a9f850`.

FortressCraft Evolved is a different game. Its Steam AppID is `254200`.
Phoenix includes an Evolved Patch 23 modding API PDF, but that document is
historical context, not a Phoenix API contract. Do not copy Evolved IDs,
assets, framework targets, or XML assumptions into Phoenix.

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

To install a workspace mod locally, create a directory symbolic link in the
native Mods root. Name it exactly as the `Id` in `mod.config`. Point it to the
outer package directory, which contains the version directory. Do not point it
at the version directory or the plugin source project. This keeps source and
build output in the workspace.

Check `<ModsRoot>\<ModId>` before creating a link. If it already points to the
intended workspace package, verify its version files and leave it unchanged.
If another file, directory, or link exists there, stop. Do not overwrite,
remove, or repoint it. Create a link only when the path is absent and local
deployment was requested:

```powershell
$modsRoot = Join-Path $env:LOCALAPPDATA 'ProjectorGames\FortressCraftPhoenix\Mods'
$packageRoot = '<absolute workspace package root>'
$modId = '<exact Id from mod.config>'
$linkPath = Join-Path $modsRoot $modId
New-Item -ItemType SymbolicLink -Path $linkPath -Target $packageRoot
```

Verify the resulting `LinkType` and `Target`. Check that the version's
`mod.config` and any required `plugin_*.dll` resolve through the link.
Workshop content uses a separate path. Restart Phoenix and test local mods
manually. Do not launch the game as part of deployment.

An Evolved guide describes packages with `mod.config` at
`<ModsRoot>\<ModId>\<Version>\`, XML under `Xml\`, and an optional plugin DLL
beside the manifest. Phoenix has a native Mods root and XML loaders. A local
version-folder package loaded successfully in the inspected installation.
That confirms the layout for this setup, not every discovery or override
rule. Workshop content uses a separate location. One inspected Workshop item
had `mod.config` at its root. Treat that as an observed Workshop layout, not a
reason to flatten local packages.

## Native mod API

Phoenix's managed assembly defines `ModManager`, `ModConfiguration`,
`ModConfigurations`, `ModMappings`, `FortressCraftMod`, `ServerMod`, and
`ModRegistrationData`. `ModManager` loads configuration and client mods,
registers handlers and plugins, and manages Workshop operations. The game
reads `mod.config` as a `ModConfiguration`. Observed fields include the mod
ID, name, version, local and server-only flags, and Workshop metadata.

For code extensions, `LoadPlugins` searches for `plugin_*.dll`. Phoenix shows
its plugin security confirmation, loads the assemblies, and attaches classes
derived from `FortressCraftMod` to a game object. `FortressCraftMod` and
`ModRegistrationData` register entity handlers and entity UIs. Prefer XML
when it can use existing game behavior. Add a plugin only when the mod needs
code.

Phoenix does not document its officially supported .NET target. A plugin in
this workspace targets .NET Standard 2.1 and builds against the installed
managed assemblies. It also loaded in a user test. That makes it a tested
combination for this build, not a guarantee for every Phoenix version. The
inspected game folder had no BepInEx or MelonLoader installation. Phoenix's
native plugin mechanism does not require either loader.

### Supporting multiple game versions in code plugins

If a plugin must patch internal game methods across Phoenix releases, keep a
read-only, version-labeled copy of each supported build's
`FortressCraftPhoenix_Data\Managed` folder outside the deployed package. When
the game updates, compare the old and new `Assembly-CSharp.dll`. Focus on the
signatures and behavior of methods the plugin patches.

At runtime, reflection can identify the available method signature and select
the matching patch. One DLL can support multiple method shapes without
assuming every build has the same API. For Harmony transpilers, match
meaningful instruction patterns instead of fixed IL positions. Report when a
pattern is missing or ambiguous.

Compile against the oldest supported assembly set first. Then compile against
each newer set to check for API changes. Compilation and assembly comparison
are static checks. They do not prove a patch works in-game, so test every
supported version manually. This strategy is not a Phoenix-supported patching
contract. Confirm that each target build's native plugin loader can resolve
and use Harmony. See the [Harmony project](https://github.com/pardeike/Harmony).

### Steam Workshop submission

The inspected Phoenix assembly contains native Workshop submission and update
methods in `ModManager`: `ShowWorkshopSubmitDialog`, `BeginSubmission`, and
`UploadMod`. Static inspection found Steam UGC calls that create or update an
item, set its title, description, visibility, tags, and content folder, then
submit the change. The uploader looks for `SteamPreview.png`. The assembly
also checks author IDs and code-of-conduct acceptance. This confirms that the
publisher exists in this build. No successful submission was tested.

Static inspection of the installed assembly found `SteamUGC.CreateItem` in
`ModManager.BeginSubmission` and `SteamUGC.StartItemUpdate` in
`ModManager.UploadMod`. If an existing item is meant to be updated but Phoenix
reports that it could not create an item with
`k_EResultLimitExceeded`, first confirm that the loaded `mod.config` contains
the existing `WorkshopModId` and that the update path is being used. Steam's
result does not identify the specific limit, and this static evidence does not
prove that a particular Phoenix upload succeeds. See Steam's
[EResult reference](https://partner.steamgames.com/doc/api/steam_api#EResult).

The Workshop loader reports an error if the item root has no `mod.config`.
The inspected Workshop example is flat at that root, while local mods use a
version subfolder. For a versioned local mod, submit the version folder's
contents so the Workshop item root contains `mod.config`, `Xml\`, `README.md`,
and any `plugin_*.dll`. Check the resulting item before making it public.

Phoenix uploads the Steam preview separately from the version content.
`ModManager.UploadMod` looks for a file named `SteamPreview.png` in the mod
root, beside the version folder. For a versioned local mod, use this layout:

```text
Mods\<ModId>\
  SteamPreview.png
  1\
    mod.config
    README.md
    plugin_<ModId>.dll
```

The Steamworks primary-preview call accepts PNG. The inspected API
documentation does not specify fixed dimensions. Use Phoenix's native
uploader, keep the Workshop ID for future updates, and confirm the item's
visibility on Steam. The exact menu labels and a successful end-to-end upload
have not been verified.

The localized `Workshop_Not_A_Workshop_Mod` message says to start submission
from the world-select screen. The `Workshop_Author_Instructions` message
comes from a local author allowlist. `ModManager.PerformDefaultWorkshopAction`
takes the part of the mod ID before the first period, reads
`MyAuthorIds.txt` under the local Mods root, and checks for that prefix. This
is not the numeric Steam ID and is not part of the Workshop upload. For
example, `AuthorName.ModName` requires `AuthorName` in that file. Static
inspection confirms these checks, but no end-to-end upload was tested.

## Unity AssetBundles and rendering

Phoenix's native loader finds `plugin_*.dll`, but it does not automatically
load arbitrary AssetBundles in a mod package. For a plugin that uses a bundle,
keep it in the versioned package. Have the plugin locate it relative to its
own assembly, then call `AssetBundle.LoadFromFile` and `LoadAsset<T>`. Check
both results and report failures. Bundle folders and asset names belong to
the plugin's package contract, not Phoenix's loader rules.

Build the bundle for the target platform with the Unity Editor version used
by the game. Match the game's active render pipeline. Installing HDRP in the
build project is not enough; `GraphicsSettings` must also select an
`HDRenderPipelineAsset`. Otherwise, HDRP materials may load as magenta even
when their meshes load. For HDRP/Lit materials, assign color textures to the
expected property, such as `_BaseColorMap`, and check the prefab's shader and
texture references.

Use the runtime log to identify the active graphics API. Do not assume the
Windows default. Phoenix was observed forcing Vulkan, so the tested Windows
bundle build included Vulkan in `PlayerSettings`. If the compiler reports a
platform number, check it against the Unity Editor enum for that version. In
the tested version, platform `18` means Vulkan. Restore the project's previous
graphics API setting after building the bundle.

A `-nographics` AssetBundle build checks serialization and asset references.
It cannot prove that a shader renders in Phoenix. A visible mesh with a
magenta surface has not passed material validation. Restart the game to load
the bundle, check the new `Player.log` for shader errors, and inspect the
result in-game. The [asset-mod README](../mods/madoka-player-model/README.md)
and [MODLOG](../mods/madoka-player-model/MODLOG.md) document one test. Its
package paths and shader settings are not universal loader rules.

## Machine windows and the modern Toolkit UI

The current build has two machine-window systems: the older NGUI system and a
Unity UI Toolkit overlay called the Machine Toolkit.
`MachineToolkitSurface` creates a `UIDocument` from the game's
`MachineRuntime` visual tree, `ResearchIconAtlas`, and
`MainMenuInformationTheme`. Its panel settings copy
`InventoryPanelSettings` and use `ScaleWithScreenSize` with a 1920 by 1080
reference resolution. When the Toolkit is active, `GenericMachinePanelScript`
hides the NGUI panel. The blue background is user-observed; the theme assets
were not extracted.

`MachineReadoutSource.Supports` checks the window's exact runtime type against
a built-in allowlist. The current list includes `StorageHopperWindowNew` and
`StorageCrateWindow`, but not arbitrary mod windows or subclasses. Check the
allowlist in the installed assembly when supporting another game version.
In this build, inheriting from an allowed class is not enough.

`MachineReadoutSource` builds controls from
`GenericMachineManager.mWindowContents`. `MachineToolkitView` displays them
and sends button IDs to the bound `BaseMachineWindow` callbacks. The native
`RegisterEntityUI(string, BaseMachineWindow)` method registers a window
instance. It does not register custom Toolkit controls or actions.
`GenericMachineManager.AddButton` can add a legacy control, but it does not
provide a new action handler. The Toolkit still calls the window's button
callback.

The native registration API therefore does not provide a supported way to add
custom Toolkit controls. A plugin would need to inject UI or patch the runtime.
Both approaches depend on Phoenix internals and need manual testing.

If a mod can reuse an eligible built-in window, registering that exact type
keeps the built-in Toolkit path. Do so only when its entity and data behavior
fit the mod. Otherwise, treat custom UI injection as an unsupported workaround
and test it manually. See [Storage Crates analysis](./storage_crates.md) for
one current-build example.

## Entity handlers and update scheduling

For code-backed entities, `hasEntity` and `ObjectName` in terrain XML do not
bind a mod key to a game entity class. `ModManager.AddNewCubeType` records
the mod cube key and its entity flag.
`ModManager.HandleEntityRegistrations` applies plugin handlers to runtime
terrain and value fields. `ModManager.CreateSegmentEntity` then calls the
registered `FortressCraftMod.CreateSegmentEntity` callback. Phoenix assigns
mod terrain the generic `Mod` entity type and allocates numeric IDs at
runtime. Check built-in entity code before reusing it. Hard-coded entity types
or cube IDs may not recognize mod-assigned IDs.

The current build calls `Segment.UnityUpdate` only when the entity's
`mbNeedsUnityUpdate` flag is set. `mbNeedsLowFrequencyUpdate` schedules
different work and does not request `UnityUpdate`. Set the first flag while
main-thread work is pending, then clear it after that work completes. Retry
unresolved world or entity lookups instead of marking incomplete work as done.
REA confirmed this behavior in the current assembly:
`ev_4e5856899cb77ba1b1a0cf43b23a62f3ac5cd606f1feb6b2162136f392d38d8c`.
Static evidence does not prove a particular mod works at runtime.

`CubeHelper.IsCubeSelectable` accepts object-backed terrain with `hasObject`
even when it is non-solid. `PlayerBlockPicker.PickBlock` then resolves the
entity at the selected voxel. This allows an object to be selectable and
passable without setting `isSolid=true`. However,
`SegmentMeshRenderer.RenderSegment` can request `SpawnGameObject` through
`SegmentEntity.RequestGameObject` on a render worker. Custom entities must
defer Unity object creation to the main-thread `UnityUpdate` path.

In this build, `EntityManager.DeleteEntity` calls `CleanUp` and `OnDelete`,
clears `mWrapper` when present, and removes the entity. It does not call
`DropGameObject`. Custom Unity visuals outside `mWrapper` therefore need
explicit cleanup in `OnDelete`. If deletion can happen off the Unity main
thread, queue cleanup for a main-thread callback instead of destroying Unity
objects in `OnDelete`.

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

Only use the XML paths listed above. In Phoenix 1.03c,
`ModManager` loads mod `Items.xml`, but it does not load mod `Research.xml` or
`RecipeSets.xml`. Those files remain part of the game's base data. Recipes can
refer to existing research and scan names, but this XML route cannot add
research definitions.

`HandbookXML` loads handbook files through a separate path. Handbook
paragraphs contain literal text and structured links. The XML schema has no
runtime calculations or placeholders.

### `mod.config`

The root is `<ModConfiguration>`. The serialized type exposes these fields:

| Field | Type |
|---|---|
| `Id`, `Name`, `Description` | string |
| `Version` | integer |
| `IsLocalMod`, `IsServerOnlyMod`, `IsWorkshopMod` | boolean |
| `ChangeNode`, `Visability`, `Path`, `Tags` | string |
| `WorkshopModId` | Steam published-file ID |

The assembly spells the field `Visability`. These fields are present on the
configuration type, but the required fields and defaults for a hand-written
manifest have not all been established.

`WorkshopModId` is the Steam PublishedFile ID shown in a Workshop URL's `id`
query parameter. It is distinct from the author-prefixed mod `Id` and from the
author prefix in `MyAuthorIds.txt`. For updates to an existing item, keep the
published-file ID in the local mod's `mod.config` and preserve it in the
uploaded package; do not create a replacement item just to publish new files.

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
- `ModEntityHandler` is runtime-only and marked `[XmlIgnore]`. It is not an
  XML class-name field. `ObjectName` is accepted by the wrapper.
- `IconName` names an icon key, not an image path. In the inspected build,
  `ModManager.LoadBlockPreviewIconData` reads PNG files from each version's
  `BlockPreview` folder. The filename without its extension is the key.
  `ResearchIconAtlas.Resolve` checks those custom textures before the built-in
  atlas. Set the terrain entry's `IconName` to the matching filename. Set a
  value entry's `IconName` too if that value has its own icon. For example,
  `MaddoScientisto.IconSign` refers to
  `BlockPreview\MaddoScientisto.IconSign.png`.
- Use transparent 64 by 64 PNGs to match the game's icon cells. `GUITexture`
  is a separate terrain-atlas index and does not select the UI icon.

REA confirmed this loader path in the current `ModManager` and
`ResearchIconAtlas` assembly:
`ev_526a8abd03a2263c568bf9af932ef394c8596fe7f5cd4d73087d5b2673a5f2c4`.
This is static evidence. Check the icon in-game.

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

Each recipe file uses an `ArrayOfCraftData` root with `CraftData` records. The
mod loader reads them as `OverrideCraftData[]`, which uses the same record
name. The wrapper fields are `Key`, `Delete`, `IsOverride`,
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
The base `CraftCost` type also has `ItemType`, `CubeType`, and `CubeValue`, but
the mod override wrapper does not. Give each recipe a unique author-prefixed
key and refer to item or value keys that exist in the game. The wrapper has
`IsOverride` and `Delete` controls, but their conflict precedence has not been
characterized.

### `Xml\Ores.xml`

`ModManager.LoadModXmlOres` checks this exact mod-relative path, calls
`XMLParser.ReadXML`, then passes ore records to `BiomeLayer.AddNewOre`. The
record type is `ModCustomOreGenerationParams`; its fields are:
`MinDepth`, `MaxDepth`, `CubeNum`, `CubeKey`, `Zoom`, `ZoomH`, `Seed`,
`IsStretched`, `CanSpawnInAir`, `IsExposed`, `OreRange`, `OreDensity`,
`PlentifulDensity`, `RapidDensity`, `ProbabilityScalar`, and `OreMin`.

The loader's validation strings require `CubeKey` or `CubeNum`, `MinDepth`,
`MaxDepth`, and `Zoom`. It also requires `ZoomH` when `IsStretched` is true.
The array root in the loader table is inferred from the type argument and
`XmlSerializer` naming rules. No shipped mod example confirms it. Units,
numeric bounds, and defaults for optional ore fields remain unverified.

### Evidence and limits

Static inspection of an earlier Phoenix `Assembly-CSharp.dll` established
these formats. The snapshot's SHA-256 is
`d88e33bc388ee6cf9a7731e5773e6cadee6f74c7a390f8073c7bdc6c956bafd9`, and its
MVID is `4ba6f739-0e36-4aa2-b3a7-76dd1a351d9b`. The inspection compared it
with `Default\Data\TerrainData.xml`, `RecipeSets.xml`, and the shipped recipe
files. Relevant code includes `XMLParser.ReadXML`,
`ModManager.LoadModXmlOres`, `TerrainData.LoadEntries`, and
`CraftData.LoadEntries`.

Static type data confirms accepted field names and loader paths. It does not
prove every entry or optional field works at runtime. The parser contract has
not been rechecked against the current assembly described above. One user test
confirmed that a local mod's terrain and recipe XML loaded and allowed a block
to be crafted and placed. That test does not cover every field or parser path.
See [Storage Crates analysis](./storage_crates.md) for its scope.

## Textures

The mod texture loader looks for `Textures\terrain-diffuse.png` and
`Textures\terrain-normal.png`, then assigns them as terrain maps. This does
not mean mods can add UI icons through that folder. Use `BlockPreview` for
custom UI icons. The installed `TerrainUV` maps terrain indices across 14
columns and 28 rows, using a 146-pixel pitch for 128-pixel tiles with gutters:
`column = index % 14`, `row = index / 14`. A 16-by-32 contact sheet of
128-pixel crops does not label Phoenix terrain indices correctly. Terrain
texture indices and atlas layout are Phoenix-specific; do not copy Evolved
indices.

## Verification and limits

These findings come from static inspection of installed assemblies and data,
plus a limited user-run test of one local mod. No game was launched as part of
this research. Finding a loader or registration method does not prove that
every package, plugin, UI path, or data entry works. Test changes in a
disposable single-player world. If something fails, check the game log.
Verify multiplayer behavior before sharing a mod.

Public references:

- [FortressCraft: Phoenix on Steam](https://store.steampowered.com/app/1038080/FortressCraft_Phoenix/)
- [Developer discussion: Phoenix and Evolved](https://steamcommunity.com/app/1038080/discussions/0/604152368068619836/)
- [Developer discussion: Phoenix modding plans](https://steamcommunity.com/app/1038080/discussions/0/604152368068619858/)

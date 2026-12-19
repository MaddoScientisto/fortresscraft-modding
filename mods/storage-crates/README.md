# Storage Crates

A native mod that restores FortressCraft: Phoenix's retained simple
storage-crate entity and its recipe. It includes a small adapter plugin; no game
assemblies, extracted assets, or external loader are included.

## Status

The data-only prototype loaded, crafted, and placed a crate, but the placed
block was not interactable. Phoenix still contains the original `StorageCrate`
and `StorageCrateWindow` classes. The adapter checks that the terrain key
exists, creates a `ModStorageCrate` with Phoenix's generic `Mod` type, and
replaces the built-in crate's hard-coded cube-526 neighbor lookup with grouping
by the dynamic mod cube ID. Its mod-aware scan rebuilds connected groups and
retries when neighbor segments or entities are unresolved. The latest version
enables Phoenix's `mbNeedsUnityUpdate` gate while a group needs rebuilding,
runs the throttled scan directly from the entity's `UnityUpdate`, and flags
changed crates so the built-in window refreshes.

The plugin registers the game's built-in `StorageCrateWindow` for the mod key.
Because `ModStorageCrate` derives from `StorageCrate` and populates the inherited
connected-crate list, the exact built-in window passes Phoenix's Machine Toolkit
type check while retaining its manual drag/drop and network handlers. A
provisional single-crate center lets the window draw before the full group
resolves. The latest manual test confirmed both the modern Toolkit UI and
adjacent-crate inventory interconnection. Earlier logs and failures predate the
final group-scan fix; the latest confirmation is user-reported and has no
matching fresh log trace. Hopper click-to-take, permissions, vacuuming, and
automation are not added.

Sorting is not implemented. The native UI registration does not expose a
crate-specific Toolkit button/action; see
[`../../docs/storage_crates.md`](../../docs/storage_crates.md) for the
feasibility analysis and proposed constraints. Automation isolation and
save/reload behavior have not been independently confirmed.

The recipe sets `CraftTime` to 2 seconds at the normal craft-work rate. Phoenix
scales effective time by the selected plant's `CraftWorkRate`.

REA inspection confirms the mod loader reads terrain records as
`OverrideTerrainDataEntry[]`. Phoenix's XML annotations intentionally retain
the `ArrayOfTerrainDataEntry` / `TerrainDataEntry` / `ValueEntry` element names
used by this file. It also shows that `hasEntity=true` and
`ObjectName=StorageCrate` do not bind a new namespaced key to a built-in
entity. The plugin API provides entity-handler and UI-registration callbacks;
the adapter in the sibling workspace directory
`../storage-crates-plugin/StorageCratesPlugin.cs` uses them to instantiate the
`ModStorageCrate` subclass and register Phoenix's built-in
`StorageCrateWindow`. The entity subclass reuses Phoenix's inventory and
persistence behavior while adapting entity typing and adjacent-crate grouping
for mod-assigned cube IDs. The built-in window reads that group and handles
crate transfers. Keeping plugin source outside this deployed mod directory
avoids Phoenix scanning it as another mod version.

The adapter targets .NET Standard 2.1. Build
`../storage-crates-plugin/StorageCrates.Plugin.csproj` by passing the Phoenix
`FortressCraftPhoenix_Data\Managed` directory as the
`FortressCraftPhoenixManagedDir` MSBuild property. The output is written beside
`mod.config` as `plugin_MaddoScientisto.StorageCrates.dll`, where the native
mod loader looks for plugins.

The terrain entry references the `StorageCrate` icon name used by the original
crate data. This is only a key reference; it does not bundle the original
artwork, and Phoenix may not have an icon registered under that name. The crate
uses Phoenix's `WoodenPlanks` texture index (`4`) as a safe visual placeholder.
No Evolved texture, cube, or value IDs are reused.

## Install

The workspace project is laid out as a native mod version folder. The canonical
Mods folder should contain a symbolic link named
`MaddoScientisto.StorageCrates` pointing to this project's directory.

The game must be restarted after changing the mod files. In the mod selection
screen, enable **Storage Crates** for a disposable single-player world. Do not
test first in a world whose contents matter.

## Manual checks

1. Confirm the mod appears in Phoenix's mod selection screen and can be enabled.
2. In a disposable world, check whether the **Wooden Storage Crate** recipe
   appears in the Manufacturer/Manufacturing Plant's storage list after
   **Base Building** is available, and confirm the recipe time is 2 seconds
   at normal craft-work rate.
3. Craft one from five Wooden Planks and place it.
4. Confirm the crate opens without the generic-machine fallback and shows the
   modern Machine Toolkit panel (the crisp, blue presentation seen on
   Logistics Hoppers). Confirm adjacent crates appear in the same inventory
   and manual transfers still work. Check whether an already-open window
   updates after the group scan completes.
5. Place adjacent crates within one segment and across a 16-cube segment
   boundary; confirm that all slots and item counts are shared.
6. Try nearby belts/hoppers or other automation endpoints and confirm they
   cannot insert or extract items.
7. Save, leave the world, reload it, and verify the crate and its contents.

The earlier `Player-prev.log` reported that Phoenix could not create a `Mod`
entity while loading a saved segment, but did not show a plugin-load exception
or missed security confirmation. The pre-fix `Player.log` also reported the
stray `plugin` source folder as missing a mod configuration file; the source
has since been moved outside the deployed mod. The latest manual test confirms
that adjacent inventory works with the modern UI. Logs from the earlier
interconnection failure predate the final scan and window-refresh fix, so they
do not establish the current runtime state. The remaining verification items
are automation isolation and save/reload; the sorting analysis is in
[`../../docs/storage_crates.md`](../../docs/storage_crates.md).
The 2-second craft duration has not been independently measured. Do not install
another loader as a workaround.

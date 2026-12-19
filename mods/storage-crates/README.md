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
by the dynamic mod cube ID. Its `ModStorageCrateWindow` wrapper rebuilds the
mod-aware group before opening the retained inventory UI. It no longer creates
a singleton center when the scan is unresolved; it defers opening and logs the
missing segment or entity. Network updates preserve the existing group while
the mod-aware scan is queued. The user confirmed that the crate opens instead
of showing the blank generic-machine panel and that adjacent crates now show
their shared inventory. The current UI is still Phoenix's retained crate
window; the hopper-style redesign is documented in
[`../../docs/storage_crates.md`](../../docs/storage_crates.md) and has not been
implemented. Automation isolation and save/reload behavior have not been
independently confirmed.

REA inspection confirms the mod loader reads terrain records as
`OverrideTerrainDataEntry[]`. Phoenix's XML annotations intentionally retain
the `ArrayOfTerrainDataEntry` / `TerrainDataEntry` / `ValueEntry` element names
used by this file. It also shows that `hasEntity=true` and
`ObjectName=StorageCrate` do not bind a new namespaced key to a built-in
entity. The plugin API provides entity-handler and UI-registration callbacks;
the adapter in the sibling workspace directory
`../storage-crates-plugin/StorageCratesPlugin.cs` uses them to instantiate the
`ModStorageCrate` subclass and register its mod-aware window wrapper. The subclass
reuses the built-in inventory, persistence, and UI code while adapting entity
typing and adjacent-crate grouping for mod-assigned cube IDs. Keeping source
outside this deployed mod directory avoids Phoenix scanning it as another
mod version.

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
   **Base Building** is available.
3. Craft one from five Wooden Planks and place it.
4. Verify that the crate opens and move items into and out by hand.
5. Place adjacent crates within one segment and across a 16-cube segment
   boundary; confirm that both show the same shared inventory.
6. Try nearby belts/hoppers or other automation endpoints and confirm they
   cannot insert or extract items.
7. Save, leave the world, reload it, and verify the crate and its contents.

The earlier `Player-prev.log` reported that Phoenix could not create a `Mod`
entity while loading a saved segment, but did not show a plugin-load exception
or missed security confirmation. The pre-fix `Player.log` also reported the
stray `plugin` source folder as missing a mod configuration file; the source
has since been moved outside the deployed mod. The user confirmed that adjacent
inventory now works after the group-state/UI synchronization fix. The earlier
`Player-prev.log` predates that fix, and no fresh log was supplied to correlate
the successful test with `[Storage Crates] Group resolved` or pending-scan
diagnostics. Do not install another loader as a workaround.

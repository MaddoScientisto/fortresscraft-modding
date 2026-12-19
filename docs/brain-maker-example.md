# Brain Maker Workshop Example

This note records observations specific to the official FortressCraft: Phoenix
Brain Maker Workshop item. It is a case study, not a general package contract.

## Artifact

- Game: FortressCraft: Phoenix, Steam AppID `1038080`.
- Workshop item: `3853119022`.
- Installed path: `SteamLibrary\steamapps\workshop\content\1038080\3853119022`.
- Inspected read-only; no game or mod files were changed.

## Observed package and manifest

The item contains `mod.config`, `README.txt`, and
`Xml\ManufacturerRecipes.xml`; it has no `TerrainData.xml`. The Workshop item
is laid out at its item root. This does not establish the local Mods folder's
versioned directory layout.

The manifest root is `ModConfiguration`. Observed fields include the mod ID
`DjArcas.BrainMaker`, name, description, version, local/server-only flags,
`ChangeNode`, and the Workshop visibility field spelled `Visability`.

## Recipe

`ManufacturerRecipes.xml` uses root `ArrayOfCraftData` and `CraftData` records.
The example includes recipe key, category, tier, crafted key and amount, costs,
craft time, research requirements, description, hint, and
`CanCraftAnywhere`. Its README describes the recipe as appearing in an existing
Manufacturing Plant under its category and instructs users to enable the mod
for the world (and on the host for multiplayer).

## What this example establishes

It is a useful Phoenix Workshop example for the manifest and additive
manufacturer-recipe shape. It does not establish the local package layout,
terrain schema, plugin API, entity binding, or runtime behavior of other mods.

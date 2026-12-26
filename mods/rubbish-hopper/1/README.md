# Rubbish Hopper - Version 1

Adds a brown-recolored Logistics Hopper with capacity for 1,000 items total.
It keeps the stock Logistics Hopper transfer behavior and accepts only
`ItemCubeStack` cube items classified as rubbish by Phoenix, plus the two
special cases RACCOONS accepts: Hardened Resin and Scorched Earth.

The recipe is Manufacturer tier 1, requires Base Building, and costs two
Copper Bars and two Tin Bars. Phoenix assigns the mod's terrain and value IDs.

## Integration and limits

- RACCOONS recognizes the new entity as a `StorageHopper` subclass and its
  existing rubbish filter already applies to items it transfers.
- Player drag-in and Phoenix storage-interface insertions apply the same
  filter. Extraction remains available through the hopper window.
- The brown tint uses a per-renderer material property block on Phoenix's
  Logistics Hopper model. No game model or texture is copied into the package.
- The optional Icon Signs mod recognizes this hopper by its terrain key and
  reads its public `maItemInventory` array. The hopper has no dependency on
  Icon Signs; without it, the hopper still works normally.
- The filtered window derives from `StorageHopperWindowNew`, so Phoenix's
  exact-type Machine Toolkit allowlist does not select its modern overlay.
  The legacy machine window is retained. This is separate from the optional
  Icon Signs hologram projector.
- Phoenix's direct, non-virtual `StorageHopper.AddItem` and `StoreItem`
  methods cannot be intercepted for arbitrary third-party callers. RACCOONS
  applies the same rubbish predicate before its direct `AddItem` call.

Built against the installed FortressCraft: Phoenix 1.03c managed assembly.
This is a static/build-verified first version; the user must manually test it
in a disposable world before runtime behavior can be confirmed.

The Steam preview is AI-generated illustrative artwork made with the
image-generation tool available in Copilot. The tool did not expose the model
name. It is not a gameplay screenshot.

## Build

From the workspace root, build
`mods/rubbish-hopper-plugin/RubbishHopper.Plugin.csproj` with
`FortressCraftPhoenixManagedDir` set to Phoenix's
`FortressCraftPhoenix_Data\Managed` directory. The plugin DLL is written beside
`mod.config` in this version folder.

## Manual test

In a disposable single-player world, enable the mod and craft the recipe.
Confirm the model is brown and still moves items at Logistics Hopper speed.
Try dragging rubbish and non-rubbish cube stacks into it; only the RACCOONS
filter's accepted items should be stored. Place RACCOONS beside it and verify
garbage items, Hardened Resin, and Scorched Earth transfer into the hopper.
Fill it to 1,000 items, verify no more are accepted, remove items, then save
and reload to check that its contents persist.

With Icon Signs installed, place a Hopper Holographic Projector next to the
Rubbish Hopper and confirm it displays the first stored item's icon and count.
Disable Icon Signs and confirm that the Rubbish Hopper still works. Check the
fresh Phoenix `Player.log` for plugin and rendering errors. Do not treat a
successful build as runtime verification.

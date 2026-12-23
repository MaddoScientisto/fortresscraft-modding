# Icon Signs and Hopper Projector - Version 1

This package adds a craftable Phoenix icon sign and an experimental hopper
holographic projector.

- Interact with an Icon Sign to open a searchable, scrollable grid of the
  current `ResearchIconAtlas` entries and choose its icon manually.
- Use the sign's options to keep it upright or show the first item in an
  adjacent hopper. Hopper mode can be enabled only while a hopper touches the
  sign; the manually selected icon is retained for when hopper mode is off.
- Place a Hopper Holographic Projector face-adjacent to a hopper. It projects
  the icon and current stack size for the first occupied slot in an adjacent
  hopper above a translucent blue truncated-cone beam. The icon and outlined
  count are an upright billboard facing the local player camera. If adjacent
  hoppers are all empty, the beam remains visible with an `x0` count and no
  item icon; with no adjacent hopper, the beam and `x0` marker also remain
  visible without an item icon. The display is derived from the hopper contents
  and is not saved separately.

The sign and projector check the block below first, then the other five
face-adjacent blocks. The lookup filters on Phoenix's `StorageHopper` terrain
cube and, when present, the optional `MaddoScientisto.RubbishHopper` terrain
key before requesting its `StorageHopper` entity. This key-based integration
does not add a plugin assembly dependency: the projector also works with only
the stock hopper variants, and the Rubbish Hopper works without Icon Signs.
If multiple hoppers touch the object, the first non-empty hopper in that order
is used. The projector displays only that hopper's first occupied slot; it
does not aggregate other slots. It has no built-in sign model: the plugin
creates its world anchor, open-ended blue beam, and player-facing icon/count.
Phoenix's build-gun picker targets its object-backed voxel using the Icon
Sign's selection-relevant flags (`hasObject=true`, `isSolid=false`,
`isPassable=true`). The projector omits `ObjectName`, so this does not add a
sign model or a solid terrain cube. The beam is 0.25 blocks tall and descends
below the projector block, with its top aligned to the block's bottom.

Both recipes use one Tin Plate, Manufacturer category, tier 0, craftable
anywhere. Phoenix assigns the mod terrain and value IDs.

Each block has an original AI-generated inventory/UI icon in
`BlockPreview\`. These transparent 64x64 PNGs are named for their
`IconName` keys; the terrain `GUITexture` value remains a separate terrain
atlas placeholder.

## Status and limits

- The plugin derives from Phoenix's `MachineEntity` so the registered mod UI
  can be opened by the game's interaction path. It stores the selected icon
  key plus upright and hopper-mode settings; the sign's versioned save data
  keeps older icon-only saves readable.
- Upright mode preserves the sign's horizontal facing while aligning its
  model with world up and corrects the icon's UV orientation. Hopper
  mode reads the first non-null item from a face-adjacent hopper and leaves the
  manual icon unchanged; its amount label uses a font material and a black
  text outline.
- The picker uses a custom UI Toolkit overlay injected into the existing
  `Mission Status (Toolkit)` HUD document. It has a searchable, scrollable
  grid of all usable icon-atlas entries. This is a version-sensitive
  plugin-side extension; Phoenix does not support registering arbitrary
  Machine Toolkit controls.
- The Icon Sign and projector use original AI-generated block preview artwork.
  Confirm both icons appear in the Manufacturer recipe UI and inventory; this
  custom icon loading path has not yet been manually tested for this package.
- The overlay reserves the lower portion of the HUD document for the quickbar.
  Search focus uses Phoenix's text-entry input rules so gameplay hotkeys do not
  fire while typing.
- The plugin builds against the installed Phoenix managed assemblies with no
  warnings or errors; runtime behavior still needs manual verification.
- The projector scans the public `StorageHopper.maItemInventory` array without
  changing it, uses `Util.GetIconAndCount` to resolve the item atlas key, and
  uses `ItemManager.GetCurrentStackSize` for its outlined count label. Both the
  icon and count refresh when the first occupied stack changes.
  Phoenix's internal `PeekFirstInventoryItem()` follows the same
  first-non-null-slot behavior. The billboard uses
  `WorldScript.instance.localPlayerInstance.PlayerCamera`, faces the camera
  with world up, and keeps its count small in the icon's lower-right corner.
  When adjacent hoppers have no items, the item quad is hidden but the beam
  and outlined `x0` label remain visible.
  Its cone mesh is open at both ends, narrow at the bottom, wider at the top,
  and uses a transparent blue material. The projector uses Phoenix's
  `Transparent` terrain layer with low-alpha atlas tile 728 on top instead of
  visible tile 192. The absence of a visible top face still needs manual
  verification.
- The latest render attempt showed a black square. `Player.log` traced this to
  cloning Phoenix's non-readable icon atlas; the renderer now uses the original
  texture. Atlas entries are 64 x 64 pixels, which limits sharpness when
  enlarged. The selected key now opts the entity into Phoenix's save path via
  `ShouldSave`; save/reload and the updated rendering still need manual
  verification.
- The sign face uses the built-in TextMesh's front-facing direction and a
  horizontal UV correction; its amount label uses a matching horizontal text
  correction. Upright rotation follows Phoenix's current rotation flags.
  Rotation callbacks only schedule Unity work; model transforms are adjusted
  later by `UnityUpdate` on the main thread. Missing model renderers are
  treated as not-yet-ready and retried instead of being sent to Phoenix's error
  reporter. Face placement, rotation, persistence, and network behavior still
  need manual verification.
- No game assets or external loader are bundled.

## Build

Build `../icon-signs-plugin/IconSigns.Plugin.csproj` with
`FortressCraftPhoenixManagedDir` pointing to Phoenix's
`FortressCraftPhoenix_Data\Managed` directory. The plugin DLL is written beside
`mod.config` in this version folder.

## Manual test

Use a disposable single-player world. Enable the mod, craft and place an Icon
Sign and a Hopper Holographic Projector; verify their custom icons appear in
the Manufacturer recipe UI and inventory. Then test the sign's picker, search,
display, and save/reload behavior. Test
upright mode on a tilted placement, use the rotation button, and toggle hopper
mode with and without a face-adjacent hopper; confirm the sign stays upright,
changes heading, and the manual icon returns when hopper mode is off.
Separately, craft a Hopper Holographic Projector, place it face-adjacent to a
hopper containing items, and verify the blue beam, first item's icon, and
outlined count. Move around it and confirm the icon remains upright and turns
toward the player. Change the stack size and verify the count updates; empty
all adjacent hoppers and confirm the icon disappears while the beam remains
visible with `x0`. Try selecting and removing the projector with the Build Gun,
and verify the player can still pass through it. Remove all adjacent hoppers
and confirm the beam and `x0` remain visible without an icon; remove the
projector and confirm its beam and marker disappear.
When the Rubbish Hopper is enabled, verify the projector also reads its first
stored item. Then disable Icon Signs and confirm the hopper still works.
Also check that the sign icon and count are not mirrored, the saved hopper icon
appears immediately after reload, and the amount appears as readable white
text with a black outline. Confirm the projector count is readable, small, and
in the lower-right corner. View the projector from above and confirm its top
face has no unexpected texture.
Check the Phoenix `Player.log` for plugin, atlas, UI, or rendering errors. Do
not treat a successful build as runtime verification.

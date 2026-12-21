# Icon Signs - Version 1

This package adds one craftable Phoenix sign. Interact with a placed sign to
open a searchable, scrollable grid of the current `ResearchIconAtlas` entries
and choose one.
The selection is manual; hopper contents are not read or displayed.

The recipe follows the shipped sign: one Tin Plate, Manufacturer category,
tier 0, craftable anywhere. Phoenix assigns the mod terrain and value IDs.

## Status and limits

- The plugin derives from Phoenix's `MachineEntity` so the registered mod UI
  can be opened by the game's interaction path. It stores the selected icon
  key as a string and attaches an atlas-textured quad to the sign model.
- The picker uses a custom UI Toolkit overlay injected into the existing
  `Mission Status (Toolkit)` HUD document. It has a searchable, scrollable
  grid of all usable icon-atlas entries. This is a version-sensitive
  plugin-side extension; Phoenix does not support registering arbitrary
  Machine Toolkit controls.
- The overlay reserves the lower portion of the HUD document for the quickbar.
  Search focus uses Phoenix's text-entry input rules so gameplay hotkeys do not
  fire while typing.
- The plugin builds against the installed Phoenix managed assemblies with no
  warnings or errors; runtime behavior still needs manual verification.
- The latest render attempt showed a black square. `Player.log` traced this to
  cloning Phoenix's non-readable icon atlas; the renderer now uses the original
  texture. Atlas entries are 64 x 64 pixels, which limits sharpness when
  enlarged. The selected key now opts the entity into Phoenix's save path via
  `ShouldSave`; save/reload and the updated rendering still need manual
  verification.
- The face placement uses the renderer-bound surface nearest the TextMesh
  anchor and corrects quad/UV orientation. Quickbar/input handling, face
  placement, persistence, and network behavior still need manual verification.
- No game assets or external loader are bundled.

## Build

Build `../icon-signs-plugin/IconSigns.Plugin.csproj` with
`FortressCraftPhoenixManagedDir` pointing to Phoenix's
`FortressCraftPhoenix_Data\Managed` directory. The plugin DLL is written beside
`mod.config` in this version folder.

## Manual test

Use a disposable single-player world. Enable the mod, craft an Icon Sign from
one Tin Plate in the Manufacturer, place it, and interact. Confirm the picker
stays above the quickbar. Focus Search, type a query containing `E`, and verify
that the window stays open and filters results. Scroll and select an icon;
confirm that it fills most of the sign board without covering its frame. Save
and reload, then confirm the selection remains. Check the Phoenix `Player.log`
for plugin, atlas, UI, or rendering errors. Do not treat a successful build as
runtime verification.

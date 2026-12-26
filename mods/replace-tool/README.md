# Replace Tool

The Replace Tool is a native FortressCraft: Phoenix mod for exact-match
terrain replacement in face-oriented areas. Craft the reusable tool for one
Tin Bar and keep it in your ordinary inventory.

## Controls

- Press **F8** to enter or leave Replace Tool mode. Entering mode switches to
  a clone of Phoenix's handheld scanner, with the mod options shown on its
  screen. Leaving restores the previously selected native tool.
- **Primary Tool** replaces the target area.
- The **mouse wheel** cycles 1x1 -> 3x3 -> 5x5 -> 1x1; **Pick** does the
  same for controller use.
- **Secondary Tool** opens the cosmetic picker. In the picker, Pick browses,
  clicking a cosmetic selects it, Primary Tool selects the highlighted
  cosmetic, and Secondary Tool, Escape, or the Close button exits.

The picker shows a mouse pointer and outlines the exact eligible matching
blocks that would be replaced under aim; the outline is hidden while the
picker is open or the target is invalid. A preview does not guarantee that
enough Construction Paste is available.

Tool actions use Phoenix's logical mouse/controller bindings, including its
inversion setting. The wheel is direct mouse input. F8 is a fixed hotkey, not
a configurable Phoenix control. The mode is available only while the Replace
Tool is in ordinary inventory.

## Replacement rules

The center must be terrain Phoenix permits the Build Gun to delete. Area
modes extend parallel to the selected face and replace only cells matching the
center's exact terrain type and value. Invalid, protected, unavailable,
ore/resource, entity-backed, machine, and non-matching cells are not replaced;
the center must be eligible. A 3x3 or 5x5 mode can therefore preview fewer
than 9 or 25 replacements when nearby terrain does not match.

The picker lists visible decorative terrain that is neither resource nor
entity/machine-backed and has a field-craftable placement recipe using only
Construction Paste. Before changing any cell, the plugin checks that the
inventory can cover the recipe cost for the whole eligible area. Each
successfully started replacement consumes one placement recipe even if the
destination block is already in inventory.

Once the new block is observed in place, the tool returns Phoenix's break
yield, not the removed block itself. `TerrainData.GetCubeDropType` resolves
configured cube/item drops and quantities. If it yields no stack, the tool
mirrors the Build Gun's Decoration rule (one Construction Paste) and
`GenericPipe` rule. A full yield is added to inventory only when it fits;
otherwise it is dropped at the replaced cell. A block with no Phoenix break
yield returns nothing.

## Build

Build the sibling plugin project against Phoenix's current managed
assemblies:

```powershell
$env:FortressCraftPhoenixManagedDir = '<Phoenix install>\FortressCraftPhoenix_Data\Managed'
dotnet build mods\replace-tool-plugin\ReplaceTool.Plugin.csproj --configuration Release
```

The plugin DLL is emitted beside `mod.config` in `mods\replace-tool\1`. The
local deployment uses a directory symlink named
`MaddoScientisto.ReplaceTool` pointing to the workspace package; do not copy
package files into the game installation.

## Manual test

Use a disposable Phoenix world. Craft the tool for one Tin Bar, keep it in
ordinary inventory, and press F8. Check that the scanner clone and option
screen appear and that F8 restores the previously active tool. Without the
tool in inventory, F8 should not activate the mode.

Test all three area sizes and the filtered picker. Check that the scanner
display and `[ReplaceTool]` log report each selected size, that option values
are green, and that the live Construction Paste count is visibly distinct
and updates when paste is spent. Compare the preview's exact-match target
count with the surroundings. Check the mouse and controller actions with
inversion both enabled and disabled. Verify that the pointer appears,
clicking a cosmetic selects it, and Close, Escape, Secondary Tool, and F8
exit cleanly. Check that wheel-up/down cycles area size and that the preview
outlines only the matching eligible targets and disappears for invalid
targets and while the picker is open. Verify exact matching on all six hit
faces, insufficient-paste abort, protected cells, ore/machine exclusions,
and per-cell paste costs. Verify the source's configured Phoenix break yield,
including Decoration and `GenericPipe` fallbacks, no-yield blocks, and a full
inventory causing the entire yield to drop at the replaced cell. Check the
current Phoenix `Player.log` after testing.

The Release plugin currently builds with zero warnings and errors. The
user confirmed the redesigned mode loads and the picker opens, but the pointer
was invisible. The pointer, click selection, wheel control, and area preview
changes are build-verified and still need the user's manual test. Scanner
display, paste charging, area replacement, and returned-block behavior also
remain runtime checks, including break-yield delivery and scanner colors. The
transparent 64x64 item icon was AI-generated for
this mod.

The Steam preview is AI-generated illustrative artwork made with the
image-generation tool available in Copilot. The tool did not expose the model
name. It is not a gameplay screenshot.

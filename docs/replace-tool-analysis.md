# Construction-Paste Replace Tool

**Status:** Idea and feasibility analysis only. No package or plugin has been
implemented, and no in-game behavior has been tested.

## Goal and first-version scope

Add a handheld Phoenix tool, using the intended existing scanner model, to
replace eligible terrain in a small area with a selected cosmetic block.
Keep the first version limited to:

- Area modes of 1x1, 3x3, and 5x5, cycled with the middle-mouse action.
- A right-action block picker listing only eligible Construction Paste
  cosmetics.
- A left-action replacement using the selected block.
- Construction Paste consumption and recovery of replaced blocks to player
  inventory, with overflow dropped into the world.
- Terrain only: no ores and no machines or anything the ordinary Build Gun
  cannot destroy.
- Mouse and controller actions that follow Phoenix's bindings and inversion
  setting.

This is a focused replacement tool, not a port of Building Gadgets' other
gadgets, modes, anchors, undo system, or energy system.

## Suggested replacement behavior

Use the voxel under the aim point as the center of a face-oriented square:
1x1 affects the center, while 3x3 and 5x5 cover the corresponding number of
cells parallel to the face that was hit. Check each cell independently and
skip cells that are protected, invalid, or not eligible. The center voxel must
itself be eligible; aiming at ore or a machine should not allow neighboring
cells to be changed.

For a safe MVP, match candidates to the hit voxel's terrain identity/value,
following Building Gadgets 2's default exact-match exchange behavior; do not
add a fuzzy "replace anything" mode. If the intent is to change every eligible
terrain type in the square instead, decide that before implementation.

Only consume paste and return the old block after a replacement actually
succeeds. A no-op (including replacing a block with the same selection) costs
nothing. Prefer preflighting the target set and paste requirement before
mutating the world; if Phoenix requires partial application, report the
changed/skipped counts and never charge for skipped cells. Use Phoenix's
normal dig-drop data and item insertion/drop paths rather than assuming each
terrain cell maps to one identical item.

## Phoenix feasibility and constraints

The inspected installation is FortressCraft: Phoenix 1.03c. Static inspection
used its current `Assembly-CSharp.dll` (SHA-256
`b3eff0cff3e6132d3af68f25abab2636daea265e7150fc1db5bf1a2f49f04463`,
MVID `1f50d8de-a9f8-43bd-a3ff-2644082f0576`); this establishes code structure,
not runtime success.

- Phoenix's `PlayerBuilder` has `BuildOrDelete`, `Dig`,
  `TryDigExpectedBlock`, and base-protection checks. The observed call path
  includes `BuildOrDelete` to `Dig` and `Dig` to `BuildImmediate`. This is
  promising prior art for matching vanilla Build Gun restrictions, but the
  investigation did not establish a public batch-replacement API or prove
  that invoking the dig path from a mod action is safe. Recheck its exact
  eligibility and mutation behavior before implementing the area operation.
- Mod `Items.xml` is not one of Phoenix's loaded mod XML inputs. The assembly
  does expose `ModManager.AddNewItem(string, ItemType)`, a `ModItemMap`, and
  the `FortressCraftMod.PerformItemAction` / `ModRegistrationData` item-action
  surfaces. These make a plugin-defined tool plausible, but do not yet prove
  the custom item's inventory presentation, held model, input dispatch, or
  multiplayer behavior. Prove those in a one-item vertical slice before
  building the replacement loop.
- The actual Construction Paste key in Phoenix data is `ConstructionPaste`.
  Shipped decoration recipes have different paste amounts (for example, the
  Truss recipe costs 2 and several supporter decorations cost 4). Recipe
  cost alone does not prove the Build Gun's per-placement charge, so the
  replacement cost must be checked against the Build Gun's placement rules;
  do not silently assume a universal one-paste-per-cell rate.
- Do not construct the picker by trusting a `Decoration` tag alone. The
  shipped `Base_Scanner` terrain entry is tagged both `Machinery` and
  `Decoration` and is entity-backed. The candidate list needs an explicit
  machine/ore exclusion and must contain only blocks the Build Gun can place
  using Construction Paste. Use Phoenix-assigned IDs and loaded terrain/item
  data, not Evolved IDs.
- Phoenix exposes native plugins, but its registered entity UI is a machine
  window, not a general handheld-tool screen. A Toolkit overlay may be
  possible, as in the version-sensitive [Icon Signs picker](../mods/icon-signs-plugin/IconSignPickerToolkit.cs),
  but displaying the UI *on the scanner model* is a separate rendering/UI
  question. The current data has scanner-named terrain and suit-upgrade
  entries; the precise model intended by “FCP scanner model” still needs to
  be identified.

The proposed route is therefore a Phoenix-native plugin, with the tool item,
action dispatch, and scanner presentation proven first. Do not add another
loader. World edits, paste consumption, and item recovery must be
server-authoritative where multiplayer is supported.

## Block picker and possible shared UI

The current Icon Signs picker is an icon-atlas browser: its
`IconAtlasCatalog` enumerates `ResearchIconAtlas` names and UVs, while
`IconSignPickerToolkit` is coupled to sign state and sign-mode controls. It is
not a terrain/block viewer and cannot be reused unchanged for this filter.

For the MVP, keep the picker-specific catalog/filter with the replace tool.
If both mods prove they need the same generic scrollable grid, extract only
that presentation component behind a data-source/selection callback; keep the
icon-atlas and eligible-terrain catalogs separate. Avoid a new shared-library
dependency until the Phoenix plugin loader's cross-mod assembly dependency
behavior and both consumers are verified.

## Reference algorithm

Building Gadgets 2's [`GadgetExchanger`](https://github.com/Direwolf20-MC/BuildingGadgets2/blob/main/src/main/java/com/direwolf20/buildinggadgets2/common/items/GadgetExchanger.java)
collects candidate positions through its selected mode, while
[`BaseMode`](https://github.com/Direwolf20-MC/BuildingGadgets2/blob/main/src/main/java/com/direwolf20/buildinggadgets2/util/modes/BaseMode.java)
handles face-oriented targeting and exact-state matching by default.
[`BuildingUtils.exchange`](https://github.com/Direwolf20-MC/BuildingGadgets2/blob/main/src/main/java/com/direwolf20/buildinggadgets2/util/BuildingUtils.java)
then validates each candidate, skips unchanged blocks, checks resources, and
queues the exchange. Borrow the broad sequence—collect, filter, validate,
apply, account for resources and returned blocks—not its Minecraft-specific
block/item APIs. The repository identifies the project as MIT-licensed
([license](https://github.com/Direwolf20-MC/BuildingGadgets2/blob/main/LICENSE));
this proposal uses it as a behavior reference and copies no source.

## Decisions and implementation gates

1. Confirm which scanner model and exact UI surface are intended.
2. Prove Phoenix can register, display, equip, and dispatch actions for a
   plugin-defined tool item.
3. Confirm the Build Gun's real paste charge and drop rules for eligible
   cosmetics; settle whether a short paste inventory aborts the whole area or
   permits a reported partial result.
4. Confirm whether exact hit-block matching is the desired default.
5. Map replace, picker, and mode-cycle actions to Phoenix's logical mouse and
   controller bindings. Do not hard-code raw mouse-button indices; test both
   normal and inverted settings.
6. Implement 1x1 first, then 3x3 and 5x5 only after the single-cell action
   passes manual tests.

## Manual acceptance checks

- The intended scanner model and on-tool picker/mode display are visible and
  do not interfere with normal controls.
- Middle action cycles 1x1 -> 3x3 -> 5x5 -> 1x1; right action opens and
  dismisses the filtered picker; left action uses the current selection.
- Run the same actions with mouse and controller, with the inversion setting
  both enabled and disabled.
- A 1x1 replacement changes exactly one eligible terrain cell; 3x3 and 5x5
  are centered on the aimed cell and oriented to the hit face.
- Ore, machines, protected cells, Build-Gun-ineligible terrain, unchanged
  cells, and cells outside the selected area remain untouched.
- Paste is charged only for successful replacements at the confirmed rate.
  Replaced-block drops enter inventory; overflow appears as world drops.
- Recheck the current `Player.log` for action, inventory, networking, and UI
  errors. Static inspection or a successful build is not runtime confirmation.

## Evidence and related notes

- Installed Phoenix `Default\Data\TerrainData.xml`, `Items.xml`, and
  `ManufacturerRecipes.xml`: scanner entries, decoration/machinery tags, and
  Construction Paste data.
- Installed Phoenix `Assembly-CSharp.dll`, inspected statically with REA:
  `PlayerBuilder`, `ModManager`, `FortressCraftMod`, `ModRegistrationData`,
  item-action types, and item/inventory APIs. No in-game test was performed.
- Workspace context: [general Phoenix modding guide](./fortresscraft-phoenix-modding.md)
  and [Icon Signs analysis](./icon-signs-analysis.md).

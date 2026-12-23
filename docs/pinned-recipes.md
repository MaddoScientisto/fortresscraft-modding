# Pinned Recipes for FortressCraft: Phoenix

## Status

A buildable visual-only chapter-list prototype and versioned mod package exist
in [`../mods/pinned-recipes`](../mods/pinned-recipes) and its sibling
[`../mods/pinned-recipes-plugin`](../mods/pinned-recipes-plugin). The user
confirmed the HUD panel and inventory display work in-game. The last checked
`Player.log` recorded Handbook controls attached on the Simplified Experimental
Pod, Research Assembler, Basic PCB, PCB Assembling Plant, and Primary PCB
topics, along with a successful Pin callback. The user confirmed the
Simplified Experimental Pod controls are now visible. The log contains no CLR
exception near the reported pause-menu Handbook use. It records Primary PCB's
article being built through Phoenix's `CraftingManager` and
`HandbookManager.MaterialRecipePages` path, then the plugin attaching its
control; after Escape, the pause event is logged from `UIManager`. The log does
not capture whether the legacy crafter UI remained visible, so it cannot
establish the cause of that visual issue. The plugin adds controls to the
Handbook article and an overlay beside the Toolkit Handbook button; it does
not show or hide the legacy crafter UI. This gives no direct evidence that the
mod caused the stuck UI, but does not rule out an interaction. Pins now persist
client-locally across worlds and game restarts using ordered recipe keys and
counts; the save/restore behavior still needs manual verification. A
2026-12-23 reload test found the first persistence file contained only
`schemaVersion`, because Unity's `JsonUtility` omitted the private nested entry
list. The plugin now uses Phoenix's shipped Newtonsoft.Json assembly and treats
that earlier empty shape as an empty list; the two pins from that test were not
present in the file and must be pinned again. The plugin
matches rendered output names and recipe-set headings across the Handbook
section map, with a section-level fallback when no heading exists. `Unpin All`,
Unpin/decrement, pages without recipes, and broader machine-output coverage
still need manual verification. Automatic decrement after Toolkit or Q/Extract
output retrieval also needs manual verification.
The assistant has not
launched or controlled the game. The
package is exposed through the existing
`MaddoScientisto.PinnedRecipes` directory symlink; its files remain in the
workspace. The current plugin build succeeds with zero warnings and errors.

## Verdict

The recipe and inventory logic is feasible with Phoenix's native plugin
system. The installed build already has a UI Toolkit HUD surface and a modern
manufacturing recipe view, but the native mod API does not expose them as
extension points. The difficult part is adding buttons to three different
presentations and keeping them attached when those views rebuild.

The implementation uses a native `FortressCraftMod` plugin for the pin list
and HUD, plus narrowly scoped reflection-based UI injection for the shared
crafting Toolkit button. Both Self-Craft and manufacturing-plant entry points
use that Toolkit in the installed build. Unrelated or legacy-only crafter
panels have not yet been identified or verified.

## Intended behavior

- Add a pin/unpin action beside the existing handbook/help action for a recipe
  in self-crafting, manufacturing-plant crafting, and handbook recipe details.
- Keep `Pin +1` available for an already-pinned recipe; `Unpin` removes one
  pin, and removes the recipe from the list when its count reaches zero.
- Show `xN` beside a pinned recipe heading when its count is greater than one,
  and multiply ingredient requirements and progress by that count.
- Add `Pin +1` and `Unpin` controls to Toolkit Handbook material pages for each
  recipe that produces the displayed item, and to machine pages for each
  machine output recipe.
- Show `Unpin All` in Self-Craft and manufacturing when at least one recipe is
  pinned; it clears the shared pin list.
- Show pinned recipes in a HUD panel with their ingredients and player
  inventory allocated from top to bottom in pin order, such as
  `allocated / required`.
- Keep recipe identity separate from output identity. Store the recipe's
  `CraftData.Key`, so two recipes that produce the same item remain distinct.
- Treat pins and counts as UI state only. The panel must not craft, reserve, or
  move items, and should not count a plant's buffers as player inventory unless
  that is deliberately added as a separate source.

Pins persist client-locally across worlds and game restarts. Whether suit
inventory counts are included remains a product decision. Counts use a 32-bit
integer and stop incrementing at its maximum.

## Assembly evidence and compatibility

Rechecked 2026-12-20. The installed `Assembly-CSharp.dll` has SHA-256
`eae7990a0eeafe98f19573774414069b193fcaf4aebbf77af7cb484baf4f9cde` and MVID
`ded6e19e-bf23-494d-ab51-8e8fb98fded8`. REA inspected it statically; static
inspection does not prove runtime behavior. The plugin base, HUD attachment,
and manufacturing Toolkit call path below were checked against this
2026-12-20 build. The Handbook machine-output path was then rechecked on
2026-12-21 against the installed assembly with SHA-256
`18960398c44319a26b435898b19ef77a0178e8b94959c147fcc35efdecb451e0` and MVID
`26629dfe-cf80-4949-ad4e-99226356ac81`. REA confirmed that
`MaterialRecipePages` calls `CraftingManager.GetMatchingMachineRecipes` with
`WorldScript.mLocalPlayer` and the selected topic key, and that the selector
matches recipe sets by `RecipeSet.MachineKey`. This verifies the static call
path, not Handbook runtime placement. The current identity also differs from
the one recorded in the [general Phoenix modding guide](./fortresscraft-phoenix-modding.md).

### Chapter mission-list prototype

The prototype in `PinnedRecipesPlugin.cs` uses Phoenix's native
`FortressCraftMod` plugin route. It scans every 0.5 seconds for the separate
`UIDocument` on the `Mission Status (Toolkit)` GameObject, finds its
`mission-stack`, and measures the visible direct-child mission rows. It adds a
namespaced, non-interactive card to the document root, positioning it just
below and right-aligned to those rows, with a 380-unit width cap. This avoids
using the full-screen parent as a layout sibling. The earlier full-width
sibling attempt was reported misplaced by the user; the user confirmed that
the current bounds-based placement is visible and looks good. The previous
bottom-anchored panel was reported too tall. It now sizes to its contents and
uses the remaining space to the HUD root's bottom as its maximum height; this
fit-content behavior still needs manual verification.

The panel displays pinned recipes in insertion order, with an empty state
when no recipes are pinned. It sizes to its contents until it reaches the
bottom of the HUD root; the vertical list scrolls if its contents exceed that
available height. A right-side content inset keeps recipe items clear of the
scrollbar. Each recipe header shows the machine icon from its recipe-set
definition before the output icon. The `Pinned Recipes` and `Components`
headings have been removed and card spacing tightened. Each entry uses
`CraftData` helpers for output and ingredient names, icons, and tints;
duplicate costs are grouped before inventory is allocated across recipe rows
in display order. Each item or cube/value stack is allocated independently,
so shared inventory is not counted for multiple recipes. The new icon and
fit-content overflow layout still need manual verification. The crafting adapter reads the active
`ManufacturingRecipeDisplay.Key` and resolves it through the private
`CraftingPanelLabel.manufacturingSources` dictionary. Self-Craft and
`ShowManufacturingPlant()` both use `ShowToolkitManufacturing()` in the
installed assembly, so the adapter now handles either mode and does not gate
on `mSelectedPlant`. It obtains the Handbook `Button` from the view's private
`ManufacturingPlantView.handbook` field; the previous name-based search
reported in `Player.log` did not find it. The injected `Pin +1`, `Unpin`, and
conditional `Unpin All` buttons are absolute-positioned overlays outside
`ManufacturingPlantView.Root`,
anchored to the Handbook button's measured world bounds transformed into the
overlay host's local coordinates. It does not add
children to the manufacturing view or move the game-owned Handbook control.
`Pin +1` stays immediately left of Handbook; `Unpin` and `Unpin All` expand to
its left without shifting it, with `Unpin All` at the far left.
Its fill, border, radius, and text color are styled explicitly because copying
the Handbook button's resolved appearance rendered as plain text. Earlier
injections were followed by repeated `ManufacturingPlantView.Caption`
null references during Toolkit updates. The user later confirmed that the
overlay button worked; the latest checked log contained no such errors. The
adapter tracks the view/root identity to avoid duplicate buttons after a
rebuild. `Pin +1` increments the recipe count, `Unpin` decrements it, and
`Unpin All` clears every pin. Recipe controls on other crafter panels are
covered only if they use this shared Toolkit; world-hover output pickup uses
the separate `Extract` handler described below. A pin
stores one ordered entry per recipe key with a count. The panel remains
informational only: it does not add a mission, alter chapter progress, or
persist pins. The earlier static Logistics Hopper preview is no longer
hard-coded.

Automatic decrement wraps `ManufacturingPlantView.Collect`, snapshots the
output stack and player inventory, and invokes the original action unchanged.
Pins are reduced only after the output is removed and inventory gains the
collected quantity; network clients wait for synchronization for up to 20
seconds, then retain the pins and log a warning if collection is unconfirmed.
The batch count is the number of complete `CraftData.CraftedAmount` yields,
clamped to the pinned count. Since an output hopper stores product type and
quantity rather than recipe provenance, the active/selected recipe is used
when it matches; otherwise only a unique pinned recipe for that output is
eligible. Ambiguous matches are left unchanged. This is based on static
inspection of `ManufacturingPlantView.Collect`, the
`CraftingPanelLabel.ButtonClicked("Queue_Output_Icon")` path, and the installed
assembly's output-transfer logic; runtime behavior still needs user testing.

The world-hover Q pickup uses a separate path: `UIManager.UpdateCraftingPopup`
checks the `Extract` input for the selected manufacturing plant/module and
calls `CraftingPanelLabel.ExtractAutomatedOutput`. The plugin samples that
plant's output and inventory each frame, then associates an `Extract` press
with the current or previous sample to handle either Unity update order.
It uses the same output-change and inventory-increase confirmation before
decrementing pins. This path is also unverified in-game.

The user has verified panel placement, inventory display, the previous
crafting button build, and the new Handbook control placement on a
multi-recipe page. The latest log records a successful Pin callback without a
mod exception. Unpin/decrement and no-recipe-page behavior remain unverified.

### Rendering comparison with Quest Assistant

The downloaded Quest Assistant Workshop plugin (`InferSSD.QuestAssistant`,
item `3860583670`, version `0.1.2`; DLL SHA-256
`f045bb36b13a88077f636f64c2ce4ca4f2f2f0c80febe31704ad7bcd3de439f2`) renders
a current-objective assistant HUD rather than a user-managed list of pinned
recipes. REA's static managed inspection (`ev_7385ab5e77a3e3ef24c605e27dfc93dc62a314f88f496fe37b0f37104e1ee46f`)
shows its `UIOverlay` finding `Mission Status (Toolkit)` and querying its
`mission-stack` and `message` elements. It creates a separate `Quest Assistant
HUD` GameObject and `UIDocument`; `HudView` uses UI Toolkit labels and
`Painter2D` paths to draw a custom frame, ingredient slots, and completion
ticks.

Quest Assistant takes the tracked document's `PanelSettings`, increments its
`sortingOrder`, then assigns that same settings object to its new document; it
does not clone the settings. Pinned Recipes instead adds a mod-owned
`VisualElement` directly to the existing mission document's root. Its panel
is a vertically scrollable, content-sized recipe-card list, right-aligned
below the visible mission rows, capped at 380 UI units wide and at the
remaining root height. The cards use recipe/ingredient icons and labels,
dividers, inventory counts, and thin progress tracks. The `Pin +1`, `Unpin`,
and `Unpin All` controls are separate overlays beside the crafting
Handbook control; Handbook recipe actions are added to their matching article
sections. These Pinned Recipes details are implemented in
[`PinnedRecipesPlugin.cs`](../mods/pinned-recipes-plugin/PinnedRecipesPlugin.cs).

Both mods use UI Toolkit and attach HUD content around the mission tracker, but
they use different rendering structures: Quest Assistant draws a custom
objective panel in an additional document, while Pinned Recipes builds
standard UI Toolkit elements inside the existing document and adds contextual
recipe controls. The sorting-order change in Quest Assistant may affect
stacking when both mods are enabled because it reuses the tracker's
`PanelSettings`; the visible effect of that interaction has not been tested.
REA establishes the implementation statically, not the two mods' runtime
co-rendering.

### Plugin route and API boundary

- Phoenix's `ModManager.LoadPlugins` scans mod package roots for
  `plugin_*.dll`, checks the game's plugin security confirmation, loads the
  assembly, and attaches `FortressCraftMod` subclasses to a game object.
- `ModRegistrationData.RegisterEntityUI(string, BaseMachineWindow)` registers
  a machine window for a key. The current registration type has no general
  HUD, crafting-button, or handbook-control registration method.
- The existing [Storage Crates analysis](./storage_crates.md) and sibling
  plugin project demonstrate this workspace's native plugin build pattern.
  Keep plugin source outside the deployed mod package so Phoenix does not scan
  it as another package. Do not add BepInEx or MelonLoader as a workaround.

### Recipe selection surfaces

- `CraftingPanelLabel` routes both `ShowSelfCrafting()` and
  `ShowManufacturingPlant()` through `ShowToolkitManufacturing()`. The adapter
  reads the non-public `ToolkitPointerRoot` getter and the private
  `manufacturingSurface` and `manufacturingSources` fields through reflection,
  then maps the selected `ManufacturingPlantView.Selected` display key back
  to its `CraftData`.
- The shared adapter gets the Handbook control from the private
  `ManufacturingPlantView.handbook` field and inserts the pin button before
  it. It no longer limits itself to Self-Craft. It does not patch the older
  `CraftingPanelButtonScript`/NGUI path for recipe controls; any crafter that
  bypasses the shared Toolkit still needs its own recipe-control adapter. The
  world-hover output pickup has its own `Extract` handler.
- The Toolkit recipe actions include `Help` and `Reminder`; the current
  `Reminder` callback adds a 300-second mission reminder. Do not repurpose it.
  The existing Handbook action is left unchanged.
- Toolkit material articles are built by `HandbookPanelScript.BuildToolkitArticle`,
  which passes the selected `ToolkitTopic.Key` to
  `HandbookManager.MaterialRecipePages`. That method reads `CraftData.CraftedKey`;
  the plugin enumerates matching recipes in `mRecipesForSet` order, then retains
  any matching recipes from `maCraftData` that were not in that dictionary.
  `MaterialRecipePages` wraps recipes in `Handbook.Page` entries and inserts
  the item overview at index 0. `HandbookArticleRenderer.Render` stores
  rendered sections in a private dictionary keyed by the original page index;
  it can remove a section with only one child, so querying the visible
  `hb-section` elements as a contiguous list does not preserve page indices.
  The plugin first matches a section by the rendered output name, then by its
  recipe-set heading across that map; it uses the expected page index as a
  fallback and appends controls to the section if no heading is available.
  `mSelectedRecipes`
  belongs to the research-entry path and is not the material-page recipe
  mapping. The article renderer's `Handbook.LinkTarget` remains a navigation
  callback, not a general action callback, so pinning is implemented with
  dedicated buttons after render. The page mapping was checked against the installed assembly with REA
  (`ev_0b63dcfc2d578f0cf10583b7a6ec6b22f1005a97ee7cd5ad3e62e72111fa9c61`,
  `ev_abb5917cf6bba3731b12e755826acd8689679c2287a9b933a61e903f508a0858`,
  `ev_a369888a0e509828b776e0929e03c44485ac050dce6487febb868fa3943f3914`);
  the user confirmed placement on a multi-recipe page and on Simplified
  Experimental Pod. The latest log also records controls being attached on
  Research Assembler, Basic PCB, PCB Assembling Plant, and Primary PCB topics;
  other recipe-page layouts still need manual verification.
- For machine topics, `MaterialRecipePages` also calls
  `CraftingManager.GetMatchingMachineRecipes(WorldScript.mLocalPlayer, key)`.
  The plugin now uses that same selector after ordinary output recipes, so the
  pin rows follow the Handbook page order and use each machine recipe's
  `CraftData.Key`. It skips any preceding ingredient-recipe sections when
  locating the machine-output headings.
- The chapter mission list is separate from the top HUD document.
  `MissionManager.EnsureMissionStatusSurface` creates `Mission Status
  (Toolkit)`, and `BindMissionStatusTree` finds `mission-stack` and binds a
  `MissionStatusView`. `ProjectMissionStatuses` updates the mission rows;
  `MissionManager.LateUpdate` rebinds and projects them. The prototype inserts
  its panel outside the managed row collection and positions it from visible
  row bounds, so pinned recipes remain visual-only. The target, bounds, and
  ordering are static evidence and need manual verification.

### Future chapter-mission goal

The user wants pinned recipes to become real chapter mission objectives in a
future task, rather than only informational rows. The current build contains a
mission queue and `MissionManager` add/enqueue paths, but no pinned-recipe
mission integration has been investigated or implemented. Before attempting
that, trace mission creation, chapter progression, persistence, and completion
semantics; do not treat adding a visual row as a real mission.

The legacy crafting panel, modern manufacturing Toolkit, and handbook may use
different Unity UI systems and lifecycles. Support both available presentations
rather than assuming a single injected button will cover every view.

### Recipe and inventory data

- `CraftData.Key` is the appropriate persistent recipe identity;
  `CraftData.Costs` contains the ingredient requirements. Each `CraftCost`
  resolves to either an item type or a cube type/value and has an amount.
- `PlayerInventory.GetItemCount(itemType)` and
  `GetCubeTypeCountValue(cubeType, cubeValue)` expose the counts needed for
  ingredient rows. `CraftingManager.CheckInventoryResources` uses those
  methods for normal craft affordability.
- `WorldScript.mLocalPlayer.mInventory` is the local player's inventory.
  `CheckInventoryResources` selects cube/value costs when `CraftCost.CubeType`
  is greater than zero, otherwise it uses `CraftCost.ItemType` unless that
  field is `-1`. The count methods used by the prototype read
  `PlayerInventory.maItemInventory`, excluding suit inventory.
- Phoenix's manufacturing recipe display also computes `Owned` and
  `AffordableBatches`; ingredient counts use player inventory and exclude suit
  inventory. The v1 recommendation is to match that behavior and show player
  inventory only. Do not include suit contents, machine buffers, or machine
  output in the same count without a separate product decision.
- Combine duplicate cost entries for the same item or cube/value before
  calculating the displayed required amount. Resolve stored keys back to the
  current world's recipe data when opening the panel; do not persist
  build-specific numeric item or cube IDs.
- The prototype refreshes counts every 0.5 seconds while its panel is visible.
  It allocates each ingredient stack to recipe rows in pin-list order and
  displays `allocated/required`; the bar fill is capped at 100%. An unavailable
  local inventory is shown as `N/A`, not as a fabricated zero.

## Implementation specification

### V1 behavior contract

- A recipe's count is increased or decreased from self-crafting, a
  manufacturing plant, or a Toolkit Handbook material page. The same recipe
  has the same state on all surfaces.
- The current prototype handles Self-Craft and manufacturing-plant modes that
  use the shared Toolkit, plus Toolkit Handbook material and machine-output
  recipe pages. Pin keys and counts persist in client-local storage across
  worlds and restarts. Legacy-only Handbook and crafter recipe controls remain
  future work; world-hover `Extract` output pickup is handled separately.
- `Unpin All` is visible in the shared crafting Toolkit whenever the pin list
  is nonempty and clears every pinned recipe.
- A confirmed output collection through the shared Toolkit manufacturing UI
  or the world-hover `Extract` action decrements pins by the number of complete
  recipe yields collected. When output-to-recipe matching is ambiguous, pins
  remain unchanged.
- The HUD panel shows each pinned recipe's name/output icon and its ingredient
  rows, with `allocated / (required per craft * pin count)` counts. For each
  item or cube/value type, inventory is allocated top-to-bottom in pin-list
  order, so a unit cannot fulfill more than one recipe row. Progress is
  `min(allocated / total required, 1)`. A pin count represents recipe batches.
  It shows `xN` beside recipe names for counts greater than one; when
  `CraftedAmount` is greater than one, it shows `xN (Y total)`, where
  `Y = N * CraftedAmount` (including `x1` for a single multi-output batch).
  Ingredient requirements remain per-batch costs multiplied by `N`. Long output
  names ellipsize before the count label, which is aligned to the bottom of the
  header row near its divider.
- Counts come from the local player's normal inventory only. They are
  informational; pinning does not reserve, move, or consume materials.
- Keep unavailable or newly locked recipe keys in the pinned list. Render a
  clear unavailable/locked state and allow the user to unpin them; never
  silently discard entries during resolution.
- Use a scrollable panel with one row per recipe key. Preserve insertion order.
- Treat the feature as client-local. Do not change server recipes, crafting,
  machine buffers, or network state. Multiplayer compatibility still needs
  manual testing.

### Components and responsibilities

1. **Plugin bootstrap** — load through Phoenix's native
   `FortressCraftMod` plugin route. Own one service instance per client/world
   lifecycle and release UI callbacks when that lifecycle ends.
2. **Pinned recipe service** — maintain an ordered list plus a set of
   `CraftData.Key` values for fast, duplicate-free toggle/look-up. Publish a
   change notification so all visible pin buttons and the HUD update together.
3. **Recipe resolver** — resolve keys against current recipe data and produce
   display records. Aggregate repeated costs by item type or cube type/value;
   use current names/icons and current IDs only in memory.
4. **Inventory reader** — query `PlayerInventory.GetItemCount` or
   `GetCubeTypeCountValue` for each aggregated cost. Refresh on inventory
   change if a reliable event exists; otherwise refresh at a bounded interval
   while the panel is visible, not every frame.
5. **HUD view** — render a mod-owned, scrollable UI Toolkit panel. Prefer
   attaching a namespaced container to the existing HUD document's top-level
   root, outside the built-in preview element, so it does not inherit the
   preview's visibility rules. If a separate `UIDocument` is needed, clone
   rather than mutate the game's `PanelSettings`, and verify sorting, scaling,
   input capture, and theme compatibility.
6. **Recipe action adapters** — keep separate adapters for the legacy NGUI
   self-crafting panel, manufacturing Toolkit view, and handbook. Each adapter
   must obtain the exact current `CraftData`, add one pin/unpin control next to
   the existing help action, and detach callbacks before its target is
   destroyed or rebound.
7. **Persistence** — store a schema version and ordered recipe-key/count
   entries in a client-local file under Unity's persistent-data directory.
   Use Phoenix's shipped Newtonsoft.Json assembly, write atomically, and
   tolerate missing, unknown, or duplicate keys. Treat the first persistence
   build's schema-v1 file without an `entries` field as empty. Do not use
   `modsettings.xml`, which is world/mod activation data, or write into a save.

### UI integration strategy

- Start with direct UI Toolkit/NGUI hierarchy injection from the native plugin.
  Give injected controls stable names, explicitly enable picking/focus where
  needed, and make attachment idempotent. Track the target tree identity so
  the adapter can remove stale callbacks and reattach after a rebuild.
- For the chapter mission list, locate `Mission Status (Toolkit)`, find
  `mission-stack`, measure its visible rows, and place a uniquely named,
  absolute-positioned informational panel below them on the document root.
  Re-check the target tree periodically so the panel can be repositioned after
  a rebuild. The panel is not a real mission and must not enter the game's
  mission queue or progression state.
- For manufacturing, bind the new action to the same selected recipe used by
  `handbook-action`. Preserve `Help` and the existing 300-second `Reminder`.
  Rebind the action when selection changes and ensure row recycling does not
  leave a stale recipe target.
- Self-Craft and manufacturing-plant modes use the shared Toolkit adapter.
  Add a separate NGUI adapter only for a crafter that demonstrably uses the
  legacy panel, and route it to the selected recipe key rather than an output
  item ID.
- For Toolkit Handbook material pages, use the selected topic key with
  `MaterialRecipePages` and attach each action to its matching rendered recipe
  section. Do not use `mSelectedRecipes`; it belongs to the research-entry
  path. Add a separate legacy Handbook adapter only if that presentation is
  active and needs support.
- For RecipeSet-backed machine-output pages, use
  `CraftingManager.GetMatchingMachineRecipes(WorldScript.mLocalPlayer, key)`
  after the ordinary output recipes, and account for ingredient recipe pages
  before selecting the matching rendered sections.
- The current Managed folder has no `Harmony` assembly. Do not add BepInEx or
  MelonLoader. If direct injection cannot provide stable lifecycle hooks, the
  first spike must verify that a narrowly scoped managed patch library can be
  loaded and patched by Phoenix's native plugin loader before it becomes a
  dependency. Avoid transpilers unless a postfix/prefix cannot satisfy the
  requirement.

### Data and rendering rules

Persist this conceptual shape under
`Application.persistentDataPath/MaddoScientisto.PinnedRecipes/pinned-recipes.json`:

```json
{
  "schemaVersion": 1,
  "entries": [
    {
      "recipeKey": "AuthorOrGame.RecipeKey",
      "count": 2
    }
  ]
}
```

- Keep entries in insertion order. Store the recipe batch count explicitly;
  do not persist `CraftData` objects, localized names, numeric item/cube IDs,
  or inventory counts.
- Load the saved keys before resolving recipes. Resolve against the current
  world's recipe catalog; keep unknown keys and counts, render them as
  unavailable, and allow decrementing or removing them.
- Treat a missing file as an empty pin list. Merge duplicate keys at their
  first position, summing counts up to `Int32.MaxValue`. Leave malformed or
  unsupported-version files untouched and disable writes for that session
  rather than replacing data that could not be read safely.
- A schema-v1 file without `entries` is the known output of the first
  persistence implementation, whose serializer omitted the list. Treat it as
  empty with a warning so future pin changes can save normally; pins missing
  from that file cannot be recovered from it.
- Save after every pin/count change, `Unpin All`, and confirmed automatic
  output-collection decrement. Write a same-directory temporary file and
  atomically replace the previous file. Do not save periodically from `Update`
  or rely only on application shutdown.
- Group duplicate costs before counting. For an item ingredient use the
  `CraftCost` item type; for a cube ingredient use cube type plus cube value.
- Render the available inventory allocated to each ingredient row in pin-list
  order as `allocated / required`. Keep allocations separate by item type or
  cube type/value. A zero requirement is not rendered as an ingredient. A
  missing inventory service is an explicit unavailable state, not a fabricated
  zero count.
- Refresh the visible panel immediately after a toggle and after inventory
  changes. If periodic refresh is required, use a small bounded cadence and
  stop it when the HUD/world is inactive.
- On load, retain unknown keys and show them as unavailable so a temporarily
  missing mod or changed recipe set does not erase the user's pins.

### Milestones and acceptance criteria

1. **Injection spike:** manually prove that the native plugin can attach an
   interactive HUD container and one pin action to one recipe surface; verify
   rebuild/rebind does not duplicate controls or lose handlers.
2. **Core slice:** pin recipes that share an item and cube/value cost, render
   grouped costs, and verify inventory is allocated in pin-list order: two
   copper wires fill the first recipe requiring two, while four fill both
   recipes. Check partial/zero/sufficient counts and the progress-bar cap.
3. **Surface adapters:** add and test self-crafting, manufacturing, and
   handbook controls independently. The manufacturing Help and Reminder
   actions must still work.
4. **Persistence and lifecycle:** verify pin order and counts survive
   closing/reopening the handbook, changing worlds, and restarting the game;
   verify unavailable recipes remain visible and removable, and malformed or
   unsupported-version files are not overwritten.
5. **Manual regression:** in a disposable single-player world, test duplicate
   outputs, duplicate ingredient costs, item and cube/value ingredients,
   inventory changes, UI scaling/resolution, panel input, world unload/reload,
   and repeated UI opens. Test host/client behavior separately before claiming
   multiplayer support.

The feature is acceptable when every surface toggles the same key, the HUD
updates without touching inventory, displayed counts match the chosen player
inventory source, injected handlers survive rebuilds without duplication, and
Help/Reminder behavior is unchanged. Runtime success must be confirmed by the
user; static analysis alone is not enough.

## Main implementation risk

The plugin loader is usable, but this mod extends three different recipe
presentations and the global HUD without a supported registration API. UI
Toolkit/NGUI injection is an internal, version-sensitive workaround. The
handbook's article-generation/rendering split and plugin load timing are the
largest unknowns. Keep the first implementation gated on the injection spike,
and recheck the assembly hash and target methods for every Phoenix update.

The HUD should be owned by the mod, not drawn through `HUDManager.OnGUI` unless
the spike shows that UI Toolkit attachment cannot work. The chosen attach point
must preserve stacking order, input, scaling, and visibility behavior, and
must recover when the built-in document tree is rebound.

## Next steps

1. Manually verify `Pin +1` stays visible and increments `x1` to `x2`; confirm
   the Unpin action decrements the count and removes the row at zero. Check the
   multiplied component totals and progress bar.
2. Pin two recipes that each require two copper wires. Verify two wires fill
   only the first recipe's bar, then four wires fill both bars. Repeat with a
   shared cube/value ingredient and confirm allocation is independent per
   ingredient type.
3. Verify Handbook Unpin decrements the same recipe and removes it at zero;
   check a Research Assembler machine page and another RecipeSet-backed
   machine-output page for one button pair per output; confirm a page without
   recipes has no added controls and that Handbook and Reminder still work.
   The user has confirmed placement on a multi-recipe material page and
   Simplified Experimental Pod; the latest log records a successful Pin
   callback.
4. Verify a short recipe list only takes its content height, a long list grows
   up to the HUD bottom and scrolls without overlap, and long output names
   ellipsize without covering the count label, which sits near the divider.
   Confirm the two headings are absent and the crafting controls remain
   correctly positioned after changing recipes and rebuilding the Toolkit.
   `Pin +1` should stay in place as pin state changes, with `Unpin All` at the
   far left; confirm it appears when any recipe is pinned, clears all pins,
   and disappears afterward.
5. Pin a manufacturing recipe, produce completed output, aim at the plant and
   press Q (the `Extract` action). Confirm the pin decreases only after the
   output reaches inventory, by the number of complete recipe yields
   collected.
6. If another crafter uses a different UI, identify that specific screen and
   add a dedicated adapter rather than assuming it shares this Toolkit.
7. For a recipe with `CraftedAmount` 9, verify one batch shows `x1 (9 total)`
   and two show `x2 (18 total)`. Confirm ingredient requirements still scale
   by batch count, and collecting nine outputs removes one pinned batch.

## First Workshop submission

Phoenix's localized Workshop message directs first-time submission to the
world-select screen. If the Workshop action instead shows the author
instructions, Phoenix is checking the local `MyAuthorIds.txt` allowlist. It
compares each line against the prefix before the first `.` in the mod's `Id`;
for `MaddoScientisto.PinnedRecipes`, that prefix is `MaddoScientisto`, not a
numeric Steam ID. The file belongs in the local Mods root, not in the mod's
Workshop payload. This flow is statically verified but has not been tested
end-to-end in-game.

The uploader also expects the preview separately from the versioned payload:
place the exact PNG filename `SteamPreview.png` in the mod root, outside the
`1` folder and not beside `mod.config`. The package layout is:

```text
mods/pinned-recipes/
  SteamPreview.png
  1/
    mod.config
    README.md
    plugin_MaddoScientisto.PinnedRecipes.dll
```

`UploadMod` passes this root-level PNG as the Workshop preview and uploads the
version folder's contents as the item content.

## Open questions and verification gaps

- Client-local persistence and unavailable-recipe presentation are
  implemented but still need in-game verification. The current prototype reads
  only normal player inventory (not suit or machine buffers).
- Do the measured mission-row bounds keep the card below the visible list
  across changes in mission count, UI scaling, and document rebuilds?
- Can pinned recipes be represented as real chapter missions without
  interfering with existing mission or chapter progression?
- The user has confirmed runtime loading, panel placement, inventory counts,
  and Handbook control placement on a multi-recipe material page. The latest
  log records a Pin callback without a mod exception. Machine-output Handbook
  controls, `Unpin All`, manual Unpin/decrement, automatic decrement after
  output collection, no-recipe pages, recipe controls on crafter screens that
  bypass the shared Toolkit, legacy Handbook support, multiplayer behavior,
  and save/restore persistence are not verified.

## Research sources

**Primary, installed artifact:** The installed Phoenix
`Assembly-CSharp.dll` was inspected with REA without loading or executing game
code. The current plugin/HUD observations and earlier recipe, inventory,
handbook, and manufacturing observations are static evidence only.

For multi-output recipe counts, REA confirmed `CraftData.CraftedAmount` is an
`Int32` field in the inspected Phoenix assembly (SHA-256
`b2082c43c0fe499dd3fa9839ffd91f9556fdacdab2362dbe4f680b22114abbdd`,
Evidence `ev_b6834958e590eb8c569f4ce4b7f3e55574e02a39a45a51c258a5882ff601f7bc`).
The displayed total is derived from that per-batch output yield; it does not
multiply ingredient costs by the output count.

REA's 2026-12-20 managed inspection confirms that `FortressCraftMod` derives
from `UnityEngine.MonoBehaviour`, and that `MissionManager` creates a
`UIDocument` on `Mission Status (Toolkit)`, binds its `mission-stack`, and
updates the rendered rows. The retained evidence is
`ev_aa3fd960f3c779d5cae45e7054bd173b1f42a6089b3f7c2bb1e8750f381820bc`; it
matches the assembly identity recorded above. These findings identify a
candidate visual insertion point but do not prove runtime layout or behavior.
The Handbook page-order and renderer findings were separately rechecked
against the same installed assembly (`ev_0b63dcfc2d578f0cf10583b7a6ec6b22f1005a97ee7cd5ad3e62e72111fa9c61`,
`ev_abb5917cf6bba3731b12e755826acd8689679c2287a9b933a61e903f508a0858`).
Both sources are static evidence; the user-tested placement and latest log
provide runtime evidence only for the tested multi-recipe page.

**Workspace references:** [FortressCraft: Phoenix Modding](./fortresscraft-phoenix-modding.md)
and [Storage Crates](./storage_crates.md) document the native plugin route and
its limits. The latter is a tested machine-window example, not proof that
global HUD or crafting UI injection works.

**Public context:** The [developer's Phoenix/Evolved discussion](https://steamcommunity.com/app/1038080/discussions/0/604152368068619836/)
describes modding infrastructure as laid for future expansion and notes that
not all planned features would be in the first Early Access version. This is
context, not a current API contract. Universal Modder reconnaissance
(`um scan`, its Unity Mono playbook, and `um kb search "FortressCraft
Phoenix"`) corroborated the managed-code route and found no Phoenix-specific
field note; the installed native `ModManager` remains the source of truth
rather than any generic loader suggestion. Public web research did not
establish a Phoenix-specific UI extension API: a
[GitHub repository search](https://github.com/search?q=%22FortressCraft%3A+Phoenix%22+mod&type=repositories)
for `"FortressCraft: Phoenix" mod` returned no repositories. The local
modding knowledge-base search also returned no FortressCraft Phoenix field
notes. The app-specific Workshop browse request redirected to Steam's general
Workshop page, and the Nexus Mods page could not be fetched (403), so neither
result is evidence that no mods exist. The workspace's [Storage Crates
analysis](./storage_crates.md) documents a local Phoenix Workshop example and
the native plugin conventions, but it does not demonstrate global HUD or
crafting-panel injection.

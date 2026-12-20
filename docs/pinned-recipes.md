# Pinned Recipes for FortressCraft: Phoenix

## Status

A buildable visual-only chapter-list prototype and versioned mod package now exist in
[`../mods/pinned-recipes`](../mods/pinned-recipes) and its sibling
[`../mods/pinned-recipes-plugin`](../mods/pinned-recipes-plugin). The plugin
shows one Logistics Hopper recipe preview; it does not yet pin recipes. The
user confirmed the bounds-based panel is visible and looks good in-game. The
current build adds local-player inventory counts and progress bars; their
accuracy and refresh behavior still need manual verification. The assistant
has not launched or controlled the game. The package is exposed through a
directory symlink named `MaddoScientisto.PinnedRecipes`; its files remain in
the workspace.

## Verdict

The recipe and inventory logic is feasible with Phoenix's native plugin
system. The installed build already has a UI Toolkit HUD surface and a modern
manufacturing recipe view, but the native mod API does not expose them as
extension points. The difficult part is adding buttons to three different
presentations and keeping them attached when those views rebuild.

The recommended route is a native `FortressCraftMod` plugin for the pin
service and HUD, plus narrowly scoped reflection-based UI injection and, only
if needed, managed method patches for the recipe buttons. Recipe resolution
and inventory counts are high-confidence; the UI work is unsupported and
version-sensitive. The handbook adapter is the highest-risk surface. Prove a
HUD panel and one toggle button in-game before implementing all adapters.

## Intended behavior

- Add a pin/unpin action beside the existing handbook/help action for a recipe
  in self-crafting, manufacturing-plant crafting, and handbook recipe details.
- Show pinned recipes in a HUD panel with their ingredients and current
  player-inventory counts, such as `owned / required for one craft`.
- Keep recipe identity separate from output identity. Store the recipe's
  `CraftData.Key`, so two recipes that produce the same item remain distinct.
- Treat pins and counts as UI state only. The panel must not craft, reserve, or
  move items, and should not count a plant's buffers as player inventory unless
  that is deliberately added as a separate source.

Whether pins persist across worlds or game restarts, whether suit inventory
counts, and how many recipes may be pinned are product decisions to settle
before implementation.

## Assembly evidence and compatibility

Rechecked 2026-12-20. The installed `Assembly-CSharp.dll` has SHA-256
`37f5110c95673b526180557b2681f750f15976623d5b699c086dbc54f64ff9fa` and MVID
`ea704dca-cc2c-479b-822a-9ab5e8868cb4`. REA inspected it statically; static
inspection does not prove runtime behavior. The plugin base and HUD attachment
details below were checked against this build. Recipe-surface and handbook
findings were recorded against an earlier assembly and must be rechecked
before those adapters are implemented. The current identity also differs from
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
the current bounds-based panel is visible and looks good.

The card previews recipe `hopperlog`: Logistics Hopper, with 2 Copper Bars and
2 Tin Bars. It looks up that exact recipe key in recipe set ID `Manufacturer`
(display name `Manufacturing Plant`). Static inspection showed
`CraftData.GetRecipeByName` compares `CraftedName`, not the recipe key.
`CraftData.LoadEntries` indexes the recipe collection by `RecipeSet.Id`, not
its display name; the previous two builds therefore failed to resolve the
preview recipe. The current build uses the set ID. Names, icon keys, and tints
come from Phoenix's `CraftData` helpers; icons use `ResearchIconAtlas.Resolve`,
the atlas path used by the handbook. An unavailable atlas logs a warning but
does not hide the card's text. The panel remains informational only: it does
not add a mission, alter chapter progress, or persist pins. The user has
verified that the panel is visible and looks good; the new inventory counts and
progress bars still need manual verification.

The project builds against the current Phoenix managed assemblies and writes
the plugin DLL into the versioned package. The set-ID correction build
succeeded with zero warnings and errors, and the DLL is exposed through the
existing local Mods directory symlink. The corrected recipe lookup, placement,
and preview have not yet been tested in-game.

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

- `CraftingPanelLabel` drives both `ShowSelfCrafting()` and
  `ShowManufacturingPlant()`. Its `ButtonClicked(string)` handler and current
  recipe-selection state are likely integration points for the legacy
  crafting panel.
- `CraftingPanelButtonScript.OnClick()` sends the clicked object's name to
  `CraftingPanelLabel.ButtonClicked`. `CraftPanel_DoHelp.OnPress()` opens
  crafting help. This suggests a legacy button can be positioned alongside
  the existing help action, but the prefab hierarchy, selected-recipe
  contract, and button lifecycle still need an in-game prototype.
- The manufacturing Toolkit path uses `ManufacturingToolkitSurface` and
  `ManufacturingPlantView`. Its recipe actions include `Help` and `Reminder`.
  The current `Reminder` callback adds a 300-second mission reminder; it is
  not persistent recipe pinning and should not be silently repurposed.
  Recipe rows retain their `ManufacturingRecipeDisplay` in `userData`, and
  the existing `handbook-action` is wired to `Help` for the selected recipe.
  Add a separate control beside it and resolve the selected `CraftData`; do
  not repurpose `Reminder`.
- Handbook recipe rendering goes through `HandbookManager.DisplayRecipe(CraftData, ...)`;
  `HandbookPanelScript` also has a Toolkit path. Its current recipe selection
  is represented by `mSelectedRecipes`, but the exact relationship between
  that list and each rendered recipe must be verified before wiring a button.
  `RenderToolkitArticle` rebuilds the article, while
  `HandbookArticleRenderer` exposes a `Handbook.LinkTarget` callback rather
  than a general action callback. Add a dedicated pin control after render or
  capture the recipe at article construction; do not encode pinning as a
  fake handbook navigation link.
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
  It displays `owned/required` for one craft; the bar fill is capped at 100%
  while the displayed owned count remains the actual total. An unavailable
  local inventory is shown as `N/A`, not as a fabricated zero.

## Implementation specification

### V1 behavior contract

- A recipe is pinned or unpinned from self-crafting, a manufacturing plant, or
  the handbook. The same recipe has the same state on all three surfaces.
- The HUD panel shows each pinned recipe's name/output icon and its ingredient
  rows, with `owned / required per craft` counts and a progress bar showing
  `min(owned / required, 1)`.
- Counts come from the local player's normal inventory only. They are
  informational; pinning does not reserve, move, or consume materials.
- Keep unavailable or newly locked recipe keys in the pinned list. Render a
  clear unavailable/locked state and allow the user to unpin them; never
  silently discard entries during resolution.
- Use a scrollable panel with no v1 pin-count cap. Preserve pin order.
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
7. **Persistence** — store only a schema version and ordered recipe keys in a
   client-local mod settings file under the game's user-data area. Write
   atomically and tolerate missing, unknown, or duplicate keys. Do not use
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
- For self-crafting, place a separate NGUI button beside the help control and
  route its callback to the selected recipe key, not to an output item ID.
  The legacy panel and fallback path need their own attach/detach handling.
- For the handbook, prototype the active Toolkit article first. Verify whether
  `mSelectedRecipes` identifies the recipes represented by the rendered
  article. If there is exactly one active recipe, add one button; if there are
  multiple recipe sections, add one button per recipe section rather than an
  ambiguous article-level toggle. Support the legacy handbook presentation
  only if it is active in the target game mode.
- The current Managed folder has no `Harmony` assembly. Do not add BepInEx or
  MelonLoader. If direct injection cannot provide stable lifecycle hooks, the
  first spike must verify that a narrowly scoped managed patch library can be
  loaded and patched by Phoenix's native plugin loader before it becomes a
  dependency. Avoid transpilers unless a postfix/prefix cannot satisfy the
  requirement.

### Data and rendering rules

Persist this conceptual shape, with the actual mod ID/path chosen during
implementation:

```json
{
  "schemaVersion": 1,
  "recipeKeys": [
    "AuthorOrGame.RecipeKey"
  ]
}
```

- Keep recipe keys in insertion order. Do not persist `CraftData` objects,
  localized names, numeric item/cube IDs, or inventory counts.
- Group duplicate costs before counting. For an item ingredient use the
  `CraftCost` item type; for a cube ingredient use cube type plus cube value.
- Render `owned / required` for one craft. A zero requirement is not rendered
  as an ingredient. A missing inventory service is an explicit unavailable
  state, not a fabricated zero count.
- Refresh the visible panel immediately after a toggle and after inventory
  changes. If periodic refresh is required, use a small bounded cadence and
  stop it when the HUD/world is inactive.
- On load, retain unknown keys and show them as unavailable so a temporarily
  missing mod or changed recipe set does not erase the user's pins.

### Milestones and acceptance criteria

1. **Injection spike:** manually prove that the native plugin can attach an
   interactive HUD container and one pin action to one recipe surface; verify
   rebuild/rebind does not duplicate controls or lose handlers.
2. **Core slice:** pin one recipe, render grouped item and cube/value costs,
   show accurate partial/zero/sufficient player-inventory counts, and verify
   the corresponding progress-bar fill and 100% cap.
3. **Surface adapters:** add and test self-crafting, manufacturing, and
   handbook controls independently. The manufacturing Help and Reminder
   actions must still work.
4. **Persistence and lifecycle:** verify pin order and recipe keys survive
   closing/reopening the handbook, changing worlds, and restarting the game;
   verify unavailable recipes remain removable.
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

1. Manually verify plugin loading, any security confirmation, the Logistics
   Hopper card's placement below the chapter mission rows, its item/component
   icons and labels, and reattachment after the mission UI rebuilds. Check the
   game log if the panel does not appear or is misplaced.
2. Confirm the recommended v1 defaults below before adding recipe behavior.
3. Recheck the installed assembly and the recipe/handbook paths before
   implementing the ordered pin service, resolver, inventory reader, and
   individual surface adapters.
4. Add client-local persistence and unavailable-recipe handling; test only
   through the user's manual game run.

## Open questions and verification gaps

- **Recommended defaults, pending user confirmation:** client-local
  persistence; player inventory only (exclude suit and machine buffers);
  unlimited pins in a scroll view; preserve locked/missing pins as
  unavailable; client-only state in multiplayer.
- Does the active handbook article's `mSelectedRecipes` list identify exactly
  the recipe sections that need individual pin buttons?
- Do the measured mission-row bounds keep the card below the visible list
  across changes in mission count, UI scaling, and document rebuilds?
- Can pinned recipes be represented as real chapter missions without
  interfering with existing mission or chapter progression?
- Do all targeted game modes use the modern handbook, or must the legacy
  NGUI handbook also be supported?
- Runtime plugin loading, security confirmation, the bounds-based mission-list
  placement, corrected recipe lookup, recipe icons, mission UI rebuild
  recovery, multiplayer behavior, and persistence have not been verified for
  the current build. The latest log confirms plugin registration for the
  previous build; the user must perform the in-game checks after updating.

## Research sources

**Primary, installed artifact:** The installed Phoenix
`Assembly-CSharp.dll` was inspected with REA without loading or executing game
code. The current plugin/HUD observations and earlier recipe, inventory,
handbook, and manufacturing observations are static evidence only.

REA's 2026-12-20 managed inspection confirms that `FortressCraftMod` derives
from `UnityEngine.MonoBehaviour`, and that `MissionManager` creates a
`UIDocument` on `Mission Status (Toolkit)`, binds its `mission-stack`, and
updates the rendered rows. The retained evidence is
`ev_aa3fd960f3c779d5cae45e7054bd173b1f42a6089b3f7c2bb1e8750f381820bc`; it
matches the assembly identity recorded above. These findings identify a
candidate visual insertion point but do not prove runtime layout or behavior.
Older recipe-surface and handbook findings came from earlier assemblies; recheck those paths before implementing their controls.

Correction: The older evidence IDs in the preceding sentence do not match the
current assembly identity; only `ev_9d2a277f24c6120585b3ebf773d633c2af928dae54a371edef67cd70456bac52`
does. Recheck recipe and handbook paths before implementing their controls.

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

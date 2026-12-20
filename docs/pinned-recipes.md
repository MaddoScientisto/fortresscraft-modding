# Pinned Recipes for FortressCraft: Phoenix

## Status

Feasibility analysis and implementation specification. No package or plugin
has been created, and this feature has not been tested in-game. The game was
not launched or controlled.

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

## Evidence from the installed build

Checked 2026-12-19. The installed game is Unity Mono (`6000.2.7f2`). The
current `Assembly-CSharp.dll` has SHA-256
`3c6b5408b155355d2dfa8dc4633751cfbc52802f9bf508d9f266eeba3473e1d9` and MVID
`533e0da8-4945-4e3f-ab3b-1446a6715603`. REA inspected this assembly statically;
static inspection does not prove runtime behavior. This assembly identity
differs from the one recorded in the [general Phoenix modding guide](./fortresscraft-phoenix-modding.md),
so implementation work must keep rechecking the installed build.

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
- The HUD is not absent: `HudTopBarSurface` owns a `UIDocument`,
  `PanelSettings`, and `HudTopBarView`. `HudTopBarView.SetGlobalVisible`
  controls the built-in view, and `HudTopBarSurface.RebindIfNeeded` detects
  document-tree rebinding. A mod-owned child or sibling can therefore reuse
  the UI Toolkit layer, but there is no native HUD registration API. Injection
  must account for visibility, pickability, and tree replacement.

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
- Phoenix's manufacturing recipe display also computes `Owned` and
  `AffordableBatches`; ingredient counts use player inventory and exclude suit
  inventory. The v1 recommendation is to match that behavior and show player
  inventory only. Do not include suit contents, machine buffers, or machine
  output in the same count without a separate product decision.
- Combine duplicate cost entries for the same item or cube/value before
  calculating the displayed required amount. Resolve stored keys back to the
  current world's recipe data when opening the panel; do not persist
  build-specific numeric item or cube IDs.

## Implementation specification

### V1 behavior contract

- A recipe is pinned or unpinned from self-crafting, a manufacturing plant, or
  the handbook. The same recipe has the same state on all three surfaces.
- The HUD panel shows each pinned recipe's name/output icon and its ingredient
  rows, with `owned / required per craft` counts.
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
- For the HUD, locate the existing HUD `UIDocument`/root, attach a uniquely
  named container, and re-check the root after `RebindIfNeeded`. The top-level
  document is preferable to the `HudTopBarView.Root` preview node because the
  built-in view has its own global-visibility behavior. If the HUD is created
  before the plugin loads, discovery of the already-existing document must
  work; do not rely solely on patching its constructor.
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
   and show accurate partial/zero/sufficient player-inventory counts.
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

## Proposed implementation sequence

1. Confirm the recommended v1 defaults below, then recheck the installed
   assembly identity before coding.
2. Build the injection spike using the workspace's native plugin pattern;
   confirm plugin load and any security prompt manually.
3. Implement the ordered pin service, recipe resolver, inventory reader, and
   HUD before adding the three separate recipe adapters.
4. Add and verify each recipe surface independently, starting with the
   manufacturing Toolkit action and then the legacy self-crafting panel.
5. Prototype handbook recipe association before implementing its control.
6. Add client-local persistence and unavailable-recipe handling; test only
   through the user's manual game run.

## Open questions and verification gaps

- **Recommended defaults, pending user confirmation:** client-local
  persistence; player inventory only (exclude suit and machine buffers);
  unlimited pins in a scroll view; preserve locked/missing pins as
  unavailable; client-only state in multiplayer.
- Does the active handbook article's `mSelectedRecipes` list identify exactly
  the recipe sections that need individual pin buttons?
- Can direct injection attach to an already-created HUD document and recover
  across `RebindIfNeeded` without introducing a patching dependency?
- Do all targeted game modes use the modern handbook, or must the legacy
  NGUI handbook also be supported?
- Runtime plugin loading, security confirmation, injected controls, HUD
  interaction, multiplayer behavior, and persistence have not been tested for
  this mod. The user must perform the in-game checks.

## Research sources

**Primary, installed artifact:** The current Phoenix
`Assembly-CSharp.dll` was inspected with REA without loading or executing the
game code. The recipe, inventory, plugin-registration, handbook, manufacturing,
and HUD findings above are static evidence only.

REA's current-build inspection specifically confirms the
`HudTopBarSurface`/`HudTopBarView` document lifecycle, the handbook's
`DisplayRecipe`/`RenderToolkitArticle`/`FollowToolkit` path, and the presence
of `HandbookPanelScript.mSelectedRecipes`. These facts identify candidate
injection points; they do not prove that controls can be added safely at
runtime. The retained REA managed-member evidence is `ev_fd85b8c7bd4ab095557906fc24badc783d5477326fcd33d581c7a47b061ef8cc` for HUD types and `ev_fff22e1f6d65370bfa8be6588a349769833511c6587487749613258795e0b974` for handbook types; both refer to the assembly identity recorded above.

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

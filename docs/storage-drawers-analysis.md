# Storage Drawers for FortressCraft: Phoenix

## Recommendation

This is feasible as a code-backed mod, but it is not just a recolored hopper.
Phoenix already has general and ore-oriented hopper variants; the distinctive
features here are a large per-drawer capacity, a strict one-item-type lock,
and a later research gate for ore drawers. Those rules need to cover every
player and automation path that can insert items.

Prototype one terrain drawer and one ore drawer using separate
author-prefixed mod keys. Reuse Phoenix's existing research requirements for
the recipes. Treat the all-unlocked option as a separate milestone until a
supported settings UI and persistence route are verified. Assume that option
is world-local so it cannot silently change progression in other worlds.

## What Phoenix already has

Static inspection used the installed Phoenix `Assembly-CSharp.dll` (SHA-256
`add39ad16698e9b2002c37737ede69b0478c8c852e08f9bac4264b93ccade049`, MVID
`09af20cc-aa55-4f4f-a357-0da5812d2a4f`). The stock `StorageHopper` terrain
entry contains several values, including `StorageHopper` and
`OreStorageHopper`. The shipped data describes the standard hopper as holding
100 resources and the ore hopper as holding 32, primarily for ore transfer.
The ore-hopper description does not establish that it rejects non-ore items.

The stock recipe progression is not the same as the requested drawer
progression:

| Stock item | Recipe tier and research | Shipped description |
|---|---|---|
| `OreStorageHopper` | Tier 2, `BasicMiningLogistics` | 32 resources; designed primarily for ore transfer |
| `StorageHopper` | Tier 3, `T4 assist machines` | 100 resources; largest single-block hopper |

The `StorageHopperUpcrafter` later turns ore hoppers into standard hoppers.
These values and descriptions are evidence about the existing system, not a
recommendation to copy its recipe order. The drawer mod should clearly
differentiate its high-capacity, single-type behavior from both stock variants.

The storage entity has public `maStorage` (`ushort[]`), `maItemInventory`
(`ItemBase[]`), and capacity counters including `mnMaxStorage`. The base
`ItemBase` type contains `mType` and `mnItemID`, but no count field; do not
assume a drawer can store an arbitrarily large quantity as one stack. Confirm
the item subtype and the hopper's count/serialization behavior before choosing
a cap.

The hopper's `mPermissions` field is an `eHopperPermissions` value. That is
not evidence of a whitelist for one item type. The requested type lock needs
its own explicit identity rule; distinguish block items from ores using a
verified item catalogue or explicit allowlist rather than assuming every
terrain entry's ore metadata forms a complete runtime classification.

## Feasibility and implementation constraints

### Entity and inventory behavior

Adding `TerrainData.xml` and recipe entries is sufficient for the data-defined
block and crafting recipe, but a new mod terrain key is not automatically
bound to Phoenix's built-in `StorageHopper` entity. The general
[Phoenix modding guide](./fortresscraft-phoenix-modding.md) documents the
native plugin registration path. A candidate is a custom `StorageHopper`
subclass/adapter, tagged as a generic mod entity as needed, similar in
principle to the working [Storage Crate adapter](../mods/storage-crates-plugin/ModStorageCrate.cs).
That constructor, save/load, and entity-type behavior must be verified for a
hopper; the crate implementation is not proof that the hopper path works.

Phoenix exposes a public, non-virtual `StorageHopper.StoreItem(ItemBase)`.
Its storage-interface methods include public virtual `TryInsert` and
`TryDeliverItem`. This makes interface-level filtering a candidate for
automated transfers, but a subclass cannot rely on overriding `StoreItem` to
intercept base callers. The built-in `StorageHopperWindowNew` also has manual
`StoreItems` and `TakeItems` methods that accept a `StorageHopper`. Audit and
test those interactions as well as conveyors and machine/storage interfaces;
otherwise an item of a second type may bypass the lock.

The built-in `StorageHopperWindowNew` checks for a `StorageHopper` entity, so a
compatible subclass may be able to reuse it. Keeping that exact built-in
window is attractive because Phoenix's modern Machine Toolkit supports an
exact built-in window allowlist; a custom window is not automatically eligible.
However, the stock window does not by itself provide drawer-specific
single-type selection or a large-capacity readout. A custom Toolkit UI path is
version-sensitive and is not part of the documented native UI registration
API.

High capacity also affects persistence and networking. `StorageHopper` has
explicit `Read` and `Write` methods and network-facing inventory operations.
Do not change only a displayed counter or array length: verify the actual
storage representation, save/load versioning, network updates, extraction,
and deletion behavior. Keep all transfers server-authoritative in multiplayer.

### Research and the all-unlocked option

Phoenix's supported recipe XML includes `ResearchRequirements`, and the
existing research names can gate new recipes. This supports an early
terrain-only recipe and an ore-capable recipe gated by a later existing
research node. Phoenix's native mod XML path does not add new research
definitions, so use an existing node and verify it in the target world's
research tree.

The inspected `ModConfiguration` is mod metadata (ID, name, description,
version, and Workshop fields), not a per-mod settings object. No native
plugin-options page was established by this inspection. The all-unlocked
toggle therefore needs a separately verified settings UI and a persistence
decision. It may also need to be read before recipes are loaded; do not assume
the recipe loader can dynamically remove research requirements after startup.
If the options-menu route is not available, ship the research-gated recipes
first rather than silently treating a manifest field as a user preference.

### Recolored appearance

A custom `BlockPreview` icon can provide a colored inventory icon, but it does
not recolor the in-world hopper model. Verify whether Phoenix's supported
terrain texture path can achieve the desired appearance. Otherwise, use
mod-authored model/material assets through the plugin route described in the
guide; do not redistribute extracted game assets.

## Suggested MVP

1. Define what counts as a terrain item versus an ore item, and whether a
   drawer locks to its first inserted item or selects its type through UI.
   Decide whether an emptied drawer stays locked or resets.
2. Add two unique terrain keys and recipes: an early terrain-only drawer and a
   later ore-capable drawer. Use existing research requirements; do not add
   numeric IDs or assume a new research XML file is loaded.
3. Implement the drawer's type identity and fixed capacity in a plugin entity.
   Reject mismatched items through every insertion path, including manual
   interaction and automation.
4. Reuse the built-in hopper window only if it displays and transfers drawer
   contents correctly. Otherwise, prototype the custom UI route separately.
5. Add the world-local all-unlocked option only after its UI, load timing, and
   save behavior are demonstrated.

## Open questions

- What exact cap should each drawer have, and should it be a resource count or
  a number of stored item records?
- Does “terrain” include crafted blocks, ores, or only a selected allowlist?
- Does the first inserted item lock the drawer, and can an empty drawer be
  reset to another type?
- Should the cheat option be per world or global? This analysis recommends
  per-world.
- Does the stock hopper's ore variant filter item types, or only provide a
  smaller capacity and transfer profile?
- Can the custom hopper entity retain the built-in modern window and save/load
  behavior on this build?

## Manual verification plan

No game was launched for this analysis. In a disposable single-player world,
then a server/client world if multiplayer is in scope:

1. Confirm that each recipe appears only at its intended research stage, and
   that the all-unlocked option exposes both recipes from the start.
2. Insert the allowed type, then attempt to insert a second terrain type, an
   ore, and a non-terrain item through the UI, conveyors, and relevant
   automated interfaces. Confirm rejected items are not consumed.
3. Fill to the chosen capacity, check the displayed count, withdraw partial
   and full contents, and verify no items are duplicated or lost.
4. Save/reload, unload/reload the containing segment, empty and relock a
   drawer, and remove a nonempty drawer. Check the current `Player.log` for
   errors and verify inventory recovery.
5. Verify existing Phoenix hoppers retain their original recipes and behavior.

## Evidence and limits

- Primary local evidence: Phoenix `Default\Data\TerrainData.xml`,
  `Default\Data\ManufacturerRecipes.xml`, and the installed
  `Assembly-CSharp.dll`; inspected statically only.
- REA managed-member evidence for `StorageHopper`,
  `StorageHopperWindowNew`, and `StorageHopperWindow`: `ev_267532a56af57fb0ddaf90e39779635c239de1f832872abaa9488ad97ef812ec`.
  Field and method detail views include `ev_271cfbc06e4384ab7a3cc99bbf34bff3ac4bfd2b6a3f27cdb2b7c0f70dcbeb8d`,
  `ev_24f85e440930e5c9911c981033229c6d915befd26d51932d251e1dfcbd1b3cdd`,
  and `ev_92cf95258384008c5f16c1a6b65acfd5e46c52fa018b71725e079ce0f9d0faaa`.
- `StorageHopperWindowNew.SpawnWindow` accepts a `SegmentEntity` and checks
  for `StorageHopper`; its `StoreItems` and `TakeItems` methods accept a
  `StorageHopper`. Static signatures do not prove a modded subclass works at
  runtime.
- REA inspection of `ItemBase` found its base fields to be `mType` and
  `mnItemID`; this does not rule out additional state on derived item types.
- No in-game behavior, settings UI, custom appearance, or multiplayer
  behavior has been verified.

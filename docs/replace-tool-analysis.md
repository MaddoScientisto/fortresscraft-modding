# Construction-Paste Replace Tool

**Status:** The latest user-run `Player.log` confirms `PrimaryTool` reaches
`ReplaceArea`, but every attempt was rejected by the source eligibility gate.
The old gate required `MaterialCategories.Decoration`, which was narrower than
the requested Build-Gun-deletable terrain scope; the log does not record the
selected cube type/value, so the exact prior rejection branch is unconfirmed.
The source gate now follows Phoenix's deletion permission and explicit
resource/entity/machine exclusions. Area-size and exact-match preview-count
logs were added to diagnose the reported 1x1 preview. Release build and a new
manual test are pending.

## Goal and scope

Add a focused terrain replacement tool inspired by Building Gadgets 2's
Replace Gadget. This is not a full port of its other gadgets, modes, anchors,
undo system, energy system, or Minecraft-specific behavior.

The crafted Replace Tool is an inventory ownership key, not a held weapon.
While the tool is in the player's ordinary inventory, F8 enters or exits a
plugin-managed mode. Entering mode requests Phoenix's handheld scanner and
displays the replacement controls on a clone of its model. The clone is
intended to preserve the scanner silhouette while replacing its screen text;
correct visibility and orientation still need the user's in-game check.

The current recipe is one Tin Bar. Phoenix has no mod-extensible weapon enum,
so the replacement mode is not registered as a native weapon. F8 is a fixed
hotkey confirmed absent from the inspected Phoenix default input catalogue;
it is not an entry in Phoenix's configurable control menu.

## Controls

| Phoenix logical action | Mode behavior |
| --- | --- |
| F8 | Enter/exit while the Replace Tool is in inventory; restore the previous native tool on exit |
| `PrimaryTool` | Replace the eligible area, or choose the highlighted cosmetic while the picker is open |
| Mouse wheel | Cycle 1x1 -> 3x3 -> 5x5 -> 1x1; scroll the cosmetic list while the picker is open |
| `Pick` | Cycle area size for controller use, or browse picker options while the picker is open |
| `SecondaryTool` | Open the cosmetic picker, or close it while open |
| Click a cosmetic | Select it and close the picker |
| Escape / Close button | Close the picker |

The mouse/controller actions use Phoenix's logical `PhoenixInput` controls
rather than raw mouse-button indices, so the active bindings and inversion
setting are used. The mouse wheel is direct mouse input; F8 is fixed-keyboard
input.

While the picker is closed, the preview outlines the exact eligible,
matching-type-and-value cells that the replacement action would target.
Ineligible or protected neighbors are omitted. The preview is hidden for an
invalid target and while the picker is open; it does not indicate whether the
inventory has enough Construction Paste for the operation.

## Replacement behavior

- The center is the currently aimed terrain cell. 3x3 and 5x5 are centered on
  it and lie parallel to the selected face; the hit face must resolve to one
  adjacent voxel.
- A center block must be terrain that Phoenix's `CanIDelete` permits deleting.
  The source category need not be `Decoration`. Resources, entity-backed
  terrain, multiblock machines, protected cells, and blocks Phoenix does not
  permit deleting are rejected. Neighbors that do not match the center's exact
  type and value, are protected, or are unavailable are skipped.
- The destination must pass Phoenix's build-permission check. The picker
  contains visible, non-entity, non-resource, non-machine `Decoration`
  terrain with a field-craftable placement recipe whose positive costs are
  Construction Paste only. The picker is alphabetized and uses
  `ResearchIconAtlas` images where an icon entry is available; names remain
  available when the atlas cannot be loaded.
- Before modifying anything, the plugin preflights the selected recipe's
  total cost for the eligible cells. An insufficient inventory aborts the
  whole area. Each successfully started cell then consumes one placement
  recipe through `CraftingManager.AttemptToCraft`.
- After the destination is observed at a cell, the plugin resolves and
  delivers Phoenix's break yield rather than returning the removed terrain
  cube. `TerrainData.GetCubeDropType` resolves `TypeDroppedOnDig`,
  `ItemDroppedOnDig`, and `QuantityDroppedOnDig`; if it yields no stack, the
  plugin mirrors the Build Gun's one-Construction-Paste Decoration drop and
  its `GenericPipe` self-drop with the value reduced modulo four. The full
  yield is added to inventory only when `GetReceiveCapacity` says it fits;
  otherwise the complete stack is dropped at the cell. A source with no
  Phoenix break yield returns nothing. A destination that cannot be confirmed
  within ten seconds receives no yield. If a later per-cell charge
  unexpectedly fails after a cell was dug, restoration of the original cell
  is queued and reported; earlier cells in the area may already have been
  applied.

## Alternative design: powered replacement machine

An alternative to the handheld tool is a placeable machine installed on a
surface. The player opens its UI, selects a replacement cosmetic, and loads
Construction Paste into the machine. Once powered, it gradually replaces
eligible blocks on that surface, operating over time like Work Floor
excavators and similar terrain-working machines.

### Feasibility assessment

Static inspection of the installed Phoenix 1.03c assembly and data shows a
viable native-plugin route:

- **Entity registration:** A mod terrain key can be bound to a plugin-created
  entity through `RegisterEntityHandler` and
  `FortressCraftMod.CreateSegmentEntity`. The new entity can derive from
  `MachineEntity`, as the workspace's Storage Crates and Icon Signs examples
  do. The mod terrain must be marked as entity-backed; its XML `ObjectName`
  alone does not create the entity.
- **Power:** `PowerConsumerInterface` is the game's generic power contract.
  `CentralPowerHub.TransferPowerToAdjacentItem` looks up adjacent entities
  through `Segment.SearchEntity` and tests that interface before calling
  `WantsPowerFromEntity`, checking capacity/rate, and calling `DeliverPower`.
  It does not use a hard-coded list of built-in consumer types. A registered
  mod entity implementing this interface is therefore statically compatible
  with the observed delivery path. The actual connection and delivery still
  require an in-game test.
- **Incremental terrain work:** `WorkFloorExcavator` implements the same
  power interface, schedules `LowFrequencyUpdate`, and separates its
  server-side cut work from Unity-thread visuals. Its cut path validates the
  expected terrain state, calls `Segment.TryTransitionCube`, and debits power
  only when the transition succeeds. This is a strong precedent for a
  server-authoritative, gradual replacement loop, not proof that its ore or
  eligibility rules are suitable for this machine.
- **Paste transfer:** `PlayerInventory.AttemptToRemove(ushort, ushort, int)`
  provides a count-checked way for a UI action to transfer Construction Paste
  out of the player's inventory. The machine still needs its own serialized
  paste balance and output storage; no general-purpose mod machine inventory
  is supplied by the registration API.
- **UI:** `RegisterEntityUI` accepts a `BaseMachineWindow`, but Phoenix's
  current Toolkit presentation does not expose a native registration API for
  arbitrary mod buttons/actions. The existing Icon Signs UI uses
  plugin-side Toolkit overlay injection as a workaround. Reusing that route
  for selection, paste transfer, and status is possible but version-sensitive
  and needs pointer/input testing.
- **Persistence:** Do not copy `WorkFloorExcavator.ShouldSave()` as a
  persistence precedent: it returns `false` in this build. The replacer must
  opt into saving and serialize its selected block, paste balance, output,
  work orientation, and scan progress.

**Verdict:** The entity, generic power-consumer contract, and incremental
terrain-transition pattern are statically supported. A powered-machine slice
is feasible in a plugin, with Toolkit UI injection the main compatibility
risk. No machine implementation or runtime test exists yet; neither power
delivery nor UI behavior should be described as runtime-verified.

Evidence comes from the installed
`FortressCraftPhoenix_Data\Managed\Assembly-CSharp.dll`
(`CentralPowerHub`, `WorkFloorExcavator`, `PlayerInventory`, and
`PowerConsumerInterface`) and the shipped `Default\Data\TerrainData.xml` and
`Default\Data\ManufacturerRecipes.xml`. No game files or decompiled output
are included in the workspace.

### Proposed MVP specification

These are bounded defaults for a first machine slice, not user-confirmed
balance decisions:

1. **Placement and work area:** Add one craftable, entity-backed machine that
   sits against a surface. It processes a fixed 5x5 patch on its forward work
   face, oriented by the machine's placement face. It does not search an
   unbounded connected surface or alter blocks outside that patch.
2. **Configuration:** The machine UI selects one destination from the same
   filtered, paste-only cosmetic catalog as the handheld tool. It shows the
   selected block, eligible-cell count, scan progress, stored paste, power
   state, and any pause reason. A world preview is optional for the first
   slice; the UI must at least show the bounded area and progress clearly.
3. **Source eligibility:** On each one-pass scan, replace any eligible
   `Decoration` terrain cell in the patch, rather than requiring an aimed
   center block as the handheld tool does. Skip air, cells already equal to
   the destination, ore, entity-backed or machine terrain, protected cells,
   unavailable segments, and anything rejected by the current Build-Gun
   deletion policy. This means the small fixed area—not an implicit
   source-block filter—bounds the operation.
4. **Paste and power:** The UI's **Insert Paste** action transfers available
   Construction Paste up to the machine buffer's free capacity, removing the
   exact count from the player's inventory only when the transfer can
   complete. Each successful cell consumes the selected destination's
   placement-recipe paste cost and a fixed machine power cost. Determine the
   initial buffer capacity, power cost, and work interval during balancing;
   do not assume one universal Build-Gun charge or copy a Work Floor tier's
   settings.
5. **Work loop:** Once configured and supplied with paste and power, the
   machine starts automatically. A server-side low-frequency update processes
   cells in deterministic row order, one cell per work interval. Skip
   ineligible cells without charge. For an eligible cell, verify the source
   state and protection again, confirm sufficient paste and buffered power,
   reserve room for its output, perform the expected-state terrain transition,
   and charge paste/power only after the transition succeeds.
6. **Removed blocks:** Store each removed terrain type/value in the machine's
   output inventory for the player to withdraw. If output has no room, pause
   before changing another cell; do not silently delete the old block or
   scatter unattended drops around the machine.
7. **Pause and completion:** No power, insufficient paste, full output, an
   unloaded work segment, or an invalid destination pauses work and reports a
   specific status. A blocked/ineligible cell is skipped so it cannot stall
   the scan. After all 25 cells have been checked, report completion and wait
   for the player to reconfigure or restart the one-pass job.
8. **Authority and saves:** Terrain changes and resource accounting run on
   the server. Persist the machine configuration, input balance, output
   contents, orientation, scan index, and job state; synchronize changed
   status to the open UI. Any multiplayer behavior needs its own client/server
   test.

The primary unresolved product choices are the proposed 5x5 geometry versus
another surface size, whether a later version needs a source-block filter,
and the paste-buffer capacity, power cost, and work interval. Confirm those
before balancing or broadening the machine beyond this MVP.

### Manual verification plan

In a disposable world, place the machine against a small test surface and
verify: the forward face and all 25 target coordinates; power-network
connection and visible charge; UI cursor and destination selection; paste
transfer without item loss or duplication; automatic one-cell-at-a-time
progress; exact recipe and power costs; returned type/value in output; and
pause/resume for no power, no paste, full output, protected cells, ore, and
machines. Save/reload mid-job and confirm selection, balances, outputs, and
scan position persist. Inspect the current Phoenix `Player.log` for entity,
power, UI, terrain, and inventory errors. These checks are outstanding until
the user performs them; static assembly evidence is not a substitute.

## Phoenix behavior and feasibility evidence

The inspected installation is FortressCraft: Phoenix 1.03c. Static
inspection used its current `Assembly-CSharp.dll` (SHA-256
`b3eff0cff3e6132d3af68f25abab2636daea265e7150fc1db5bf1a2f49f04463`,
MVID `1f50d8de-a9f8-43bd-a3ff-2644082f0576`). Metadata and CIL establish the
following contracts, but do not prove runtime success:

- `WeaponSelectScript.SetNextWeapon(eWeaponType)` is public static, and the
  native enum has `eHandheldScanner` but cannot be extended by this mod. The
  scanner model is available through `WeaponSelectScript.HandheldScanner`.
- `PlayerInventory.GetItemCount(int)` can gate mode entry on possession of
  the Replace Tool. `PhoenixInput.GetButtonDown` exposes the logical tool
  actions used above.
- `BuildPermissionScript.CanIDelete(ushort,ushort)` is the Phoenix deletion
  permission check. Its inspected CIL checks special block/value cases and
  `TerrainData.GetHardness`; it does not require
  `MaterialCategories.Decoration`. The mod uses it in addition to excluding
  resources, entity-backed terrain, and multiblock machines.
- `UIRules.ShowCursor` is a supported Phoenix UI rule. The picker adds it with
  its other input restrictions and removes the rules when it closes; Phoenix's
  UI manager then controls Unity cursor visibility and lock state.
- `PlayerBuilder.BuildImmediate(long,long,long,ushort,ushort)` queues the
  destination terrain at a world coordinate. The helper
  `TryDigExpectedBlock(Segment,long,long,long,ushort)` is non-public, and
  `IsBuildActionProtectedByBase(long,long,long)` is private; the plugin finds
  and invokes these exact Phoenix 1.03c methods through reflection. A missing
  signature stops plugin initialization rather than silently bypassing the
  check.
- The area-wide `CraftingManager.CheckInventoryResources(CraftData,
  PlayerInventory,int)` helper is non-public and is also invoked by its exact
  signature. Individual successful replacements use public
  `CraftingManager.AttemptToCraft(CraftData)`.
- Terrain definitions and recipes are read from Phoenix's loaded
  `TerrainData` and `CraftingManager`; IDs are runtime-assigned, not copied
  from FortressCraft Evolved.

The Build Gun does not have a universal paste charge per placed block:
`BuildPermissionScript.CanIBuild` consumes a matching inventory block when
available; otherwise it crafts the selected block using its placement
recipe. For this mod, eligible picker recipes are paste-only, and replacement
always charges that recipe per changed cell even if the player already has a
matching destination block item.

In the inspected Phoenix 1.03c `PlayerBuilder.BuildOrDelete` path,
`BuildPermissionScript.ShouldDropBlock` gates yields, an eligible
`Decoration` drops one Construction Paste, and `GenericPipe` drops itself
with its value reduced modulo four. The shipped `TerrainData.GetCubeDropType`
helper returns an `ItemBase` and resolves the entry/value `TypeDroppedOnDig`,
`ItemDroppedOnDig`, and `QuantityDroppedOnDig` fields. The Replace Tool uses
that helper and mirrors the Build Gun's special cases when no positive
configured yield is returned; it never returns the replaced cube wholesale.

The result is checked against `PlayerInventory.GetReceiveCapacity`. When the
complete stack does not fit, it is sent through the generic
`ItemManager.instance.DropItem(ItemBase, ...)` path at the replaced cell.
This avoids attempting to insert a stack that cannot fit and then duplicating
it with a world drop if inventory insertion partially succeeds.

The handheld scanner's display is not `ResearchScanningView`. The runtime
clones Phoenix's built-in handheld scanner, disables the clone's behaviors,
hides the original while replacement mode is active, and tries to attach
replacement text to a child named `Scanner Text` or a screen-named child.
Whether this is visible and correctly oriented has not been proven in-game.

Construction Paste is a terrain cube, not an `ItemEntry`. Resolve its
`TerrainDataEntry.CubeType` and default value after the terrain catalog is
available, then count it with
`PlayerInventory.GetCubeTypeCountValue(ushort, ushort)`. Looking it up through
`ItemEntry.GetIDFromKey` returns no item ID and must not block plugin
registration.

The picker uses a Unity UI Toolkit overlay on the `Mission Status (Toolkit)`
document. Icon Signs' atlas lookup informed the icon rendering, but its picker
is coupled to sign-machine state and is not a reusable block viewer. A common
library is intentionally deferred until both mods have a verified generic
consumer.

## Reference algorithm

Building Gadgets 2's
[`GadgetExchanger`](https://github.com/Direwolf20-MC/BuildingGadgets2/blob/main/src/main/java/com/direwolf20/buildinggadgets2/common/items/GadgetExchanger.java)
and
[`BaseMode`](https://github.com/Direwolf20-MC/BuildingGadgets2/blob/main/src/main/java/com/direwolf20/buildinggadgets2/util/modes/BaseMode.java)
inform the face-oriented targeting and exact-state matching. Its
[`BuildingUtils.exchange`](https://github.com/Direwolf20-MC/BuildingGadgets2/blob/main/src/main/java/com/direwolf20/buildinggadgets2/util/BuildingUtils.java)
informs the collect, filter, validate, apply, and account sequence. No source
was copied; the reference repository identifies its license as MIT.

## Additional handheld-tool modes: feasibility analysis

These are possible modes for the existing F8 handheld tool, not proposals for
the separate powered machine above. This is a static design assessment based
on Phoenix 1.03c and the upstream Building Gadgets 2 source inspected on
2026-12-24; none of these modes is implemented or runtime-verified.

| Feature | Phoenix terrain-only feasibility | Machine/entity feasibility |
| --- | --- | --- |
| Connected demolition | High for a bounded, face-adjacent terrain component using the current delete checks | Medium/low until a specific machine's delete, inventory, and connection teardown paths are verified |
| Copy and paste | Medium; coordinate snapshots and queued placement are available, but durable blueprint storage and whole-plan material accounting need work | Low for a first version; entity state, inventories, orientation, and network links are not covered by a terrain type/value snapshot |
| Geometric building | High for bounded shapes made from one eligible cosmetic; candidate generation and preview are straightforward | Medium/low until machine placement, orientation, and entity setup are handled through verified native paths |

### Reference behavior in Building Gadgets 2

Building Gadgets 2 separates gadget actions from mode-specific coordinate
generation. Its [building gadget](https://github.com/Direwolf20-MC/BuildingGadgets2/blob/main/src/main/java/com/direwolf20/buildinggadgets2/common/items/GadgetBuilding.java)
asks the active mode for candidate positions, while
[BaseMode](https://github.com/Direwolf20-MC/BuildingGadgets2/blob/main/src/main/java/com/direwolf20/buildinggadgets2/util/modes/BaseMode.java)
provides shared placement validation and optional connected filtering.
Examples include [Grid](https://github.com/Direwolf20-MC/BuildingGadgets2/blob/main/src/main/java/com/direwolf20/buildinggadgets2/util/modes/Grid.java),
[HorizontalWall](https://github.com/Direwolf20-MC/BuildingGadgets2/blob/main/src/main/java/com/direwolf20/buildinggadgets2/util/modes/HorizontalWall.java),
[VerticalColumn](https://github.com/Direwolf20-MC/BuildingGadgets2/blob/main/src/main/java/com/direwolf20/buildinggadgets2/util/modes/VerticalColumn.java),
[Stairs](https://github.com/Direwolf20-MC/BuildingGadgets2/blob/main/src/main/java/com/direwolf20/buildinggadgets2/util/modes/Stairs.java),
and [Surface](https://github.com/Direwolf20-MC/BuildingGadgets2/blob/main/src/main/java/com/direwolf20/buildinggadgets2/util/modes/Surface.java).
The common idea worth reusing is a deterministic coordinate plan that can
drive both preview and execution, not Minecraft's energy, registry, or world
mutation APIs.

The [destruction gadget](https://github.com/Direwolf20-MC/BuildingGadgets2/blob/main/src/main/java/com/direwolf20/buildinggadgets2/common/items/GadgetDestruction.java)
collects a bounded destruction area, orders its targets by distance, then
queues removals. Its
[area collector](https://github.com/Direwolf20-MC/BuildingGadgets2/blob/main/src/main/java/com/direwolf20/buildinggadgets2/util/GadgetUtils.java)
excludes block entities unless the user enables them. This is area
destruction, not a general traversal of linked machine networks.

For copy/paste, [GadgetCopyPaste](https://github.com/Direwolf20-MC/BuildingGadgets2/blob/main/src/main/java/com/direwolf20/buildinggadgets2/common/items/GadgetCopyPaste.java)
uses two selected corners, stores block states relative to the first corner,
and retrieves the snapshot by a gadget UUID from BG2 world data. Its
[Copy mode](https://github.com/Direwolf20-MC/BuildingGadgets2/blob/main/src/main/java/com/direwolf20/buildinggadgets2/util/modes/Copy.java)
preserves the volume, representing invalid cells as air. BG2's storage and
serialization are not Phoenix APIs and must not be assumed available here.

### Connected demolition

The user's "continuous destroy" idea is distinct from simply applying the
current 1x1/3x3/5x5 filter to a larger rectangle. A bounded flood fill can
start from the aimed cell and visit face-adjacent cells that belong to the
same connected component. However, Building Gadgets 2's connected-area
filter in `BaseMode` only removes disconnected cells from an already
generated candidate shape; its destruction gadget does not generally follow
arbitrary machine links.

Phoenix exposes the basic terrain operations needed to plan a terrain-only
version: `WorldFrustrum.GetSegment(long,long,long)`,
`Segment.GetCube(long,long,long)`, and
`Segment.GetCubeValue(long,long,long)` can inspect neighboring coordinates;
`BuildPermissionScript.CanIDelete(ushort,ushort)` and the existing
`PlayerBuilder.TryDigExpectedBlock(...)` path provide deletion gating and
expected-source protection. The current Replace Tool already uses the latter
checks for terrain cells. These APIs establish a plausible bounded scan, not
permission to bypass machine-specific deletion behavior.

For a first implementation, define connected as six-face adjacency, start at
the targeted cell, capture the candidate set before deleting anything, cap
the scan by a fixed maximum, and revalidate permission plus the expected cube
type/value immediately before each deletion. Stop and report an incomplete
scan rather than treating an unloaded neighbor segment as empty. Decide
whether "same type" means equal cube type alone or also equal cube value:
machine value bits may encode orientation or variant, and an exact-value
match could incorrectly split a conveyor bend.

The current tool deliberately excludes entity-backed and multiblock machine
terrain. The workspace Storage Crates mod has a plugin-side adjacent-group
scan, but that is a crate-specific relation and does not establish a generic
Phoenix machine-network API. Before supporting conveyor lines or other
machines, trace that machine's Phoenix Build Gun removal path, entity teardown,
contents/drop behavior, orientation encoding, and any connection updates.
Do not use direct `Segment` mutation as a substitute. **Verdict:** connected
terrain demolition is a plausible next mode; generic linked-machine
demolition is not yet verified and should be introduced per machine family
after a focused compatibility test.

### Copy and paste

Phoenix provides a way to read terrain type/value at world coordinates and a
queued per-cell placement path through `PlayerBuilder.BuildImmediate(...)`.
The existing mod already has the basic coordinate conversion and UI machinery
for a small tool operation. A terrain-only clipboard could therefore capture
a bounded rectangular prism as relative coordinates plus cube type/value,
then position that plan at a new anchor. This follows BG2's data shape without
assuming its UUID or world-data implementation exists in Phoenix.

For an initial slice, copy ordinary terrain only: exclude entity-backed,
machine, ore, and otherwise unsupported cells; preserve empty positions as
holes; store cube type/value and relative position; and impose strict
per-axis and total-cell caps. Do not promise that copying a machine also
copies its inventory, facing, power state, network, or other entity data.
Rotating a blueprint is a separate concern because Phoenix value fields may
encode direction and there is no generic rotate contract established here.

The requested "all required materials in inventory" rule is achievable in
principle, but a multi-type snapshot needs more than checking one recipe at a
time. Build a placement plan, aggregate every eligible cell's deterministic
recipe ingredients by item type/value, and preflight the combined totals
before editing the world. The inspected
`CraftingManager.CheckInventoryResources(CraftData,PlayerInventory,int)`
supports checking a batch of one recipe; independent checks for several
recipes can double-count shared ingredients, so mixed-recipe plans need an
aggregate check or a reservation/debit strategy. Phoenix's queued world
edits can still fail after preflight; report completed and skipped cells and
charge only for placements that are confirmed, rather than claiming a
transactional all-or-nothing world update.

Blueprint lifetime is an unresolved prerequisite. Keeping a snapshot in
runtime memory is sufficient only for a same-session prototype. Before
promising that blueprints survive changing tools, saving, or reloading, verify
a Phoenix-supported mod-owned persistence route and define ownership and size
limits. **Verdict:** feasible for bounded, terrain-only blueprints after a
small persistence and resource-accounting spike; entity copying should remain
out of scope initially.

### Geometric building

BG2's
[shape modes](https://github.com/Direwolf20-MC/BuildingGadgets2/tree/main/src/main/java/com/direwolf20/buildinggadgets2/util/modes)
demonstrate that a shape can be represented as a list of world-coordinate
placements and passed through common placement checks. Phoenix already
provides `BuildPermissionScript.CanIBuild(...)` and
`PlayerBuilder.BuildImmediate(...)`; the current preview code converts voxel
coordinates through `WorldFrustrum.GetCoordsToUnity(...)`. This is a good fit
for the scanner tool's preview/action workflow.

Filled and hollow boxes are the lowest-risk first shapes: two corners define
an axis-aligned bounded volume, and a deterministic coordinate predicate
selects either every cell or only the six outer faces. Use one selected,
picker-eligible cosmetic initially, preflight its recipe cost for the whole
plan, enforce a maximum volume, preview the same candidate set that execution
will use, and recheck build permission and occupancy before each queued cell.
Spheres, cylinders, and other patterns can later use the same planner after
the anchor axes, size controls, and per-shape caps are established.

Do not equate `BuildImmediate` with the full Build Gun behavior: destination
permission, recipe/resource charging, occupancy, support/survival constraints,
and asynchronous confirmation still need to be handled. The current
paste-only cosmetic catalog is a strong bounded first material set; mixed
cosmetic recipes add the same aggregate-cost problem as copy/paste. Machine
placement should be excluded until the native entity creation and orientation
path is verified. **Verdict:** high feasibility for bounded terrain boxes
using a single cosmetic; the strongest candidate for the next mode prototype.

### Suggested development order and open decisions

1. Prototype filled and hollow boxes with a strict volume cap, one selected
   cosmetic, a full-plan paste preflight, and shared preview/placement
   candidates.
2. Add connected demolition for ordinary terrain with a bounded component
   scan and explicit incomplete-segment handling.
3. Prototype terrain-only copy/paste after confirming durable blueprint
   storage and aggregate material reservation. Keep machine/entity data
   excluded.
4. Investigate connected machine demolition against one known conveyor
   family. Expand to other machines only when their entity teardown,
   contents, and connectivity rules are individually verified.

Before broadening, decide how cube-value variants affect connectedness, how
blueprints persist and are named, the maximum planned cells per action, what
happens to holes/invalid cells, and how partial queued operations are reported.
These are design and validation gates, not established Phoenix behavior.

## Manual acceptance checks

Use a disposable Phoenix world. Craft the Replace Tool for one Tin Bar, keep
it in ordinary inventory, and press F8. Confirm the scanner clone and option
text appear, and F8 restores the previously active native tool. Confirm F8
does nothing without the item.

Then test the mouse and controller actions with inversion both enabled and
disabled:

1. Confirm the pointer appears; click a cosmetic and verify it is selected.
   Confirm the Close button, Escape, `SecondaryTool`, and F8 close/exit cleanly.
2. Confirm wheel-up and wheel-down cycle the area sizes; the scanner display
   and log should report the selected size. Verify option values are green
   and the live Construction Paste count is visibly distinct and updates
   after paste is spent. `Pick` should do the same for controller use and
   browse options while the picker is open.
3. Aim at valid terrain and confirm the preview outlines only eligible,
   exact-matching cells. A larger area can legitimately contain only one
   matching target. The log reports the configured area and matching count.
   The preview should disappear for invalid targets and while the picker is
   open.
4. Replace a single ordinary decorative block, then exact-match 3x3 and 5x5
   areas parallel to each of the six hit faces. Verify only matching cells
   change.
5. Verify ore, machines, protected cells, non-matching neighbors, and
   Build-Gun-ineligible targets stay untouched.
6. Verify a lack of enough paste aborts the whole area. With enough paste,
   confirm each replacement charges exactly one eligible recipe and returns
   the source block's Phoenix break yield, including configured types and
   quantities. Verify that blocks with no break yield are not returned and
   that a yield stack which cannot fit is dropped at the replaced cell.
7. Inspect the current Phoenix `Player.log` for plugin, input, UI, build, and
   inventory errors. Report the result before claiming runtime success.

## Related documentation

- [Phoenix modding guide](./fortresscraft-phoenix-modding.md)
- [Icon Signs analysis](./icon-signs-analysis.md)
- [Replace Tool package README](../mods/replace-tool/README.md)

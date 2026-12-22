# Configurable 3-to-1 Zipper Merger - Feasibility Analysis

**Status:** Static feasibility analysis only. No mod code was created and no
in-game test was performed.

## Goal and scope

Let the player configure the existing 3'n1 Zipper Merge's input ratio through
a per-machine UI. Preserve its current 3:1 default, output direction, input
and output connections, item delivery behavior, and ordinary/fast zipper
variants.

The configurable ratio range, maximum side count, whether a setting applies
immediately or after the current cycle, and multiplayer permissions still
need a design decision.

## Findings

### Existing Phoenix content and algorithm

The installed `TerrainData.xml` declares `ZipperMerge3n1` as a value of the
`ZipperMerge` terrain entry. The `ManufacturerRecipes.xml` row crafts that
key, and describes its order as `RRR L`. This is the current Phoenix content;
do not copy IDs or values from FortressCraft Evolved.

The installed assembly's `ZipperMerge` entity:

- Uses the value `1` for the three-to-one variant.
- Initializes its A-side queue to 3 for that value.
- Decrements the selected side's queue after a successful item delivery, then
  resets the A/B queue lengths to 3 and 1 respectively.
- Selects one input side at a time and advances the queue only after output
  delivery and input removal succeed.
- Saves `mbNextIsA`, `mbForce5050`, `mnAQueue`, and `mnBQueue` through its
  `Write`/`Read` methods.

Thus the 3:1 behavior is implemented in code, not just a recipe or terrain
description. The queue lengths currently represent cycle state; they are not
a public ratio setting. A configurable target ratio needs its own state and a
change to the queue-reset logic. `UpdateQueue` is private, so subclassing the
stock entity alone cannot override that method.

### Native plugin route

The current native API provides two useful hooks:

- `ModRegistrationData.RegisterEntityHandler(string)` associates a plugin
  handler with a terrain/value key. `ModManager.HandleEntityRegistrations`
  resolves the key and stores the handler on the matching terrain entry.
- `RegisterEntityHandler(eSegmentEntity)` registers an override for a standard
  entity type. The manager stores it in its standard-entity override table,
  and `FortressCraftMod.CreateSegmentEntity` is the plugin construction
  callback.

For this feature, prefer the value key `ZipperMerge3n1` so the ordinary and
rapid 50:50 variants are not unintentionally changed. A custom handler/entity
can own the ratio and implement its own queue reset and persistence. Confirm
in the first runtime slice that Phoenix dispatches the existing vanilla value
through the registered value-key handler before investing in UI.

### Configuration UI, persistence, and sync

`RegisterEntityUI(string, BaseMachineWindow)` provides a native machine-window
registration surface. It is keyed by terrain key and is a plausible way to
open a per-machine configuration panel. The current Machine Toolkit supports
only an exact built-in window allowlist; it does not automatically turn a new
window into Toolkit controls. A custom configuration action may need a legacy
machine window or a plugin-side UI overlay, which is more version-sensitive.
See the UI limits and existing crate example in the
[Phoenix modding guide](./fortresscraft-phoenix-modding.md) and
[Storage Crates analysis](./storage_crates.md).

The stock save data stores the currently selected side and remaining queue
counters, but no editable target ratio. A setting must survive save/load and
be synchronized for multiplayer; storing it only in a plugin-global variable
or UI control is insufficient. A custom entity can serialize its ratio, or a
patch must extend the stock entity's save/network contract without breaking
old saves.

## Recommended design

- Keep 3:1 as the default.
- Represent the ratio as positive counts for the two physical input sides;
  label the ports in the UI so rotation does not make "left" and "right"
  ambiguous.
- Use bounded integer values and reject zero or negative counts. Set the
  maximum only after deciding the intended use cases.
- Apply changes at a cycle boundary (after the current successful delivery)
  to avoid dropping or duplicating items when counters change mid-cycle.
- Store ratio per machine, not per mod or world, unless a global setting is
  explicitly preferred.
- Preserve current behavior when only one input is available: the merger
  waits for the selected side rather than silently changing its ratio.

The lowest-risk vertical slice is a custom entity handler for only
`ZipperMerge3n1`, initially fixed at the existing 3:1 ratio. Prove placement,
transfer order, saving, and old-world loading first. Add editable ratio state
next, then the UI. This separates machine replacement risk from UI and design
choices.

## Manual acceptance checks

In a disposable single-player world, feed distinguishable item types from both
inputs and verify the 3:1 default, then test 1:1 and at least one unequal
custom ratio. Repeat with the machine rotated. Also test an empty/disconnected
selected input, blocked output, changing ratio mid-cycle, power, save/reload,
and old placed 3'n1 machines. Confirm no item loss, duplication, or changes to
the standard and rapid 50:50 zipper mergers. Test multiplayer only after
single-player save and transfer behavior is correct.

## Evidence and build identity

Static data sources were the installed
`FortressCraftPhoenix_Data\Default\Data\TerrainData.xml` and
`ManufacturerRecipes.xml`. Static code inspection used
`FortressCraftPhoenix_Data\Managed\Assembly-CSharp.dll` (SHA-256
`add39ad16698e9b2002c37737ede69b0478c8c852e08f9bac4264b93ccade049`, MVID
`09af20cc-aa55-4f4f-a357-0da5812d2a4f`), including `ZipperMerge`,
`ModRegistrationData`, `ModManager`, and `FortressCraftMod`. It establishes
the fields and code paths, not runtime dispatch or successful UI interaction.

The installed version file says `1.03a - Scrumping for cars`; the latest
available `Player.log` records a previous `1.02b` session. See the
[general Phoenix modding guide](./fortresscraft-phoenix-modding.md) for the
build distinction and plugin constraints. The
[Phoenix Workshop](https://steamcommunity.com/app/1038080/workshop/) is the
native distribution/community surface, not proof of this feature.

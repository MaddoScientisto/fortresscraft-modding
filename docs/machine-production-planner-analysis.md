# Machine Production Planner Analysis

## Recommendation

Feasible as a Phoenix plugin, with a recipe calculator as the first slice. Start with one well-understood machine family and report a **nominal** rate under explicit assumptions. Do not begin by trying to monitor every machine in a world or parse machine popup text.

The Evolved **Machine Info Network** is a useful interaction reference, not a Phoenix dependency or a production-rate calculator. Its Workshop description presents a network of physical monitors and a remote popup with eight configurable machine-information slots. It also describes saved slot choices, a default `Ctrl+F2` shortcut, dedicated-server support, and an interface assembly for mod-machine information. Those are Evolved-specific features and contracts.

## Phoenix evidence

Static inspection used the installed Phoenix `Assembly-CSharp.dll` (SHA-256 `add39ad16698e9b2002c37737ede69b0478c8c852e08f9bac4264b93ccade049`, MVID `09af20cc-aa55-4f4f-a357-0da5812d2a4f`). The installation's version marker reports `1.03a - Scrumping for cars`; the available player log describes an earlier `1.02b` session. These findings are assembly/data evidence, not runtime verification on the current build.

- `CraftData` contains `CraftTime` (default `10` seconds), recipe costs, and crafted output data. Recipe overrides can change supported fields such as `CraftTime`; see the [Phoenix modding guide](./fortresscraft-phoenix-modding.md) for the loader's recipe-file constraints.
- For `ManufacturingPlant`, `StartCraft` initializes its progress timer from `CraftData.CraftTime`. The timer advances by elapsed time multiplied by `CraftWorkRate`. The inspected implementation gives the company variant a base work rate of `0.1`, other variants `1.0`, and applies a `4x` multiplier for specified speed toppers.
- A useful idealized formula for that plant path is:

  `crafts per minute = 60 * CraftWorkRate / CraftTime`

  `output per minute = CraftedAmount * crafts per minute`

  `input per minute = recipe cost amount * crafts per minute`

  This is a potential rate, not a promise of realized throughput. Power availability, recipe inputs, output blockage, machine variant, and upgrades affect actual production. The plant can wait for power or inputs and can report a blocked output state.
- This formula does not generalize to all production machines. The inspected `OreSmelter` has its own temperature, burn/power, and collection-rate behavior. Each additional machine family needs a verified rate adapter rather than an assumed `CraftTime` calculation. The [Company Manufacturing Plant analysis](./company-manufacturing-plant-5s-analysis.md) is a related recipe-time example.

## Suggested scope

### MVP: recipe planner

1. Browse/search a supported recipe set.
2. Select a recipe, machine variant, and supported upgrade state.
3. Enter a target output rate or machine count.
4. Show nominal output/minute, required inputs/minute, and the estimated machine count for the target.
5. Display the assumptions and label unsupported machine/upgrade combinations instead of silently using a default.

Begin with the `Manufacturer` set and `ManufacturingPlant`. Treat the calculation as a read-only planner; it needs no new terrain key or storage system. Add other machines only when their actual work paths have been inspected.

### Later: live machine information

If remote monitoring is still desired, add it as a separate phase. A monitor network would need a defined way to discover and associate machines, handle unloaded segments and stale links, and gather structured state. Read machine fields/APIs directly where possible; localized `GetPopupText()` output is presentation text and is a fragile source for calculations. Separate a live observed rate (items produced over a time window) from the nominal recipe rate.

## UI and implementation risks

- The current Machine Toolkit accepts an exact allowlist of built-in window types. Registering an arbitrary window does not automatically add custom Toolkit controls or actions. A planner should use a plugin-owned overlay or another verified UI path; the existing [Pinned Recipes plugin](../mods/pinned-recipes-plugin/PinnedRecipesPlugin.cs) is an informational-overlay example, not a supported general UI extension contract.
- Avoid scanning every entity every frame. A recipe planner can calculate on selection/input changes. A later monitor can refresh on a bounded schedule and only for selected networks.
- A live monitor needs server-authoritative readings and a multiplayer plan. The Evolved mod's dedicated-server support does not establish Phoenix compatibility.
- Decide whether the product is a planning calculator, a remote machine-status viewer, or both. Combining them immediately would expand the data model, UI, and testing surface.

## Manual verification plan

No game was launched for this analysis. Before claiming runtime support, have the user test a disposable single-player world:

1. Compare a supported recipe's displayed rate against the inspected `CraftTime`, machine variant, and topper assumptions.
2. Check required input/minute and target-machine-count calculations with multiple recipes and fractional rates.
3. Verify that power loss, missing inputs, and blocked output are clearly distinguished from nominal calculations if live status is included.
4. Confirm settings persist as intended, unsupported machines are identified, and the fresh `Player.log` contains no UI or plugin errors.

## Evidence and research trail

- Primary local evidence: Phoenix `FortressCraftPhoenix_Data\Managed\Assembly-CSharp.dll`, `Default\Data\ManufacturerRecipes.xml`, and `Default\Data\RecipeSets.xml`; inspected statically only.
- Existing project references: [Phoenix modding guide](./fortresscraft-phoenix-modding.md), [Company Manufacturing Plant analysis](./company-manufacturing-plant-5s-analysis.md), and [Pinned Recipes plugin](../mods/pinned-recipes-plugin/PinnedRecipesPlugin.cs).
- UX reference: [Machine Info Network Workshop item 1594293311](https://steamcommunity.com/sharedfiles/filedetails/?id=1594293311), installed under Evolved Workshop AppID `254200`. Its DLL and separate interface assembly were inspected as Evolved artifacts only.
- Lookups: exact Workshop item ID `1594293311`; local type/member inspection for `CraftData`, `ManufacturingPlant`, `OreSmelter`, and `MachineReadoutSource`; local recipe-data inspection. No screenshots were needed because no visual or runtime claim is made.


# Enhanced Handbook Analysis

## Recommendation

Feasible, with a clear split between content and computation:

- Static mod-added chapters and material pages have an explicit Handbook XML path in the current Phoenix build.
- The Handbook already builds recipe pages from loaded recipe data and some current world settings.
- Dynamically calculated machine rates and yields are **not** an XML-only feature. The article XML contains literal text; generating fresh values requires code-side calculation and a verified way to refresh or extend the Handbook UI.

The idea is promising as a Phoenix plugin, but first prove one live value in one existing recipe page. Keep the first supported set narrow and label every displayed rate as nominal or observed.

## Existing Handbook and mod path

Static inspection used the installed Phoenix `Assembly-CSharp.dll` (SHA-256 `add39ad16698e9b2002c37737ede69b0478c8c852e08f9bac4264b93ccade049`, MVID `09af20cc-aa55-4f4f-a357-0da5812d2a4f`). The current `HandbookXML` subsystem explicitly scans mod paths for:

- `Xml\Handbook\Materials\*.xml`, deserialized as `Handbook.MaterialEntry` with root `<MaterialEntry>`.
- `Xml\Handbook\Survival\*.xml`, `Creative`, `AvailableResearch`, and `CompletedResearch` chapter folders, deserialized as `Handbook.Chapter` with root `<Chapter>`.

`MaterialEntry` and `Chapter` contain pages whose paragraphs include literal `<Text>` values, icons, links, and other presentation elements. No expression or placeholder field for evaluating `CraftData` or world settings was found in these XML models. The separate Handbook path is recorded in the [general Phoenix modding guide](./fortresscraft-phoenix-modding.md).

## What the Handbook already calculates

The existing Handbook is more than a static manual. `HandbookManager.DisplayRecipe` reads the current `CraftData` entry and renders its craft time, costs, and output amount:

- The displayed time uses the recipe's `CraftTime` unless a machine-specific time is supplied.
- For a `Manufacturer` recipe without a supplied machine time, it also shows a company-plant time of `CraftTime * 10`.
- Smelter and refinery recipe costs are adjusted with the current `DifficultySettings.mrResourcesFactor` before display.
- The output name and amount come from the recipe's loaded `CraftData`.

There are also public contextual-help registration methods, but `HandbookContextHandler` returns `HandbookContextEntry` links/recommendations; it is not an API for injecting arbitrary calculated article rows. `HandbookReferenceRow` is used by the Handbook's own renderer, while its recipe-row builder is internal to `HandbookManager`.

This gives the mod a useful precedent: current recipe data and selected world values already reach Handbook pages. It does **not** establish a general extension point for adding new dynamic fields to those pages.

## Values and world settings

Phoenix exposes a number of relevant inputs, but they need machine-specific interpretation:

| Value | Current source/effect | Important limit |
|---|---|---|
| Recipe time and output quantity | Loaded `CraftData.CraftTime` and `CraftedAmount`; recipe data can be overridden through supported recipe sets. | Recipe time is not automatically the effective time for every machine variant or upgrade. |
| Manufacturing Plant rate | `ManufacturingPlant.CraftWorkRate` modifies progress; its company variant is slower, and speed toppers alter the work rate. | Power, inputs, and output blockage affect realized throughput. See the [production planner analysis](./machine-production-planner-analysis.md). |
| Smelter bar time | `DifficultySettings.GetTimePerBar` uses the current `mSmelterSpeed` setting; the inspected values are 1, 2, 4, 8, or 10 seconds per bar. `OreSmelter` uses this value for its collection delay. | This is a smelter-specific world setting, not a multiplier for every recipe or machine. |
| Resource difficulty | `DifficultySettings.SetSettingsFromWorldData` derives `mrResourcesFactor` from the current world's resource level and configures `OreGenerator`. The Handbook applies that factor to costs for `Smelter` and `Refinery` recipes. | Do not assume this changes every machine's output yield; trace each yield path separately. |
| Conveyor speed | World data sets `DifficultySettings.mnConveyorSpeed`. | A displayed throughput still needs the relevant belt/machine rate formula and units. |

Use the current world's loaded `WorldData` and derived `DifficultySettings`, after world initialization. Do not bake one world's values into a package-time XML file or use user preferences as a substitute for world settings. Modded recipes can be reflected by reading the loaded recipe data, but modded machines do not share a verified common rate interface.

## Suggested implementation

### Proof of concept

1. Add one mod Handbook chapter or material page using the explicit XML path.
2. Choose one recipe and one machine family, preferably `Manufacturer` or `OreSmelter`.
3. Generate a single value from the loaded recipe and current world setting, then prove it refreshes when the selected world or relevant settings change.
4. Show units and assumptions beside the value. Distinguish recipe output per operation, nominal output per minute, and observed in-world throughput.

For the Manufacturing Plant path, an idealized nominal rate can be derived from the loaded recipe and verified work rate:

`nominal output per minute = CraftedAmount * 60 * CraftWorkRate / CraftTime`

That formula excludes power starvation, missing inputs, output blockage, and other machine-specific behavior. Do not present it as measured throughput.

### Handbook integration

The XML route can add authored static pages. For live values, prototype an in-place dynamic section before writing a broad catalogue. The current build exposes context registration but no native public API to add computed paragraphs to arbitrary article pages. A plugin may need a version-sensitive hook or controlled runtime update to the current Handbook data; if that cannot be made reliable, use a plugin-owned readout linked from Handbook context rather than claiming the XML itself is dynamic.

Start with one or two machine families. Add refining, conveyors, extraction yield, upgrades, and modded-machine support only when each value's actual code path and world dependencies are verified. For ore deposits, distinguish world-generation/resource availability from the remaining yield of a specific live vein.

## Risks and manual verification

- World settings and recipe data must be read after the world and mods have initialized; cached values can become stale after changing worlds or enabling a different mod set.
- A nominal calculator cannot report actual output without tracking machine state and the measurement interval.
- UI Toolkit presentation is version-sensitive. The existing Handbook renderer is not the same as a supported general-purpose plugin UI API.
- Localization, units, research visibility, recipe overrides, and modded recipes need explicit handling.

No game was launched for this analysis. Have the user verify the first prototype in a disposable single-player world:

1. Compare a displayed recipe's craft time, input costs, and output amount with the current loaded recipe.
2. Compare smelter time across worlds with different smelter-speed settings and confirm resource-level cost scaling matches the current Handbook.
3. Change the relevant world/recipe settings and verify the displayed value refreshes rather than retaining a stale cache.
4. Check a company Manufacturing Plant recipe with and without a speed upgrade; confirm nominal values are labeled and not mistaken for actual throughput.
5. Inspect the fresh `Player.log` for parsing, missing-key, or UI errors.

## Evidence and research trail

- Primary local evidence: Phoenix `FortressCraftPhoenix_Data\Managed\Assembly-CSharp.dll`, `Default\Handbook`, `Default\Data\ManufacturerRecipes.xml`, `Default\Data\SmelterRecipes.xml`, and `Default\Data\RefineryRecipes.xml`; inspected statically only.
- REA evidence against the assembly hash above: Handbook types `ev_e4957f3d48d5e11c970ecd3c952866f29552b129ed72cdc01843f7191eff5725`; world-setting and machine types `ev_a3c94df9d1d82e0092a212ac2bde1d835431da2a9132c0fb8e28db7e5a1b04b5`.
- Project references: [Phoenix modding guide](./fortresscraft-phoenix-modding.md), [production planner analysis](./machine-production-planner-analysis.md), and [Pinned Recipes documentation](./pinned-recipes.md).
- Knowledge-base lookups `FortressCraft Phoenix handbook` and `Unity handbook modding` returned no field notes. The installed Phoenix Workshop items were checked locally; this was not an exhaustive public Workshop search. No screenshot or runtime claim is included.

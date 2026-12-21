# Company Manufacturing Plant 5-Second Recipes — Analysis

**Status:** Implemented as a native XML mod and exposed through the workspace
symlink method. Static analysis only; the game was not launched.

## Goal and scope

Make every recipe crafted by the **Company Manufacturing Plant** take about
five seconds under normal power, without a speed module. Preserve each recipe's
ingredients, output, research requirements, and other behavior.

The installed Phoenix data identifies `CompanyManufacturingPlant` as a value
of the `ManufacturingPlant_Base` terrain entry. It is the Company-gifted,
extremely slow variant. The same terrain entry also contains
`ManufacturingPlant` and `BasicManufacturingPlant`.

The related recipe set is `Manufacturer` (`ManufacturerRecipes.xml`), whose
machine key is `ManufacturingPlant`. Other factory recipe sets, such as
`Coiler`, `Extruder`, and `PCBAssembler`, are outside this scope.

For the first version, the user approved changing all variants that consume
this shared recipe set. This does not mean every crafting machine or recipe
set in Phoenix.

## Findings

### Company-specific timing

- The Company variant is terrain value `2`; the installed
  `ManufacturingPlant.get_CraftWorkRate` code selects a `0.1` work rate for
  value `2`, and `1.0` for other variants, before applying the plant's speed
  multiplier.
- `ManufacturingPlant.StartCraft` initializes its progress timer from
  `CraftData.CraftTime`; `UpdateCrafting` advances that timer according to the
  work rate and speed multiplier.
- The shipped `ManufacturerRecipes.xml` explicitly comments that recipe
  `arther core`, with `CraftTime` `0.3`, takes three seconds because the Company
  Manufacturing Plant is ten times slower. This corroborates the `0.1` rate.
- `CraftData` initializes omitted `CraftTime` values to `10`. Of the 544 stock
  records, 25 specify a time (range `0.3`–`8`) and 519 omit it.
- The plant's speed multiplier is `1` without a topper and `4` when its speed
  topper is installed. Power limitations can also extend elapsed time.

Therefore, setting the recipe's underlying `CraftTime` to `0.5` gives an
unmodified Company plant a nominal five-second craft. Setting it to `5` would
instead give that plant about fifty seconds. With the 4x topper, a `0.5` recipe
would take about 1.25 seconds; the XML value does not guarantee five seconds
regardless of upgrades or power.

### XML override coverage and limitations

The native mod loader reads recipe files named by the game's
`Default\Data\RecipeSets.xml`. The `Manufacturer` set points to
`ManufacturerRecipes.xml`. The override type's `CraftTime` is a nullable
single-precision float, and the loader applies it only when the override
contains a value. An override containing only the existing `Key`,
`IsOverride=true`, and `CraftTime` can therefore leave recipe costs, outputs,
and requirements untouched.

However, `CraftTime` belongs to the shared recipe entry, not to an individual
plant value. The recipe set is keyed by `ManufacturingPlant`, while the
Company, Basic, and standard plants are values of the same entity-bearing
terrain entry. A `ManufacturerRecipes.xml` override is not Company-only: it
changes the shared recipe time for every variant that uses this set. With a
`CraftTime` of `0.5`, the other variants' nominal time would be about
0.5 seconds before any speed multiplier, rather than five seconds.

For **all Manufacturing Plant variants**, the simplest route is an XML-only
override. For the narrower, Company-only goal stated here, a runtime hook is
needed to change the effective time only for a Company plant. The installed
native plugin loader exists, but its API has not yet been verified to support
this specific interception. Do not assume a plugin can safely alter this
existing entity until its lifecycle and hook surface are checked against the
installed assembly. Do not add BepInEx or another loader as a workaround.

### Duplicate recipe keys

The stock file has 544 rows but only 540 distinct keys. Four keys occur twice:

| Key | Stock records |
|---|---|
| `Conv_CCW_Craft` | Two different ingredient sets |
| `conveyor slope` | Conversion recipe and standard construction recipe |
| `conveyor slope down` | Conversion recipe and standard construction recipe |
| `FreightCartStation` | Two identical records |

The inspected `CraftData.LoadEntries` path builds a per-set dictionary by
recipe key and adds a record only when that key is not already present. The
mod override pass looks up an existing key and applies the override to that
entry. Later stock rows with duplicate keys are not separately addressable
through this override path; the first stock definition is retained. A future
XML implementation should generate one override per distinct key (540 for
this installed data), not blindly emit 544 overrides.

## Implementation

The first version uses the native XML route and sets `CraftTime` to `0.5` for
each of the 540 distinct keys in the installed Manufacturer recipe set. Each
record specifies only `Key`, `IsOverride=true`, and `CraftTime`, preserving the
other stock recipe fields. The mod package and install/test notes are in
[`mods/company-plant-5s`](../mods/company-plant-5s/README.md).

This intentionally changes the shared recipe data for the standard and Basic
Manufacturing Plant variants as well. Their base rate is not the Company's
`0.1`, so they become faster than five seconds. Other recipe sets are not
included. The five-second target is nominal for an unupgraded, sufficiently
powered Company plant; a speed topper accelerates it further.

The official Brain Maker example documents a mod using
`Xml\ManufacturerRecipes.xml`, but does not prove that these timing overrides
work at runtime. Deployment adds only a directory symlink named
`MaddoScientisto.CompanyPlant5Seconds` in the native Mods root, pointing to the
workspace package; no separate files were copied into the game installation.
This follows the existing workspace symlink pattern. The local Mods
version-folder discovery contract and runtime visibility still need a manual
game check after restart.

## Verification plan

After implementation, the user should test manually in a disposable
single-player world; no automated launch or game control is part of this
analysis.

- Use adequate power and no speed topper for the five-second baseline.
- Test one recipe with an explicit stock time (`arther core`) and one without
  an explicit time (for example, `solar`).
- For a Company-only implementation, compare the same recipes in the standard
  and Basic variants and confirm their original timings remain unchanged.
- Confirm ingredient costs, outputs, research gates, and recipe availability
  are unchanged.
- Check the game log for mod-load or recipe-override errors.
- If topper behavior is in scope, verify whether it should retain its 4x speed
  effect or whether the target must remain exactly five seconds.

Static inspection does not prove runtime loading or exact wall-clock timing.
Do not claim success until the manual test is reported.

## Evidence and build identity

Static evidence was read from the installed Phoenix files:

- `FortressCraftPhoenix_Data\Default\Data\RecipeSets.xml`
- `FortressCraftPhoenix_Data\Default\Data\ManufacturerRecipes.xml`
- `FortressCraftPhoenix_Data\Default\Data\TerrainData.xml`
- `FortressCraftPhoenix_Data\Managed\Assembly-CSharp.dll`

The inspected assembly SHA-256 is
`0f640fba09fe4714b27e8a6dcd13664a0e58dda1ba11c93dc2d26c63b60ac5d0`,
MVID `6aa97c09-f531-4438-b878-7a4842706f46`. Its assembly version is the
generic `1.0.0.0`; a semantic Phoenix game version was not independently
verified. The workspace's [general Phoenix modding guide](../docs/fortresscraft-phoenix-modding.md)
records a different assembly hash, so re-check the installed build before
implementing against it.

The [Brain Maker Workshop example note](../docs/brain-maker-example.md)
records a Phoenix mod that supplies `Xml\ManufacturerRecipes.xml`. Static
assembly and data evidence establishes field types, load paths, and code
branches; it does not establish that this proposed change works in-game.

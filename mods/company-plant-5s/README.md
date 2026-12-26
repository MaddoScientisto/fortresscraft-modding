# Company Plant 5 Seconds

A native FortressCraft: Phoenix recipe override. The mod sets every distinct
recipe in the `Manufacturer` recipe set to `CraftTime` `0.5`.

The Company Manufacturing Plant runs that recipe data at one tenth of the
standard rate, so an unupgraded Company plant with adequate power should take
about five seconds per recipe. The standard and Basic Manufacturing Plant
variants share this recipe set and are affected too; their base crafts will be
much faster. A 4x speed topper accelerates crafting further, and insufficient
power can extend elapsed time.

This first version changes only `ManufacturerRecipes.xml`; it does not change
the Coiler, Smelter, Refinery, or other recipe sets. It preserves stock recipe
costs, outputs, research requirements, and descriptions by overriding only
each existing key's `CraftTime`.

## Package

- `1\mod.config`
- `1\Xml\ManufacturerRecipes.xml`

The override XML contains one record per distinct recipe key in the inspected
Phoenix data. The game loader ignores later stock recipe records with duplicate
keys, so the mod uses the same key-based behavior.

## Install and test

The workspace package is exposed under Phoenix's native Mods root by a
directory symlink named `MaddoScientisto.CompanyPlant5Seconds`; no files were
copied into the game installation. Restart Phoenix if it was open during
deployment, then enable **Company Plant 5 Seconds** in the built-in mod manager
for a disposable single-player world. Do not replace files under the game's
`Default\Data` folder.

1. Confirm the mod loads without recipe-override errors.
2. With adequate power and no speed topper, time one recipe with a stock
   `CraftTime` and one whose stock record omitted `CraftTime`.
3. Confirm both take about five seconds in the Company Manufacturing Plant.
4. Confirm the same recipes are faster in the standard and Basic variants.
5. Check that recipe costs, outputs, and unlock requirements remain unchanged.

No runtime test has been performed. The expected timing is based on static
inspection of the installed assembly and data and must be confirmed manually.

The Steam preview is AI-generated illustrative artwork made with the
image-generation tool available in Copilot. The tool did not expose the model
name. It is not a gameplay screenshot.

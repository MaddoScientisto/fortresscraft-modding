# Icon Signs for FortressCraft: Phoenix - Feasibility Analysis

**Status:** Version 1 package and plugin source are implemented and build
against the installed Phoenix assemblies. The user manually confirmed that
the picker works and the icon renders, but reported it was extremely small.
The next build showed no icon; its log recorded a zero-sized face because
visual cleanup reset the measured face dimensions before mesh creation. Cleanup
has been split so the new mesh retains its measured size. The fix builds, but
the user still reported no visible icon. The latest log now records a nonzero
`0.94 x 0.74` face, so the remaining issue was not surface measurement.
Rendering has been returned to the TextMesh-anchored placement that was
previously visible, while compensating its small inherited scale for both
quad size and face offset. The user identified that the icon could still be
inside the sign model. The latest screenshot showed the icon on the back of
the sign, upside down, and pixelated. The next screenshot showed a black
square. The latest `Player.log` traced it to an attempted clone of the
non-readable icon atlas; the renderer now uses the original texture directly.
The log measured the selected source cell at 64 x 64 pixels, so the atlas
itself limits sharpness when enlarged. Static inspection also found that
Phoenix's default `SegmentEntity.ShouldSave()` is false; `ModIconSign` now
overrides it to include nonempty selections. The build succeeds, but texture
rendering and save/reload still need manual verification.

**Conclusion:** Feasible as a native Phoenix mod, but not as XML alone. XML can
define a craftable sign block and recipe; plugin code is needed to bind that
block to an entity, let the player choose an icon, display the selected icon on
the placed sign, and preserve the choice. Version 1 derives from
`MachineEntity`, stores the chosen atlas key as a string, and draws a textured
quad on the sign model. Its searchable icon grid is a UI Toolkit overlay
injected into Phoenix's existing `Mission Status (Toolkit)` document, following
the version-sensitive approach used by Pinned Recipes. The user confirmed
selection works and later confirmed the icon renders, but it was extremely
small. The picker now reserves space above the quickbar and uses Phoenix's
text-focus input rules; the sign quad now sizes itself from the rendered sign
surface. These updates still need manual in-game verification.

## Scope

### Version 1

- Add one craftable, placeable sign.
- Interacting with it opens a manual icon picker.
- Selecting an icon changes what the sign displays.
- No automatic behavior based on nearby machines.

### Future idea, not part of version 1

When attached to a hopper, show all item types in that hopper and their
amounts. This would need a separate design for detecting the hopper, reading
its changing contents, and presenting multiple entries.

## What the installed build establishes

The examined Phoenix installation reports game version `1.02a - The morning
after` and Unity `6000.2.7f2`. Its managed assembly is
`FortressCraftPhoenix_Data\Managed\Assembly-CSharp.dll`, SHA-256
`18960398c44319a26b435898b19ef77a0178e8b94959c147fcc35efdecb451e0`, MVID
`26629dfe-cf80-4949-ad4e-99226356ac81`. The observations below are static
assembly/data evidence, not proof of runtime behavior.

### Craftable block and entity route

- Phoenix's shipped `Default\Data\TerrainData.xml` contains a `Sign` terrain
  entry. `Default\Data\ManufacturerRecipes.xml` contains a recipe that crafts
  it. This confirms that signs and a manufacturer recipe are established game
  content, not that a mod can make a dynamic icon appear through XML.
- The current assembly exposes `FortressCraftMod.CreateSegmentEntity(...)`,
  `ModRegistrationData.RegisterEntityHandler(string)`, and
  `ModRegistrationData.RegisterEntityUI(string, BaseMachineWindow)`. This is a
  native route for associating a mod terrain key with code and a machine
  window. A custom terrain key still needs a plugin handler; `ObjectName` or
  `IconName` alone is not an entity binding.
- The existing [Storage Crates analysis](./storage_crates.md) documents a
  workspace example of a craftable mod block and a native entity adapter. Its
  implementation is useful prior art, but its cited assembly identity differs
  from the build inspected for this analysis.
- Phoenix has an existing `Manufacturer` recipe set. Use its already-loaded
  `ManufacturerRecipes.xml` filename for a recipe; do not assume that a mod can
  add a new recipe set. Re-check the current loader's XML contract before
  implementation because the general guide's parser evidence cites an older
  assembly hash.

### Icon source

The current assembly's `ResearchIconAtlas` exposes a `Texture2D Texture` and an
`Entries` array. The nested entry has public `Name` and `UV` fields (`string`
and `UnityEngine.Rect`); `EnsureLookup` builds a name-to-UV lookup from those
fields, and `Bind` accepts an icon-name string. Version 1 enumerates usable
entries for picker thumbnails and the sign face.

This does not yet prove that the atlas contains every icon a player might mean
by "any icon" (for example, icons contributed by other mods), that every entry
is valid for world rendering, or that the atlas resource is ready at every
point in the plugin lifecycle. The selector targets entries present in the
loaded atlas and reports unavailable atlas data rather than silently
substituting an icon.

### Interaction UI

`RegisterEntityUI` accepts a `BaseMachineWindow`; it does not register a
general-purpose UI Toolkit document or arbitrary controls. In the current
assembly, `MachineReadoutSource.Supports` compares the window's exact runtime
type against a fixed set of built-in types. The built-in
`StorageHopperWindowNew` is in that set, but a new mod-defined window is not
automatically eligible for the modern Machine Toolkit presentation.

The icon sign still uses a registered `BaseMachineWindow` as Phoenix's
interaction entry point, but it no longer builds the picker from legacy
`GenericMachineManager` controls. Instead, it finds the HUD's
`Mission Status (Toolkit)` `UIDocument` and injects a namespaced modal panel
into its root. The panel uses a UI Toolkit `ScrollView` with a wrapping grid of
all usable `ResearchIconAtlas` entries and a case-insensitive search field.
Each tile uses the atlas texture and entry UV, and clicking it updates the
sign's selected key. This follows the HUD-document injection pattern in the
[Pinned Recipes implementation](../mods/pinned-recipes-plugin/PinnedRecipesPlugin.cs).
It is a plugin-side, version-sensitive Toolkit extension rather than a
supported custom machine-window registration. If the HUD document or icon
atlas is unavailable, the plugin logs an explicit error and displays a
legacy-panel error message. The overlay reserves the lower 18% of the HUD
document (at least 120 UI units) for the quickbar. Focusing Search adds a
namespaced UI input rule and calls Phoenix's `UIManager.EditingTextField()`;
blur or close removes the rule and calls `TextFieldSubmit()`. This follows the
focus lifecycle used by the built-in crafter Toolkit search fields so typed
keys such as `E` are not handled as gameplay interactions.

### World-space sign display and stored choice

The shipped `Sign` entity stores its text as a string and uses a static sign
model. A registered mod UI is only selected by Phoenix's machine-panel
dispatcher when the target is a `MachineEntity` whose `mType` is `Mod`; a
`Sign` subclass is not eligible, even if its key has a registered UI. Version 1
therefore derives from `MachineEntity`, sets the spawnable object to the
built-in sign model, and keeps the selected key in a string with the same
save/network encoding shape as the shipped sign.

The plugin attaches its icon quad to the sign model's text transform when one
exists. If the model has no `TextMesh`, it derives a front-face position from
the spawned model's renderer bounds and its placement rotation; placing the
quad at the model origin could leave it occluded by the sign. The world-space
quad uses the largest projected rendered surface bounds and preserves the
icon's texture aspect ratio. One build showed no icon because visual cleanup
reset the measured dimensions before mesh creation; that reset is fixed. The
user still saw no icon in the subsequent test, although its log reported a
nonzero surface. A later screenshot showed that always projecting along
TextMesh forward could select the sign's back surface and that the atlas
appeared upside down and pixelated. The current change selects the renderer
bound nearest the TextMesh anchor, orients the quad outward, and adjusts its
UVs. A later render used a cloned atlas copy to attempt smoother sampling, but
Unity reported that the atlas texture was not CPU-readable and rendered a
black square. That clone has been removed; the material now uses the original
atlas texture directly. The latest log showed a 64 x 64 pixel source cell, so
the atlas resolution itself limits detail when enlarged.

The selected key was already encoded in `Write`/`Read`, but Phoenix's
`SegmentEntity.ShouldSave()` returns false by default. The shipped `Sign`
overrides this gate, so `ModIconSign` now requests serialization whenever a
nonempty icon is selected. `MarkDirtyDelayed` schedules a delayed segment save
in the inspected assembly. The build succeeds with zero warnings and errors;
texture rendering and save/reload still require manual verification.
Shader, orientation, UV direction, and networking also need verification.
The current shipped sign uses terrain texture index `44`; the mod uses that
Phoenix value as its static terrain placeholder and lets the plugin draw the
per-instance icon.

## Recommended version 1 shape

1. **Data:** `mods/icon-signs/1` defines `MaddoScientisto.IconSign` and a
   Manufacturer recipe for one Tin Plate, matching the shipped sign's current
   recipe category and cost. Phoenix assigns the numeric IDs.
2. **Entity:** `IconSignsPlugin` registers the new key and creates
   `ModIconSign`, which derives from Phoenix's `MachineEntity`, uses the
   generic `Mod` entity type, and spawns the built-in sign model. The machine
   base is required for Phoenix's registered mod-UI lookup.
3. **Picker:** `IconSignWindow` opens an injected UI Toolkit overlay with a
   searchable, scrollable wrapping grid of all usable atlas entries. Selecting
   a tile passes its stable icon key to `ModIconSign.TrySetIcon`.
4. **Display:** `ModIconSign` attaches an atlas-textured quad to the built-in
   sign text transform and hides the text itself.
5. **Persistence:** `ModIconSign` serializes the selected key as a string,
   returns true from `ShouldSave` when one is selected, and sends it in a
   boolean-prefixed network update. Save/reload and multiplayer behavior still
   need manual verification.

The plugin builds against the installed Phoenix managed assemblies with zero
warnings or errors, and the existing Mods symlink resolves to the rebuilt
package DLL. No game launch or runtime verification has been performed.

## Future hopper mode

Keep hopper-driven display out of version 1. Before implementing it, decide:

- What "attached" means: adjacent face, any neighboring side, or another
  explicit connection.
- What to show when multiple hoppers qualify.
- Whether repeated stacks of the same item are combined into one item/count
  row or shown separately.
- How the display refreshes when hopper contents change, including segment
  unload/reload and multiplayer updates.
- Whether automatic mode takes precedence over the manually selected icon,
  and how a player returns to manual mode.

The future view should remain read-only. It must not take, reserve, or move
items from the hopper.

## Open questions and implementation gates

- Does the Toolkit overlay stay above the quickbar at the user's resolution,
  and does typing `E` in Search leave the picker open and focused?
- Does the Toolkit overlay handle scrolling, search, and selection correctly
  throughout world/UI lifecycle changes?
- Does the quad render on the intended sign face, upright and with acceptable
  quality? The latest change selects the nearer projected renderer bound,
  corrects its orientation and UVs, and smooths point-filtered world sampling;
  it has not yet been tested in-game.
- Does a saved key restore its icon after reload, and does the built-in sign
  network update keep multiplayer clients synchronized?
- What should happen if a saved icon key no longer resolves after a game or
  mod update?

The implementation logs atlas/material failures rather than substituting
another icon. If the HUD document is missing, it reports that and leaves a
legacy-panel error message. If the model has no `TextMesh`, it positions the
quad outside the model's renderer bounds. The user still reported no icon after the measured size was fixed. The latest
log showed a nonzero face, so the current build restores the previously
visible TextMesh anchor and compensates its scale and offset. Verify that the
projected surface size fills the board without covering its frame. Do not
replace the implementation with an XML-only approximation.

## Verification plan

The user must perform the updated game test manually; the assistant did not
launch or control Phoenix. The user has confirmed the Toolkit picker looks
good, but reported that it overlaps the quickbar and typing `E` closes it.
The user confirmed the icon had been visible but extremely small, then reported
that it disappeared after the sizing change. The first log showed a zero-size
quad, traced to cleanup resetting the measured dimensions before mesh
creation. A later log showed a nonzero face while the user still saw no icon.
The latest build restores the TextMesh-anchored placement with compensated
scale and offset, and places the quad on the renderer-bound surface nearest
that anchor. The current orientation, UV, and filtering changes need manual
retesting with the picker.

- Craft the sign through the selected recipe set and place it in a disposable
  single-player world.
- Interact with it and verify that the modern Toolkit overlay opens, the grid
  scrolls, search filters icon names, and selecting a tile closes the picker.
- Confirm that the overlay does not cover the quickbar. Focus Search, type a
  query containing `E`, and verify that the picker stays open and filters
  icons; blur the field and verify normal gameplay input resumes.
- Confirm that the chosen icon fills most of the sign board without covering
  its frame, in the expected orientation, and that selecting another icon
  replaces it.
- Save, reload, and confirm the same icon is restored.
- Check the current game log for entity, UI, atlas, or rendering errors.
- If multiplayer is in scope, verify that another player sees the same
  selection after an update and after joining/reloading.

Do not claim runtime success from assembly metadata or a successful build
alone.

## Research sources and limits

- Installed Phoenix `Default\Data\TerrainData.xml` and
  `Default\Data\ManufacturerRecipes.xml`: shipped sign block and recipe.
- Installed Phoenix `FortressCraftPhoenix_Data\Managed\Assembly-CSharp.dll`:
  current plugin registration signatures, icon-atlas surface, sign state, and
  Machine Toolkit eligibility. REA inspection was static and did not load or
  execute the assembly.
- Workspace references: [general Phoenix modding guide](./fortresscraft-phoenix-modding.md),
  [Storage Crates analysis](./storage_crates.md), and
  [Pinned Recipes analysis](./pinned-recipes.md). Revalidate any parser or UI
  contract against the current assembly before coding.
- `um kb search "FortressCraft Phoenix"` found no shared field note.
- `um scan "FortressCraft Phoenix" --json` identified Steam AppID `1038080`,
  Unity Mono `6000.2.7f2`, and no anti-cheat entry. Its generic Unity loader
  suggestion is not the selected route; use Phoenix's native mod API rather
  than adding another loader.
- GitHub's repository search for `"FortressCraft Phoenix" mod` returned zero
  results: [query](https://api.github.com/search/repositories?q=%22FortressCraft+Phoenix%22+mod).
  This is not a Steam Workshop search and does not establish that no similar
  mod exists.

# Icon Signs for FortressCraft: Phoenix - Feasibility Analysis

**Status:** The mod includes a manual icon picker, persistent upright and
hopper display modes for signs, and an experimental hopper projector with a
plugin-generated translucent blue frustum beam. The latest Phoenix log traced
the picker errors to `FetchEntity` being called on adjacent Air cells. The
shared lookup now checks the live cube against Phoenix's `StorageHopper`
terrain entry or, when present, the optional Rubbish Hopper key before
fetching an entity, and checks below the sign/projector first. Phoenix calls
`OnUpdateRotation` from `NodeWorkerThread` during a sign
rotation, so the override now only updates flags and schedules a Unity update;
it no longer calls Unity component APIs from that worker thread. The sign uses
a horizontal UV correction and matching count-text correction after the user
reported both remained mirrored. The projector now also flips its atlas UVs
horizontally and recreates the count TextMeshes when the displayed amount
changes. The projector
billboard faces the full player-camera direction while keeping world up, and
its smaller outlined count is placed in the lower-right corner. The projector
uses the `Transparent` terrain layer and low-alpha atlas tile 728 for its top.
These visual changes still require the user's manual in-game test.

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
The experimental projector reads an adjacent hopper without changing its
inventory and displays the first item's icon and stack count above an upright,
player-facing billboard and holographic beam.

## Scope

### Icon Sign

- Add one craftable, placeable sign.
- Interacting with it opens a manual icon picker.
- Selecting an icon changes what the sign displays.
- Optional upright mode preserves the sign's horizontal facing while keeping
  its model aligned with world up.
- Optional hopper mode shows the first occupied item from a face-adjacent
  hopper and overlays that stack's amount in a corner. It can only be enabled
  while a hopper touches the sign, and it does not replace the manually
  selected icon.

### Experimental Hopper Holographic Projector

- Add a separate craftable projector with a plugin-generated beam.
- When face-adjacent to a hopper, show the first occupied item slot's icon and
  stack count.
- Keep the projection upright and turn it toward the local player's camera.
- Render a translucent blue, narrow-bottom/wide-top frustum without end caps.
- Show only the first occupied slot; displaying all other slots is out of
  scope for this experiment.

### Future expansion

Show all item types in a hopper and their amounts. The current sign and
projector modes display only the first occupied stack and its amount; showing
every stack would require a multiple-entry display and decisions about
combining repeated item types.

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

For the craftable blocks' own UI icons, the inspected Phoenix loader supports
PNG files in the mod version's `BlockPreview` folder. It uses each filename
stem as an icon key, and `ResearchIconAtlas.Resolve` looks up custom textures
before the built-in atlas. This package now supplies transparent 64x64 PNGs
named `MaddoScientisto.IconSign.png` and
`MaddoScientisto.HopperProjector.png`; the terrain and value entries use the
matching `IconName` keys. `GUITexture` remains the separate terrain-atlas
placeholder. This loader contract is statically verified; the new item icons
still need in-game verification.

This does not yet prove that the atlas contains every icon a player might mean
by "any icon" (for example, icons contributed by other mods), that every entry
is valid for world rendering, or that the atlas resource is ready at every
point in the plugin lifecycle. The selector targets entries present in the
loaded atlas and reports unavailable atlas data rather than silently
substituting an icon.

### Experimental hopper projector route

Static inspection of the installed assembly identified the hopper entity as
`StorageHopper` (`eSegmentEntity.StorageHopper`). Its public
`maItemInventory` field is an `ItemBase[]`. Phoenix also has
`PeekFirstInventoryItem()`, but that method is assembly-internal and cannot be
called from the plugin assembly. Its CIL walks `maItemInventory` from index
zero and returns the first non-null entry; the mod uses the same read-only
scan. `Util.GetIconAndCount` supplies the atlas icon key for that item.

The sign and projector check the six face-adjacent cells, including
neighboring segments, with the cell directly below first and then the other
five faces. Before fetching an entity, the lookup compares the live cube to
the runtime cube ID resolved from Phoenix's `StorageHopper` terrain key. The
installed terrain data places the standard, logistics, mini, cryo,
directional, and ore hoppers in that cube family; these variants share the
`StorageHopper` entity type. If the optional Rubbish Hopper package is loaded,
the lookup also resolves its separate terrain key; its plugin entity derives
from `StorageHopper`, so the projector uses the same read-only inventory scan.
Neither mod has an assembly dependency on the other. If multiple hoppers touch
the object, the first non-empty hopper in that order supplies the item. The
projector display is
initially refreshed from `UnityUpdate`; later low-frequency updates read the
hopper's first item and count into a synchronized pending snapshot, which
`UnityUpdate` applies to the Unity visuals. The amount-label root stays active
while its TextMesh strings are updated, and its count TextMeshes are recreated
when the amount changes. The display is not stored separately from the hopper's
contents.
Saved sign hopper mode clears its runtime item cache and now triggers a
one-shot inventory refresh from `UnityUpdate` after its data and model are
available, with low-frequency updates continuing to track later inventory
changes. The
billboard uses
`WorldScript.instance.localPlayerInstance.PlayerCamera` and world-up
orientation, so it remains upright while turning toward the player. These are
static code/API findings; they do not prove the visual result or update timing
in a running game.

The projector terrain entry sets `hasObject` true but omits `ObjectName`, so
Phoenix treats its voxel as object-backed without requesting a built-in sign
model. It retains `isSolid=false` and `isPassable=true`, matching the
selection-relevant flags on the icon sign. `ModHopperProjector` creates an
empty anchor at Phoenix's `WorldFrustrum.GetCoordsToUnity(x, y, z)` position
plus the half-cell offset. This matches the installed
`SpawnableObjectManagerScript.InstantiateObject` path, which adds
`(0.5, 0.5, 0.5)` before handing the position to `TryFinishSpawn`. The beam is
parented to that anchor, starts 0.75 units below its center, and is 0.25 units
tall, putting its top at the block bottom; the icon's lower edge sits 0.04
units above the beam top. The projector terrain entry uses the `Transparent` layer and Atlas1 tile 728,
a low-alpha terrain-atlas tile not referenced by the installed terrain data,
instead of the visibly textured tile 192. Static inspection of the shipped
atlas found tile 728's alpha channel has a maximum value of 65/255; whether it
is visually absent in-game remains unverified. The beam stays world-upright
while the icon billboard faces the local player camera with world up. When no
item is found, the plugin logs
whether no adjacent hopper was found or all adjacent hoppers were empty.
These assembly and source-code facts verify the configured placement math;
beam rendering, transparency, visual alignment, and in-game occlusion still
require manual testing.

Static inspection of the installed Phoenix `CubeHelper.IsCubeSelectable`
shows it accepts a cube with `hasObject=true` before falling back to the
`isSolid` test. `PlayerBlockPicker.PickBlock` then resolves the entity at the
selected voxel with `Segment.SearchEntity`. This is the better fit for the
projector: the object-backed voxel is targetable without creating the visible
solid terrain cube from the previous workaround, and `isPassable=true` is
retained for player traversal. No separate Unity collider is involved in this
picker path. The user confirmed that Build Gun removal clears the projector's
visual; player traversal has not been separately confirmed.

When no item is found, whether because adjacent hoppers are empty or no hopper
is present, the projector keeps the blue beam visible, hides the item quad, and
displays `x0`. The user confirmed in-game that this marker remains visible with
no adjacent hopper.

Static inspection of Phoenix's `EntityManager.DeleteEntity` shows it invokes
`CleanUp` and `OnDelete`, clears `mWrapper` when present, then removes the
entity; it does not call `DropGameObject`. The projector's anchor is a separate
Unity object rather than `mWrapper`, so its existing `DropGameObject` override
could not clean up the hologram when the voxel was destroyed. The projector
now queues cleanup from `OnDelete` for the plugin's Unity `Update` callback,
and ignores later spawn/update requests. The user confirmed that removing the
projector clears the hologram. Player traversal and detailed log results were
not reported.

The latest `Player.log` recorded
`UnityException: Internal_CreateGameObject can only be called from the main
thread` during segment rendering. The stack was
`SegmentMeshRenderer.RenderSegment` →
`SegmentEntity.RequestGameObject` →
`ModHopperProjector.SpawnGameObject` →
`EnsureAnchor`, where `new GameObject` ran on the render worker. The override
now only marks the projection for refresh and requests Unity/low-frequency
updates; anchor and mesh creation is deferred to `UnityUpdate`. The plugin
builds, and the user later confirmed the projector works in-game. The user did
not separately report whether the log contained this exception.

The recurring projector refresh now reads adjacent hopper contents during
`LowFrequencyUpdate` but only publishes the item key, count, or empty-state
message there. `UnityUpdate` consumes that snapshot and updates the atlas mesh,
renderers, and count label on Unity's main thread. The count label is briefly
deactivated while its text is rewritten, then reactivated; count changes are
logged once to help distinguish a stale hopper read from a visual update
failure. This is a thread-affinity fix based on static inspection; the updated
polling behavior still needs the user's manual in-game test.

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
The panel also adds UI Toolkit toggles for upright and hopper modes. The
hopper toggle is disabled unless a face-adjacent hopper is found; if an
already-enabled mode loses its hopper, the toggle remains enabled so it can be
turned off. Enabling the mode is checked again by the entity.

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
the atlas resolution itself limits detail when enlarged. The user later
reported that the icon still appeared on the back; the current implementation
positions it opposite the TextMesh forward direction and rotates the quad to
face outward from that side. This correction still needs manual verification.

The latest upright-mode implementation uses the built-in sign TextMesh's
face-relative rotation to align the sign face with world up while preserving
its horizontal heading; the previous root-forward-only approach did not
produce the user's expected visible result. In hopper mode, a separate
world-space TextMesh overlays the current stack size at the icon's lower-right
corner. Low-frequency hopper reads now publish a synchronized snapshot for
`UnityUpdate` to apply, rather than modifying Unity visuals from the callback.
The label TextMeshes are recreated when the stack amount changes because
in-place text changes did not refresh reliably. These changes still need the
user's manual confirmation.

The selected key was already encoded in `Write`/`Read`, but Phoenix's
`SegmentEntity.ShouldSave()` returns false by default. The shipped `Sign`
overrides this gate, so `ModIconSign` requests serialization whenever an icon
or either mode is selected. Version 1 appends the two mode booleans to the
icon-only version 0 payload, preserving old saves. `MarkDirtyDelayed`
schedules a delayed segment save in the inspected assembly. Mode persistence,
texture rendering, and networking still require manual verification.
The current shipped sign uses terrain texture index `44`; the mod uses that
Phoenix value as its static terrain placeholder and lets the plugin draw the
per-instance icon.

## Implemented package shape

1. **Data:** `mods/icon-signs/1` defines unique keys for the sign and projector
   and recipes in the existing `ManufacturerRecipes.xml` set. Phoenix assigns
   the numeric IDs.
2. **Entity dispatch:** `IconSignsPlugin` obtains both runtime cube IDs from
   their `TerrainDataEntry.CubeType` records and dispatches to the corresponding
   entity.
3. **Sign:** `ModIconSign` retains the manual picker and world-space display,
   with versioned persistence and network updates for the icon and both modes.
4. **Projector:** `ModHopperProjector` creates a model-free anchor using
   Phoenix's world-frustum coordinate conversion, scans adjacent
   `StorageHopper` entities, reads the first non-null public inventory-array
   entry, and displays its atlas icon and stack count above a plugin-generated
   blue frustum. The beam starts at block-bottom height and is 0.25 blocks tall.
   `HopperInventoryLookup` shares the read-only hopper scan.

The plugin builds against the installed Phoenix managed assemblies with zero
warnings or errors, and the existing Mods symlink resolves to the rebuilt
package DLL. The user must still verify upright orientation, the hopper amount
label, and the projector in-game.

## Future multi-item hopper display

The first projector experiment shows the icon and amount for only the first
occupied slot. Before expanding it to all hopper contents, decide:

- Whether repeated stacks of the same item should be combined.
- How to arrange multiple projected icons without obscuring one another.
- Whether the low-frequency refresh is responsive enough in practice.
- How to handle multiplayer update timing and unloaded neighboring segments.

The future view should remain read-only. It must not take, reserve, or move
items from the hopper.

## Open questions and implementation gates

- Does the Toolkit overlay stay above the quickbar at the user's resolution,
  and does typing `E` in Search leave the picker open and focused?
- Does the Toolkit overlay handle scrolling, search, and selection correctly
  throughout world/UI lifecycle changes?
- Does the quad render on the intended sign face, upright, not horizontally
  mirrored, and with acceptable quality? It offsets opposite the built-in
  TextMesh's forward direction, rotates the quad outward, and applies a
  horizontal UV correction; it has not yet been tested in-game.
- Does upright mode keep the actual sign face vertical while preserving its
  horizontal heading after using Phoenix's rotation button, and can hopper
  mode be enabled only when the sign touches a hopper?
- Does the hopper amount label render as readable white text with a black
  outline in the icon's lower-right corner, track stack-size changes, and stay
  hidden in manual mode?
- Do the icon and both mode settings restore after reload, and does the
  network update keep multiplayer clients synchronized?
- Does the projector find each installed hopper variant across segment
  boundaries, prefer the hopper directly below, update its icon and count when
  the first occupied slot changes, and render the transparent beam without
  occluding its billboard? Does the beam top meet the block bottom, and does
  the transparent terrain layer with low-alpha tile 728 remove the unexpected
  top-down artifact?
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
The user then reported that the icon was on the sign's back. The latest build
places the quad opposite the TextMesh forward direction, uses Phoenix's current
rotation flags for upright heading, and applies a horizontal UV correction.
The orientation and placement changes need manual retesting with the picker.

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
- Enable upright mode on a tilted placement, use the rotation button, and
  verify there is no console exception, the sign stays upright, changes
  horizontal heading, and keeps its icon and amount text readable.
- Verify hopper mode is disabled when no hopper touches the sign, enabled for
  each installed hopper variant, and shows the first occupied item and its
  amount from the hopper below before checking other faces. Change that stack's
  amount and verify the corner label updates. Remove the hopper and verify
  that the mode can still be switched off and the manual icon returns.
- Save, reload, and confirm the icon and both mode settings are restored.
- With saved hopper mode enabled, confirm the first hopper item's icon and
  amount appear immediately after reloading, without toggling the setting.
- Craft the Hopper Holographic Projector, place it face-adjacent to a hopper,
  and verify there is no sign model, the blue beam's top aligns with the
  block's bottom and it is one-quarter block tall, and the first occupied
  item's icon and amount appear above it, and confirm the icon is not mirrored
  horizontally. Change the stack size more than once and verify the smaller
  count updates in the lower-right corner each time. Check the projector from
  above for an unexpected top-face texture.
  Move around it and confirm the projection stays upright and turns toward
  the player. Change the hopper's first occupied slot and then empty the
  hopper; confirm the icon updates and disappears respectively. If the
  projector remains invisible, record its new log state (no adjacent hopper,
  empty adjacent hopper, asset error, or successful display) for diagnosis.
- Check the new game log for entity, UI, atlas, rendering, or repeated
  sign-face errors.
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

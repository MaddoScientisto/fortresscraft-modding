# Replace Tool mod log

## Route and scope

Use Phoenix's native versioned mod package for the item, recipe, and icon,
with a sibling native plugin for a hotkey-switched replacement mode. The
current design uses F8 while the item is in ordinary inventory, requests
Phoenix's handheld scanner, and displays the options on a scanner clone.
Replacement areas cycle through 1x1, 3x3, and 5x5, with a filtered
Construction Paste cosmetic picker.

## Static evidence

- Target: FortressCraft: Phoenix 1.03c. The inspected `Assembly-CSharp.dll`
  SHA-256 is
  `b3eff0cff3e6132d3af68f25abab2636daea265e7150fc1db5bf1a2f49f04463`;
  MVID `1f50d8de-a9f8-43bd-a3ff-2644082f0576`.
- Mod `Xml\Items.xml` uses `OverrideItemEntry[]` with the
  `ArrayOfItemEntry` / `ItemEntry` XML names. The earlier custom item-action
  prototype is superseded; the current item is an inventory ownership key
  for the F8 mode.
- The active native tool is tracked by static
  `WeaponSelectScript.meActiveWeapon`; `SetNextWeapon(eWeaponType)` is public
  static, and the enum value is `eHandheldScanner`. The enum cannot be
  extended, so the mod mode is plugin-managed. F8 was absent from the
  inspected Phoenix default input catalogue.
- `LocalPlayerScript.mPlayer.mInventory.GetItemCount(itemId)` gates the mode
  on possession of the tool. `PhoenixInput.GetButtonDown` provides the
  logical `PrimaryTool`, `SecondaryTool`, and `Pick` actions used for mouse
  and controller behavior.
- The display hierarchy is Unity prefab data and remains unverified at
  runtime. The plugin clones `WeaponSelectScript.HandheldScanner`, disables
  its behaviors, hides the original during the mode, and searches the clone
  for a child containing `screen` or exactly named `Scanner Text` for the
  added text.
- `PlayerBlockPicker` exposes the selected segment, voxel coordinates, cube
  type/value, selected face coordinates, and selected entity.
  `PlayerBuilder.TryDigExpectedBlock(Segment,long,long,long,ushort)` is
  non-public; `IsBuildActionProtectedByBase(long,long,long)` is private.
  The plugin locates both exact Phoenix 1.03c signatures through reflection.
  `BuildPermissionScript.instance` exposes `CanIDelete` and `CanIBuild`;
  `IsResource`, static `TerrainData.hasEntity`, and
  `CubeHelper.IsMultiBlockMachine` provide further exclusions.
- Candidate terrain is drawn from loaded `TerrainData` and matching
  `CraftingManager` recipes. The picker restricts entries to visible
  Decoration terrain without ore/resource, entity, or machine backing, and a
  field-craftable recipe whose positive costs are only
  `ConstructionPaste`. Icon UVs use the `ResearchIconAtlas`; Icon Signs'
  picker is coupled to sign state, so no shared library was added.
- The Truss placement recipe in the installed Phoenix data uses 2
  `ConstructionPaste`. The replacer always consumes the selected
  paste-only placement recipe per changed cell through
  `CraftingManager.AttemptToCraft`, independently of its one-Tin-Bar crafting
  recipe. The non-public
  `CraftingManager.CheckInventoryResources(CraftData,PlayerInventory,int)`
  is invoked through reflection to preflight the entire eligible area.
- `PlayerBuilder.BuildImmediate(long,long,long,ushort,ushort)` queues the
  destination terrain and returns no success result. After a successful
  expected-block dig and recipe charge, the plugin watches the segment for
  the destination before delivering a break yield.
- `TerrainData.GetCubeDropType(ushort, ushort)` returns an `ItemBase` and
  resolves the terrain/value `TypeDroppedOnDig`, `ItemDroppedOnDig`, and
  `QuantityDroppedOnDig` data. The inspected `PlayerBuilder.BuildOrDelete`
  path also drops one Construction Paste for `Decoration` and a
  `GenericPipe` stack with its value reduced modulo four.
- The plugin preflights the complete yield with
  `PlayerInventory.GetReceiveCapacity(ItemBase)`. It adds the stack only when
  it fits; otherwise it uses the generic
  `ItemManager.instance.DropItem(ItemBase, ...)` path at the replaced voxel.
  A ten-second destination-confirmation timeout withholds the yield.

## Asset and verification

The generated scanner/replacement icon source is stored under
`..\replace-tool-assets\gen`; only the fitted icon is inside the mod package.
It is fitted to a transparent 64x64 `BlockPreview` PNG. The item,
one-Tin-Bar recipe, icon key, and manifest ID use the same
`MaddoScientisto.ReplaceTool` prefix.

The Release plugin build succeeded against the installed Phoenix managed
assemblies with zero warnings and errors. Required package files, the manifest
and recipe XML, the one-`TinBar` recipe cost, and the 64x64 transparent icon
were verified. Phoenix's base `RecipeSets.xml` lists
`ManufacturerRecipes.xml`, and its base item data contains `TinBar`.
The canonical local Mods-root entry now exists as a directory symlink to the
workspace package root; the manifest, plugin DLL, XML, and icon were verified
through that link.

## F8 redesign status

- Replaced the old custom-item-action UX with an F8 hotkey mode. The tool is
  usable only while present in ordinary inventory; switching to mode requests
  the handheld scanner and restores the previous native weapon on exit.
- Implemented a clone of the handheld scanner, a Toolkit cosmetic picker, and
  logical Phoenix controls. Picker choices are decorated terrain whose
  field-craftable recipe is Construction Paste-only.
- Implemented exact-match 1x1/3x3/5x5 face-parallel replacement, whole-area
  resource preflight, per-cell recipe charging, base-protection checks, and
  delayed delivery of Phoenix's break yield.
- The plugin Release build passed against the inspected Phoenix managed
  assemblies with zero warnings and errors. The existing local symlink still
  points to this workspace package.
- No game was launched or controlled for this redesign. Scanner display
  placement, input/inversion, world mutation, paste consumption, returned
  blocks, and current `Player.log` status all require the user's manual test.

## 2026-12-24 - Fix world-load thread exception

- The user-run `Player.log` showed `UnityException: FindObjectsByType can only
  be called from the main thread`, with the call path
  `ReplaceToolPlugin.LowFrequencyUpdate` -> `ModManager.SendLowFrequencyUpdate`
  -> `LowFrequencyThread.DoThreadedUpdate`.
- Moved scanner lookup/display polling and pending-replacement checks to the
  plugin's Unity `Update` callback, throttled to 250 ms. The worker-thread
  `LowFrequencyUpdate` override was removed.
- Rebuilt the Release plugin against the installed Phoenix assemblies with
  zero warnings or errors. The fix still needs a fresh user-run world load;
  replacement behavior remains unverified.
- The same log's `NetworkTeleporter` segment-state error comes from
  `DiskSerialiser`/`NetworkTeleporterMod` while loading saved cube data, not
  from this plugin. No game files or saves were modified.

## 2026-12-24 - Correct scanner display probe

- The next user-run log showed the scanner's renderer names, including
  `Scanner Text`, but no transform name containing `screen`. The old strict
  probe emitted a Replace Tool error.
- The probe now accepts an exact `Scanner Text` child as well as names
  containing `screen`. An unresolved/ambiguous target is a warning, not an
  error, and does not block replacement use.
- Rebuilt the Release plugin with zero warnings or errors. The display target
  and orientation still need visual confirmation in a fresh game run.

## Picker pointer, mouse selection, and area preview

- The user confirmed the redesigned tool loads and `SecondaryTool` opens the
  picker, but the cursor was not visible so cosmetics could not be selected.
- Added Phoenix's `UIRules.ShowCursor` while the picker is open. Phoenix's UI
  manager applies cursor visibility and lock state from UI rules, and removing
  the picker rules restores the prior cursor state.
- Converted cosmetic tiles to clickable UI Toolkit buttons and added a Close
  button. Clicking a tile selects that cosmetic; the logical Primary Tool
  action remains available for controller/highlight selection. Picker input
  continues to allow F8 exit while the cursor is shown.
- Mouse wheel up/down now cycles area size; logical `Pick` remains the
  controller-compatible size action and picker navigation input.
- Added a shared-candidate area preview using Phoenix's
  `mPlayerFrustrum.GetCoordsToUnity` transform and a transparent, outlined
  cube mesh. It omits invalid, non-matching, unavailable, and protected cells,
  and is hidden while the picker is open. The preview does not preflight
  Construction Paste availability.
- Updated item/recipe hints and the README/spec acceptance checks.
- Release build and manual test are pending; do not treat the pointer or
  preview as runtime-verified until the user tests them in Phoenix.

## 2026-12-24 - Broaden source terrain eligibility

- The latest user-run `Player.log` shows the call path
  `PrimaryTool` -> `ReplaceArea`, followed by repeated source-gate rejection.
  The old diagnostic said to aim at a `Decoration` block; the log contains no
  selected cube type/value, so it does not prove which combined condition
  rejected the target.
- Removed the source-only `MaterialCategories.Decoration` requirement. The
  source now must be non-entity-backed, non-resource, non-machine terrain and
  pass Phoenix's `BuildPermissionScript.CanIDelete` check. Destination picker
  entries remain filtered to paste-only `Decoration` cosmetics.
- Static inspection of the installed Phoenix 1.03c CIL shows `CanIDelete`
  checks special block/value cases and `TerrainData.GetHardness`, not the
  `Decoration` category.
- Added one log when area size changes and a log when the preview's exact-match
  candidate count or area size changes. This distinguishes an input-cycle
  failure from a correctly configured larger area containing only one
  matching cell.
- Release build and user retest are pending. The latest log established that
  input dispatch works, but did not show whether the area mode changed or
  identify the aimed block.

## Break-yield returns and colored scanner status

- Replaced wholesale return of the removed terrain cube with Phoenix's
  `TerrainData.GetCubeDropType` result. Positive configured item/cube drops
  preserve their type and quantity; the Build Gun's Decoration paste drop
  and `GenericPipe` value-normalization cases are mirrored when the helper
  yields no positive stack. Blocks with no break yield return no item.
- The complete result is preflighted with `PlayerInventory.GetReceiveCapacity`.
  It is inserted only if it fits; otherwise `ItemManager.instance.DropItem`
  drops the full result at the replaced cell. The preflight avoids a
  partial-insert-plus-full-drop duplication path.
- The scanner text now displays the live Construction Paste inventory count
  in amber. The area size and selected cosmetic value are green; rich text is
  enabled on the scanner's `TextMesh`.
- Static API contracts were checked against the installed Phoenix 1.03c
  `Assembly-CSharp.dll` and shipped `TerrainData.xml`. The Release plugin
  build passed with zero warnings and errors. No runtime test was performed
  for break-yield delivery or scanner colors; keep these pending until the
  user verifies them in Phoenix.

## 2026-12-24 - Fix Construction Paste display lookup

- The latest user-run `Player.log` showed Replace Tool registration aborting
  because `Initialize` queried `ItemEntry.GetIDFromKey("ConstructionPaste")`
  and threw when it returned no item ID. That key identifies a terrain entry,
  not an `ItemEntry`, so the exception prevented the whole plugin from
  registering.
- Removed the paste lookup from plugin initialization. After the cosmetic
  catalog is available, the runtime resolves the Construction Paste
  `TerrainDataEntry` and its default cube value; the display count now uses
  `PlayerInventory.GetCubeTypeCountValue` for that cube type/value. Missing
  terrain data is reported as a catalog error instead of aborting mod
  registration.
- The Release build succeeded with zero warnings and errors. A fresh
  user-run world load is still required to verify the new
  `[ReplaceTool] Registered F8 mode` log and paste count. No game was launched
  or controlled here.

# Icon Signs Mod Log

## 2026-12-24 - Fix stale count meshes and sign back-face placement

- The user confirmed that the projector label still appeared stale and the
  sign icon was on its back. The current log shows changing hopper counts
  reaching the projector apply path, so the stack read itself was updating.
- Recreate the projector and sign count-label TextMeshes when their displayed
  count changes. Route the sign's recurring low-frequency hopper read through
  a synchronized snapshot for `UnityUpdate` to apply instead of touching its
  Unity visuals in the low-frequency callback.
- Place the sign overlay opposite its built-in TextMesh forward direction and
  rotate the quad outward. Manual in-game verification is pending.

## 2026-12-24 - Correct projector icon orientation and count refresh

- The user reported that the projector sprite was mirrored and its visible
  amount stayed stale when the hopper stack changed.
- The projector now requests the same horizontal atlas-UV correction as the
  icon sign. The latest local log records successive `x9`, `x8`, and `x7`
  counts for a projector, showing that changing stack data reaches
  `UpdateAmountLabel`; this does not prove the rendered text changed. Keep the
  amount-label root active while rewriting its TextMesh strings so the text is
  updated on enabled renderers.
- Validation: the plugin builds against the installed Phoenix assemblies with
  zero warnings and errors.
- Manual in-game verification is still required for both the icon orientation
  and visible count refresh.

## 2026-12-23 - Force and trace projector counter refreshes

- The user reported that the old amount remained visible after emptying a
  hopper. The current log shows an empty-hopper snapshot reaching
  `ApplyProjection`/`UnityUpdate`, but it does not record the counter value.
- The amount-label root is now briefly disabled while the `TextMesh` contents
  are rewritten, then re-enabled to force a render refresh. A de-duplicated
  log reports each displayed amount change, including `x0`, to make the next
  test distinguish a stale data read from a stale label.
- Validation: `dotnet build mods/icon-signs-plugin/IconSigns.Plugin.csproj
  -p:FortressCraftPhoenixManagedDir=<Phoenix Managed directory> --no-restore`
  succeeded with zero warnings and errors. Manual in-game verification is
  pending.

## 2026-12-23 - Hand off projector refresh data to UnityUpdate

- The projector's low-frequency callback had called `RefreshProjection`
  directly, including Unity mesh, renderer, and text operations. Static
  inspection of the installed Phoenix assembly showed
  `LowFrequencyThread.DoThreadedUpdate` invokes
  `SegmentUpdater.LowFrequencyUpdate`, so this visual work could run off the
  Unity main thread.
- Split the refresh: `LowFrequencyUpdate` reads the adjacent hopper's first
  item, icon key, count, and empty/no-hopper state, then publishes a
  synchronized snapshot and requests a Unity update. `UnityUpdate` consumes
  that snapshot and applies all projector visuals. The initial refresh remains
  in `UnityUpdate`.
- Validation: `dotnet build mods/icon-signs-plugin/IconSigns.Plugin.csproj
  -p:FortressCraftPhoenixManagedDir=<Phoenix Managed directory> --no-restore`
  succeeded with zero warnings and errors. The user still needs to verify
  hopper updates in-game manually.

## 2026-12-21 - Add custom block preview icons

- Generated original artwork for the Icon Sign and Hopper Holographic
  Projector, then used `um sprite fit --size 64x64 --smooth` to produce
  transparent, game-sized PNGs under the package's `BlockPreview` folder.
- Static inspection of `ModManager.LoadBlockPreviewIconData` confirms Phoenix
  indexes these PNGs by filename stem; `ResearchIconAtlas.Resolve` checks that
  custom-key dictionary before the built-in atlas. Added matching `IconName`
  keys to both terrain entries and their value entries. `GUITexture` remains
  the terrain-atlas placeholder.
- Validation: both PNGs report 64x64 dimensions and retain transparency;
  in-game icon display still needs manual verification.

## 2026-12-21 - User confirms projector cleanup and missing-hopper marker

- The user tested the latest build in-game and reported that it works.
- Build Gun removal clears the projector's separate hologram, and a projector
  with no adjacent hopper remains locatable with its blue beam and `x0` marker.
- This confirms the `OnDelete` cleanup queued to the plugin's Unity `Update`
  callback and the no-hopper visual state in this game build. Player traversal
  and detailed `Player.log` results were not reported.

## 2026-12-21 - Clean up deleted projectors and show missing-hopper marker

- The user reported that destroying a projector voxel left its hologram behind.
  Static inspection of the installed Phoenix `EntityManager.DeleteEntity`
  path shows it calls `CleanUp` and `OnDelete`, clears `mWrapper` if present,
  and removes the entity without calling `DropGameObject`. The projector's
  visual anchor is separate from `mWrapper`, explaining why its existing
  `DropGameObject` cleanup was skipped.
- The projector now queues cleanup from `OnDelete`; the plugin drains the
  thread-safe queue in its Unity `Update` callback, where Unity object
  destruction is safe. Spawn and update callbacks ignore an already-deleted
  projector.
- A projector with no adjacent hopper now keeps the blue beam visible, hides
  the item quad, and displays the outlined `x0` marker, making it easier to
  locate and remove.
- Validation: plugin build succeeded with zero warnings and errors;
  `git diff --check` passed. No game launch or runtime verification was
  performed; manually retest build-gun removal, the no-hopper marker, and the
  game log.

## 2026-12-21 - Defer projector spawn from render worker

- The latest `Player.log` showed a startup render-thread failure:
  `UnityException: Internal_CreateGameObject can only be called from the main
  thread`. `SegmentMeshRenderer.RenderSegment` called
  `SegmentEntity.RequestGameObject`, which reached
  `ModHopperProjector.SpawnGameObject` and its `EnsureAnchor`/`new GameObject`
  path on the worker thread.
- `SpawnGameObject` now only marks projection refresh and scheduling flags.
  `UnityUpdate` creates the anchor and meshes on the main thread, then queues
  the low-frequency hopper refresh.
- The same log also contained XR runtime-unavailable messages and a TLS
  certificate error while posting the crash report; neither appears in the
  projector exception stack.
- Validation: plugin build succeeded with zero warnings and errors;
  `git diff --check` passed. No game launch or runtime verification was
  performed; the user must retry startup and check for the render-thread
  exception.

## 2026-12-21 - Use object-backed projector selection

- The user reported that the `isSolid=true` targeting workaround rendered a
  separate terrain cube, and removing it left the projector visual behind.
- Replaced that workaround with the icon sign's selection-relevant terrain
  flags: `hasObject=true`, `isSolid=false`, and `isPassable=true`. The
  projector still omits `ObjectName`, so it does not spawn a sign model.
- Static inspection of the current Phoenix picker shows
  `CubeHelper.IsCubeSelectable` accepts object-backed cubes, and
  `PlayerBlockPicker.PickBlock` resolves the entity at the selected voxel with
  `Segment.SearchEntity`. This should target the projector entity without
  producing a solid terrain cube; removal and visual cleanup need the user's
  manual confirmation.
- Validation: terrain XML parsed and asserted the projector's object-backed,
  non-solid, passable flags; `git diff --check` passed. No game launch or
  runtime verification was performed.

## 2026-12-21 - Keep empty projector visible and make it selectable

- An empty adjacent hopper now leaves the blue beam visible, hides the item
  quad, and displays `x0`. A projector with no adjacent hopper still hides its
  projection.
- Static inspection of Phoenix's `PlayerBlockPicker` and `CubeHelper` found
  that the build-gun picker selects voxel cells through
  `CubeHelper.IsCubeSelectable`, which uses the terrain solid flag for this
  mod cube. The projector now sets `isSolid=true` while retaining
  `isPassable=true`, making the voxel targetable without marking it as
  player-blocking; no separate Unity collider is needed for this picker path.
- Validation: plugin build succeeded with zero warnings and errors; terrain
  XML parsed and asserted the sign remains non-solid while the projector is
  solid/selectable and passable; `git diff --check` passed. No game launch or
  runtime verification was performed. Manually test empty-hopper `x0`,
  build-gun removal, and player traversal.

## 2026-12-21 - Fix worker-thread rotation and billboard labels

- The fresh `Player.log` traced the first-rotation exception: Phoenix invokes
  `ModIconSign.OnUpdateRotation` from `NodeWorkerThread`; the override called
  `ApplyUprightOrientation`, which called `GetComponentsInChildren` and raised
  Unity's main-thread-only `GetComponentsInternal` exception. The callback now
  only calls the native base method and marks Unity work pending; the existing
  main-thread `UnityUpdate` path applies the upright transform.
- The user's latest screenshot still showed the sign icon/count mirrored. The
  icon now uses a horizontal UV flip, and count TextMeshes use a horizontal
  scale correction with left alignment so the label remains anchored at the
  bottom-right.
- The projector billboard now uses the full player-camera direction with
  world up, rather than flattening the direction and appearing like a top-down
  surface from elevated views. Its count label is smaller, horizontally
  corrected, and anchored at the bottom-right.
- Moved the projector terrain entry to Phoenix's `Transparent` layer so its
  low-alpha top tile can blend instead of rendering as an opaque primary
  terrain face. The top-down appearance and both visual orientation fixes
  still require the user's manual test.
- Validation: plugin build succeeded with zero warnings and errors;
  `TerrainData.xml` and `ManufacturerRecipes.xml` parsed successfully;
  `git diff --check` passed. No game launch or runtime verification was
  performed.

## 2026-12-21 - Follow sign rotation and add projector stack count

- The sign previously cached its model rotation at spawn and selected whichever
  renderer-bound face was nearest the TextMesh anchor, then conditionally
  flipped the icon UVs. This could overwrite later Phoenix rotation-button
  changes and mirror the displayed face. Upright orientation now derives the
  base quaternion from the current `mFlags` via
  `SegmentCustomRenderer.GetRotationQuaternion`; the sign displays on the
  authored TextMesh forward face with no horizontal UV flip.
- Added the projector's outlined `x<count>` label, using
  `ItemManager.GetCurrentStackSize`. The label is refreshed alongside the
  projection even when the item icon key is unchanged, and hidden when the
  hopper is empty.
- Phoenix `TerrainUVCoord` lays out the terrain atlas in 28-by-28 cells of
  128-by-128 pixels with 9 pixels of bleed. Atlas tile 192 contains visible
  detail; tile 728 is the lowest-alpha candidate inspected (maximum alpha
  65/255) and is not referenced by the installed `Default\Data\TerrainData.xml`.
  The projector top now uses tile 728 to minimize the top-down artifact;
  whether it is visually absent still needs manual testing.
- Validation: plugin build succeeded with zero warnings and errors;
  `TerrainData.xml` and `ManufacturerRecipes.xml` parsed successfully;
  `git diff --check` passed. No game launch or runtime verification was
  performed.

## 2026-12-21 - Correct icon orientation and projector placement

- Inverted the sign-face horizontal UV flip to address the reported left-right
  mirrored icon. Upright orientation now rejects non-finite or near-zero
  projected directions before `Quaternion.LookRotation`, replacing the
  ineffective `Mathf.Epsilon` threshold.
- Saved hopper mode now schedules a one-shot inventory refresh from
  `UnityUpdate` after load or model respawn. The low-frequency refresh remains
  active to track later hopper changes.
- Moved the projector beam down 0.25 units: its 0.25-unit height now puts the
  beam top at the projector block's bottom. The icon remains 0.04 units above
  the beam top.
- Changed only the projector terrain's top texture from index 44 to 192.
  Phoenix uses 192 in shipped transparent machinery entries, but the absence
  of a top-down artifact still needs runtime verification.
- Validation: plugin build succeeded with zero warnings and errors;
  `TerrainData.xml` parsed with projector `TopTexture=192`; `git diff --check`
  and whitespace validation passed. No game launch or runtime verification
  was performed.

## 2026-12-21 - Model-free projector and sign rendering corrections

- The user reported that the projector beam should start at the block bottom
  and be one-quarter block tall, that the projector must not use a sign model,
  that the upright sign icon is inverted, and that the hopper count is an
  unreadable white artifact.
- Removed the projector's `Sign` spawn call. Its terrain entry now sets
  `hasObject` to false and omits `ObjectName`; the plugin creates an empty
  anchor and attaches only the beam and icon. The anchor position follows the
  installed spawn path: `WorldFrustrum.GetCoordsToUnity(mnX, mnY, mnZ)` plus
  `(0.5, 0.5, 0.5)`. `SpawnableObjectManagerScript.InstantiateObject` uses this
  conversion and half-cell offset before passing the position to
  `TryFinishSpawn`.
- The beam starts 0.5 units below the anchor center, is 0.25 units tall, and
  tapers from radius 0.06 to 0.18. The icon's lower edge sits 0.04 units above
  the beam top.
- Upright sign mode now disables the prior vertical atlas flip. The count
  label uses Unity's built-in Arial font when available (falling back to the
  sign font), explicitly shares the font material, uses a smaller character
  size, and adds a black TextMesh outline.
- Validation: the plugin build succeeded with zero warnings and errors;
  `TerrainData.xml` parsed successfully and `git diff --check` passed. No game
  launch or runtime verification was performed; the user must manually check
  the projector placement, sign orientation, and outlined count.

## 2026-12-21 - Upright face, hopper count, and projector refresh

- The user reported that upright mode did not visibly rotate the sign. The
  transform now derives its orientation from the built-in sign TextMesh face
  rather than assuming the model root's forward axis is the display normal.
  The face is aligned to world up while preserving its horizontal heading,
  and the orientation is reapplied during Unity updates. The generated amount
  TextMesh is excluded from sign-face discovery.
- Hopper mode now overlays `x<count>` in the icon's lower-right corner, using
  `ItemManager.GetCurrentStackSize`. The label is hidden outside hopper mode
  and whenever no hopper icon is being rendered.
- The previous projector path refreshed only during low-frequency entity
  updates and silently hid its visuals when no item was found. It now tries
  the initial projection from `UnityUpdate` as well, keeps low-frequency
  refreshes for inventory changes, and emits de-duplicated state messages for
  no adjacent hopper versus an empty adjacent hopper.
- The latest crash dump records an access violation (`0xC0000005`, attempted
  read at `0x608`) in `UnityPlayer.dll`. The captured stack contains Unity and
  Windows runtime addresses but no Vulkan/NVIDIA driver address; Vulkan and
  Steam overlay modules were loaded. This does not establish whether the
  graphics backend contributed indirectly, nor whether the mod caused the
  Unity fault. No in-game reproduction was performed.
- Validation and manual verification are pending for this change.

## 2026-12-21 - Filter and prioritize hopper lookup

- The user's latest `Player.log` traced the UI spam to
  `HopperInventoryLookup.TryGetAdjacentHopper`: `FetchEntity(StorageHopper)`
  was called on Air cells during `RefreshModeControls`, and Phoenix reported
  each miss as an error. The lookup now resolves the built-in
  `StorageHopper` cube ID from terrain data and checks `Segment.GetCube`
  before calling `FetchEntity`.
- Reordered the shared six-face scan to check below first, then the other five
  directions. Phoenix's installed `TerrainData.xml` places the storage, mini,
  logistics, cryo, directional, and ore variants under the same `StorageHopper`
  cube entry and entity type, so the guard includes those variants without
  probing unrelated cells.
- The log contained no projector display message, so it did not confirm that
  an adjacent hopper item was found. The projector and sign now share the
  corrected lookup, but its actual rendering still needs the user's test.
- Validation: plugin build succeeded with zero warnings and errors. I did not
  launch the game after this fix; the user must reopen the picker and test
  hopper variants and the projector while checking a fresh `Player.log`.

## 2026-12-21 - Sign modes, hologram beam, and console errors

- The current `Player.log` contained six sign-face sizing errors stating that
  the sign model had no renderer. The old refresh path attempted face sizing
  even before an icon was selected and reported missing renderer data through
  `Debug.LogError`, which Phoenix promoted to an error report. The sign now
  skips face discovery when it has no icon to display; when a selected icon
  cannot yet find model geometry, it retries on low-frequency updates without
  submitting that transient state as an error. Why the renderer was absent in
  that log remains unverified.
- Added persistent upright and hopper modes to the icon sign. Upright mode
  keeps its horizontal facing while aligning the model with world up. Hopper
  mode keeps the manual icon, reads the first non-null item from an adjacent
  hopper, and is guarded by a fresh adjacency check when enabled. The Toolkit
  picker exposes both as toggles and disables hopper mode when no hopper is
  adjacent, while allowing an existing mode to be turned off.
- Sign save data is now version 1: the existing icon-only version 0 remains
  readable, and version 1 appends upright and hopper booleans. Network updates
  carry the complete state even when there is no manual icon selected.
- Removed the visible turbine from the experimental projector. It now hides
  the built-in sign carrier renderers and creates an open-ended tapered mesh
  beam with a translucent blue material; the item icon sits above it as an
  upright billboard. Sign hopper mode and the projector share a read-only
  six-neighbor hopper/inventory lookup.
- Validation: the plugin builds against the installed Phoenix managed
  assemblies with zero warnings and errors. Both mod XML files parse, the
  recipe keys match the terrain entries, and the existing Mods symlink resolves
  to the workspace package DLL with a matching SHA-256. No game launch or
  runtime verification was performed; the user must test the modes, beam,
  persistence, and prior console errors manually.

## 2026-12-21 - Experimental hopper holographic projector

- Added a second mod terrain key and craftable object. `IconSignsPlugin`
  dispatches sign and projector entities using the runtime `CubeType` values
  from their `TerrainDataEntry` records.
- Static inspection of the installed Phoenix assembly confirmed
  `eSegmentEntity.StorageHopper` and the public `StorageHopper.maItemInventory`
  field (`ItemBase[]`). `PeekFirstInventoryItem()` is assembly-internal; its
  CIL scans the array in order and returns the first non-null entry. The
  projector uses that same read-only scan, then resolves the atlas icon with
  `Util.GetIconAndCount`.
- The projector checks six face-neighbor cells using the existing
  cross-segment lookup pattern. It uses `SpawnableObjectEnum.JetTurbine` as
  the available base model; no `Padlock` or `JetThrust` enum member was found.
  Its billboard reads the local player's camera from
  `WorldScript.instance.localPlayerInstance.PlayerCamera` and constrains its
  orientation to world up.
- The first build exposed that the built-in peek method is not accessible to
  the plugin assembly. Replaced that call with a null-safe scan of the public
  inventory array; no hopper item is removed or changed.
- Validation: plugin build succeeded with zero warnings and errors; the
  manifest and both XML files parse successfully. The existing ModId symlink
  still targets the workspace package and resolves to the rebuilt DLL. The
  projector has not been tested in-game; model choice, placement, refresh
  timing, and billboard rendering need the user's manual test.

## 2026-12-21 - Fix black texture and save selected icon

- The latest `Player.log` reported `No texture data available. Please mark the
  texture readable or don't instantiate it.` from
  `GetWorldAtlasTexture`. The attempted clone of Phoenix's non-readable atlas
  produced the black square. The renderer now uses the original atlas texture
  directly. The same log reported a 64 x 64 pixel source cell, so source
  resolution still limits sharpness.
- REA inspection showed `SegmentEntity.ShouldSave()` returns `false` by
  default; the built-in `Sign` overrides it to save when its text exists.
  `ModIconSign` already serialized the selected key in `Write`/`Read`, but
  without a `ShouldSave` override Phoenix skipped that payload. It now reports
  saveable state when a nonempty icon is selected. Static inspection also
  confirms `MarkDirtyDelayed` requests a delayed segment save.
- Validation: the plugin builds against the installed Phoenix managed
  assemblies with zero warnings and errors. The black-texture fix and
  save/reload behavior still need manual in-game verification.

## 2026-12-21 - Correct icon face side, orientation, and sampling

- The user reported that the latest icon rendered on the sign's back, upside
  down, and very pixelated. The current placement always chose the largest
  renderer-bound projection along the TextMesh forward axis, which could select
  the wrong side of the board.
- The face placement now compares both projected bounds and chooses the
  surface nearest the TextMesh anchor. If that is the negative-forward side,
  the quad is rotated to face outward and its horizontal UV direction is
  corrected. The vertical UV direction is also reversed to match the
  orientation shown by the picker.
- World rendering now uses a private bilinear-filtered atlas clone only when
  the source atlas uses point filtering; the shared picker/game texture is not
  changed. The render log includes each icon cell's source pixel dimensions.
  Filtering can soften enlarged pixels, but cannot restore detail absent from
  the source icon.
- Validation: the plugin builds against the installed Phoenix managed
  assemblies with zero warnings and errors. The in-game appearance has not
  been retested.

## 2026-12-21 - Move face quad beyond sign model walls

- The user identified that the icon appeared to be inside the model, where
  sign geometry could occlude it. The latest log had a nonzero measured face
  and successful selection, but did not prove that the quad was outside the
  rendered model bounds.
- For the TextMesh-anchored path, the plugin now projects each enabled,
  non-TextMesh renderer bound onto the TextMesh forward direction, selects
  the frontmost extent, and places the quad 0.03 world units beyond it. The
  placement still uses the TextMesh orientation and compensates its inherited
  scale; the single-sided mesh remains aligned to the text face.
- Validation: the plugin builds against the installed Phoenix managed
  assemblies with zero warnings and errors. The offset has not yet been
  manually verified in-game.

## 2026-12-21 - Restore visible sign-face placement

- The user reported that the icon remained invisible after the zero-size
  cleanup fix. The latest Phoenix log showed selection succeeded and the face
  measured `0.94 x 0.74` world units, with no atlas/material error.
- This rules out the previous zero-size measurement as the only issue. The
  latest change returns the quad to the built-in `TextMesh` transform, the
  placement that the user had previously confirmed rendered, while computing
  local scale and normal offset to compensate for the TextMesh's inherited
  scale. The surface-bounds measurement still sets the quad's target world
  size, and the mesh uses the earlier single-sided geometry.
- Validation: build succeeded with zero warnings and errors. The current
  placement has not been manually retested in-game.

## 2026-12-21 - Fix zero-sized sign mesh after surface sizing

- After the surface-sizing update, the user reported that the icon no longer
  rendered. The current Phoenix log showed selection succeeded but logged
  `Rendering 'Conveyor Belt' ... on a 0,00 x 0,00 world-unit face.`
- Root cause: `TryGetSignFaceAnchor` measured and stored the surface size, then
  `EnsureIconFace` called `ReleaseIconFace`, which cleared that layout state
  before `SetIconUV` built the mesh. The zero-sized quad was therefore
  degenerate.
- Split visual-object destruction from full face-state reset. Mesh creation
  now destroys only the previous visual objects and preserves the measured
  position, orientation, scale, and surface dimensions. Entity spawn/drop
  still uses full cleanup.
- Validation: the plugin builds against the installed Phoenix managed
  assemblies with zero warnings and errors. The fix has not yet been manually
  tested in-game.

## 2026-12-21 - Quickbar spacing, text focus, and full-size sign face

- The user confirmed that the Toolkit grid looked good but overlapped the
  quickbar, and that typing `E` into Search closed the picker. Inspection of
  Phoenix's built-in `MachineToolkitView` showed its text fields notify the
  panel on `FocusIn`/`FocusOut`; the panel adds a UI rule and calls
  `UIManager.EditingTextField()` while focused, then clears both on blur.
- Added the same focus lifecycle for the icon search field using a
  mod-specific UI rule, and reserved the lower 18% of the HUD document (at
  least 120 UI units) for the quickbar.
- The user subsequently confirmed the icon was visible but extremely small.
  The earlier fixed-size quad and attachment to the `TextMesh` transform
  could inherit the TextMesh's small scale. The quad now parents to the sign
  model root, uses the largest projected renderer surface bounds with a small
  frame margin, fits the icon while preserving its source aspect ratio, and
  renders double-sided without the prior distance cutoff.
- Validation: the plugin builds against the installed Phoenix managed
  assemblies with zero warnings and errors. The rebuilt DLL resolves through
  the existing workspace Mods link. The user has not yet tested these latest
  changes in-game.

## 2026-12-21 - Toolkit icon picker and sign-face visibility fix

- The user manually confirmed that the previous picker opened and selected
  icons, but reported that the legacy UI was unattractive and the chosen icon
  did not appear on the sign. The latest `Player.log` had no Icon Signs
  atlas/material error to explain the missing face.
- Reused the Pinned Recipes HUD injection pattern: find the existing
  `Mission Status (Toolkit)` document and add a namespaced UI Toolkit overlay.
  The picker now displays every usable atlas entry in a wrapping,
  scrollable grid, with case-insensitive search and atlas thumbnails. Failure
  to find the HUD document or atlas is reported and shown in the legacy panel.
- The sign model is spawned at the block center with its placement rotation.
  When no `TextMesh` exists, the icon quad now uses renderer bounds projected
  along the model's forward/up axes to place it outside the visible face,
  rather than at the origin where the solid model could occlude it. The
  behind-player visibility gate was removed so the selected face can render
  from either viewing side; the existing distance limit remains.
- Validation: the plugin builds against the installed Phoenix assemblies with
  zero warnings and errors. No game launch or runtime test was performed.
  The user should manually retest the new Toolkit overlay, scrolling, search,
  sign-face visibility, save/reload, and multiplayer synchronization.

## 2026-12-21 - Placement error and picker interaction fix

- The Phoenix log reported `The Sign text mesh has not been created.` during
  sign placement. Static inspection of `GenericMachinePanelScript.TryShow`
  showed that registered mod UIs are selected only for targets whose entity
  type is `Mod` and whose runtime type is `MachineEntity`; the previous
  `Sign` subclass could not reach the icon picker.
- Changed `ModIconSign` to derive from `MachineEntity`, pass the registered
  cube/value into its base constructor, and spawn the built-in sign model.
  The selected icon remains a string, with save and network serialization
  implemented by the mod entity. The icon quad uses a `TextMesh` transform
  when available and otherwise anchors to the sign model.
- Validation: `dotnet build mods/icon-signs-plugin/IconSigns.Plugin.csproj
  -p:FortressCraftPhoenixManagedDir=<Phoenix Managed directory> --no-restore`
  succeeded with zero warnings and errors. The existing ModId symlink resolves
  to the package DLL.
- No game launch or runtime test was performed. Manual verification is still
  required for placement, interaction, icon rendering, persistence, and
  networking.

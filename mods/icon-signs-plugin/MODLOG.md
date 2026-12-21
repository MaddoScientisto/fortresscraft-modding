# Icon Signs Mod Log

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

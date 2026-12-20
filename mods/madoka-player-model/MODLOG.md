# Magia Exedra Local Player Model Mod Log

## 2026-12-20 — Initial feasibility investigation

- Goal: replace only the local FortressCraft: Phoenix player model with any
  suitable Magia Exedra character for v1; Madoka is optional. No remote-player
  replacement or networking changes.
- Current game fingerprint: Unity Mono `6000.2.7f2`; Phoenix managed assembly
  SHA-256 `8bfb8d05eedbac32748d5a920d041d3823595d2b34fcb74ee8523983924a976e`,
  MVID `39fc61f8-2d1e-4f0b-b2b5-b302854768c4`.
- REA evidence: player/avatar inspection
  `ev_0bb878d8f6b9536ee4eb5f285b0e502c3c22ae11bc4d30282f99dc3c656366d5`;
  plugin API inspection
  `ev_fbdbbaedc3223d63195ae9a28af62550ff0ebd26cbb392a0604bf47a83b906f5`.
  Key types: `LocalPlayerScript`, `NetworkPlayerScript`,
  `NetworkPlayerSkin`, `ShoulderAvatarMotion`, `PlayerShadowController`,
  `FortressCraftMod`, `ModManager`, and `ModRegistrationData`.
- Route: visual content port into Phoenix using its native plugin loader, not
  BepInEx/MelonLoader. No player-model registration API was found in the
  inspected plugin types; runtime replacement and AssetBundle loading remain
  to be proven. The guest game does not need to run.
- Asset result: per [`ma-ex-data/HANDOFF.md`](../../../ma-ex-data/HANDOFF.md),
  the exported FBXs have no geometry and the OBJ is an effect mesh. See the
  AssetStudio update below for the newly identified candidate hierarchy.
- No game, save, install, or existing mod folder was changed; no game was
  launched. No code or asset was created.
- Next: verify/export the candidate to the Git-ignored
  `ma-ex-data/processed` area, then inspect Phoenix's stock avatar assets and
  prove local-only plugin avatar discovery plus AssetBundle loading with a
  placeholder. See [MODDING_PLAN.md](./MODDING_PLAN.md).

## 2026-12-20 — AssetStudio candidate found

- The user set AssetStudioModGUI to Unity `2022.3.21f1` and reimported the
  library. The application loaded 146 files and reported 14,893 exportable
  assets.
- The Scene Hierarchy includes
  `chara_100201_battle_unit > VisualRoot > chara_100201_model >
  chara_100201 > Root > Hip`.
- The selected model root displayed “Preview not available”. This confirms a
  candidate hierarchy is present, not that it has exportable geometry, a
  skinned renderer, materials, or usable animations. No model was exported.
- `ma-ex-data/processed` is covered by its `.gitignore`; any derived assets
  must remain there and out of the mod source/package.
- The `2022.3.21f1` value is the viewer import setting, not independent
  evidence of the exact source Unity version.
- At this point the next viewer action was to check `chara_100201_model`,
  choose **Model > Export selected objects (split)**, and use the existing
  `ma-ex-data/processed/model_exports` folder; the export had not yet run.

## 2026-12-20 — Character FBX export inspected

- The user exported
  `processed/model_exports/GameObject/chara_100201_model/chara_100201_model.fbx`
  and 13 associated PNG maps under the Git-ignored `ma-ex-data/processed`
  directory. The FBX is 1.5 MB, binary FBX version 7300.
- A local read-only structural parse found four mesh objects (14,417 vertices,
  53,358 polygon indices / 17,786 triangles), 146 `LimbNode` models, four
  `Skin` deformers, 197 `Cluster` deformers, two blend shapes with 65
  channels, and 12 materials. The exported color maps include body, face, and
  hair atlases; visual inspection of the PNGs confirmed image data, not a
  rendered model preview.
- The candidate FBX has no `AnimationStack` objects. Separate existing
  `200131.fbx` and `200162.fbx` files each contain 16 named `motion_*` stacks
  and 16 layers, but no `AnimationCurve` or `AnimationCurveNode` objects;
  their model names include parameters such as `ParamAngleX` and
  `ParamEyeLOpen`. Treat these as likely Cubism-style motion data, not as
  confirmed retargetable 3D animations.
- Structural counts do not prove that the FBX imports or renders correctly,
  that textures are assigned as intended, or that Phoenix can load it. No
  model was added to the mod package and the game was not launched.

## 2026-12-20 — Blender preview and animation-source survey

- Blender 5.1.2 imported the FBX as four character meshes plus one `Cube`
  mesh, and a 146-bone armature. It contains 65 face shape keys and two body
  shape keys. Import succeeded; this is static asset evidence, not Phoenix
  compatibility.
- A local preview at
  `processed/model_exports/GameObject/chara_100201_model/preview_front.png`
  shows a recognizable character in a T-pose. The FBX was scaled 100x for
  preview to about 1.6 units tall; the correct Phoenix scale is unknown.
- For the preview only, body/face/hair color maps were assigned manually.
  Blender's FBX import did not connect those maps to the imported materials
  (which referenced the metallic-gradient map or no image), so the preview
  does not reproduce the original toon shader or establish final appearance.
- A same-prefix library file,
  `processed/gallery/library/style/10020101_animation`, exists (2,148,535
  bytes) but has not been decoded. The 200131/200162 files are not verified
  as usable 3D animation clips.
- Next: inspect the matching animation source, decide whether v1 needs
  retargeted movement or may use a static pose, and determine a Phoenix
  material/scale strategy before building the plugin.

## 2026-12-20 — Phoenix stock-animation contract inspected

- The user chose Phoenix stock animations for v1. Static REA inspection of the
  installed `Assembly-CSharp.dll` (SHA-256 and MVID recorded above) shows that
  the local shoulder-avatar path is not a generic animated-mesh slot.
- `LocalPlayerScript.PrepareShoulderAvatar` reports
  `Local shoulder avatar is missing its authored Space_01 motion clips or waist bone.`
  when its authored avatar setup fails. The candidate Exedra FBX has a `Waist`
  bone, but its structural parse found no `AnimationStack` objects.
- `ShoulderAvatarMotion.Create(Animation)` loads `HumanSpine1` and the
  `ShoulderAvatarMotion` resource, then checks that its baked Animator clip
  array matches the expected clip set. It reports a missing Animator bake
  under `Resources/ShoulderAvatarMotion` when the expected clips are absent.
- Static evidence establishes a required Phoenix animation/rig contract, not
  that stock clips can animate the Exedra skeleton. The next step is to inspect
  the stock avatar and clip data without loading the 4.85 GB `data.unity3d`
  bundle wholesale, then compare actual transform paths and decide whether
  the Exedra mesh can use the Phoenix rig or needs a retarget/bake.
- No game was launched, no install or user data was modified, and no mod code
  or assets were added. Runtime compatibility remains unverified.

## 2026-12-20 — Stock clips and rig paths inspected

- Read only the UnityFS directory metadata from Phoenix's `data.unity3d`, then
  streamed and decompressed selected serialized asset ranges. The 4.85 GB
  bundle contains 17 file nodes; the full bundle was never loaded. Copies of
  only `resources.assets` (about 377 MB) and `sharedassets1.assets`
  (about 155 MB) were placed in the Git-ignored
  `ma-ex-data/processed/phoenix-inspection` area and inspected with UnityPy
  1.25.4. No project dependency manifest was changed.
- The `resources.assets` `ShoulderAvatarMotion` object references nine clips:
  `idle`, `walk`, `run`, `hover`, `flying`, `idle fight`, `jump`,
  `strafe left`, and `strafe right`. The inspected clips have
  `m_Legacy=false`, muscle-clip data, and 183 or 189 generic bindings.
- `sharedassets1.assets` contains separate legacy clips with duplicate names.
  Its humanoid `idle`, `walk`, `run`, `jump`, `idle fight`, and related clips
  are legacy clips with 61 rotation/position/scale curves bound under paths
  such as `HumanPelvis/HumanSpine1`. A separate `walk` clip with 13 curves
  targets `Armature/...` and belongs to the Constructor Bot; selecting by clip
  name alone would be incorrect.
- The candidate Exedra rig's known bone names (`Root`, `Hip`, `Spine`,
  `Waist`, `Chest`, `Neck`, `Head`, plus hair/skirt bones) do not directly
  match the legacy clip paths, and its FBX has no animation stacks. A
  compatible Phoenix skeleton or a verified retarget/bake is still needed.
- The user requested Phoenix stock animations, so a static-pose fallback is
  not assumed. At the time of this inspection, no matching Unity Editor had
  been located, so the standard matching-version AssetBundle route was still
  blocked pending editor setup.
- These are static asset observations only. They do not prove which clips are
  played at runtime, whether the `HumanSpine1` resource resolves from the
  scanned files, or whether the Exedra rig can be retargeted. The game was not
  launched, and the Phoenix install and user data remain unchanged.

## 2026-12-20 — Unity CLI import and Humanoid avatar verified

- The user installed Unity Editor `6000.2.7f2`. Its command-line version check
  returned that exact version, and batch-mode project import completed.
- Created the source project at `mods/madoka-player-model-unity`. It pins
  `6000.2.7f2` and HDRP `17.2.0`, the package version bundled with this Editor.
  Unity generated `Packages/packages-lock.json`. Phoenix's shipped HDRP
  assembly metadata reports version `0.0.0.0`; its package version could not
  be independently established from that DLL.
- The FBX and 13 texture maps are staged only under the project's Git-ignored
  `Assets/SourceCharacter` directory. They are private source inputs and are
  not part of the tracked mod or bundle output.
- Unity imported four `SkinnedMeshRenderer`s (Acc, Body, Face, Hair). The
  default FBX settings were `Generic` / `NoAvatar`; configuring
  `Human` / `CreateFromThisModel` produced a valid Humanoid Avatar. Unity
  auto-mapped `Jaw` to a hair-strand bone, so the import script removes that
  incorrect mapping and the Avatar remains valid.
- The imported FBX materials use Unity `Standard` and have no color textures
  connected. The provided maps still need deliberate HDRP material mapping;
  the original RDToon look is not reproduced yet.
- This was an import/rig check, not a render or animation test. The batch
  editor ran with `-nographics`; it warned about shader support on the null
  graphics device. The imported meshes and Humanoid metadata were inspected,
  but HDRP appearance, Phoenix stock-clip compatibility, scale, AssetBundle
  loading, and in-game behavior remain unverified.
- No Phoenix game, install, saves, or user settings were changed. No
  AssetBundle or plugin has been built yet.
- Next: make a local prefab with explicit Phoenix-compatible materials, build
  a Windows AssetBundle through Unity batch mode, then verify the plugin
  loading and local-avatar lifecycle before asking the user to test in-game.

## 2026-12-20 — Local shoulder-avatar root and update loop traced

- Cross-checked the current Phoenix `Assembly-CSharp.dll` with REA CIL
  inspection and targeted ILSpy decompilation. `LocalPlayerScript` clones
  `GameManager.instance.networkPlayerPrefab` for the local shoulder avatar.
  `PrepareShoulderVisuals` disables its non-visual components and render-layer
  settings, then returns
  `avatar.transform.Search("Space_01")?.GetComponent<Animation>()`.
- `ShoulderAvatarMotion.Create(Animation)` searches below that animation
  component's transform for `HumanSpine1`, validates the nine non-legacy
  clips from `Resources/ShoulderAvatarMotion`, and creates the `Animator` on
  the animation component's own GameObject. That GameObject is therefore the
  clip-binding root; the model hierarchy needs a `Space_01` root with the
  Phoenix bone paths beneath it, including `HumanPelvis/HumanSpine1`.
- The factory is `internal`, and `LocalPlayerScript.shoulderMotion` and
  `LocalPlayerScript.shoulderAvatar` are private fields. The local update path
  calls `shoulderMotion.Step(...)`; a plugin that supplies a separate model
  must invoke the built-in factory and replace the private motion field via
  reflection. The native plugin loader loads `FortressCraftMod` subclasses
  with `Assembly.LoadFrom` and `GameObject.AddComponent`.
- Compared path hashes: the 61 generic Transform paths in the Phoenix
  shoulder `walk` clip match the 61 human paths in the legacy movement clips.
  This supports adapting the Exedra rig's names and hierarchy to the Phoenix
  paths while reusing Phoenix's own clips. It does not prove that the two rigs'
  bind poses or movement look correct in-game.
- Route for the first slice: a local-only visual content port. The private
  Unity AssetBundle will contain the adapted character model and materials;
  it will not include Phoenix clips, Exedra runtime code, networking changes,
  or redistributable extracted assets. A native plugin will attach the model
  to the local shoulder avatar and hand the built-in motion graph the adapted
  rig.
- Still unverified: the exact complete bone remap, HDRP material appearance,
  model scale/orientation, bundle loading, reflection behavior, respawn
  lifecycle, and first-person presentation. No in-game test was performed.

## 2026-12-20 — Local avatar prototype built

- Added a reproducible Unity builder that adapts the `chara_100201` hierarchy
  into a Generic `Space_01` rig with all 61 Phoenix shoulder-animation paths.
  It inserts the missing path nodes, keeps the model root at scale 1, and
  imports the FBX at `globalScale=100`; the resulting model bounds are about
  `1.44 x 1.67 x 0.78` Unity units.
- The prefab validation checks four skinned renderers, that their bone
  references remain under the animation root, and that each renderer's bone
  and bind-pose counts match. Four source color maps are assigned to HDRP/Lit
  materials. This does not reproduce or visually validate the original toon
  shader.
- Unity Editor `6000.2.7f2` built a `StandaloneWindows64` bundle and reopened
  it to confirm `Space_01`, its `Animation` component, and four skinned
  renderers. The private bundle is about 4.5 MB. No Phoenix runtime behavior
  is established by this editor-side check.
- Added the native plugin. It loads the sibling bundle, reflects the local
  player's private shoulder-avatar/motion fields and the internal
  `ShoulderAvatarMotion.Create(Animation)` factory, installs the replacement,
  and hides only the original local avatar renderers. Plugin build completed
  with zero warnings and errors against the installed Phoenix assemblies.
- `mod.config` parses as XML. The Unity project includes Unity's built-in
  Animation and AssetBundle modules. Generated Unity source assets and the
  derived bundle remain private/ignored; plugin source is outside the deployed
  package.
- Updated [MODDING_PLAN.md](./MODDING_PLAN.md) and added
  [README.md](./README.md) with rebuild and manual-test instructions.
- No game was launched and no Phoenix install, user settings, or saves were
  changed. User testing is still required for runtime loading, visible model,
  movement deformation, materials, camera behavior, respawn, and world reload.

## 2026-12-20 — Workspace package exposed to local Mods

- The package folder `mods\madoka-player-model` contains the matching
  `MaddoScientisto.MagiaExedraLocalPlayerModel\1\mod.config`. The native local
  Mods root uses the version-folder layout; two existing workspace mods use
  directory symbolic links and both set `IsLocalMod=false`, matching this
  package.
- Created the corresponding directory symbolic link from the native Mods
  root's `<ModId>` entry to the workspace package root. The link target and
  linked `1\mod.config` were verified; no package files were copied into the
  game installation.
- The game was not launched, so appearance in the in-game list and plugin
  loading still require the user's restart/manual check. If it does not
  appear, collect the current `Player.log` and report the list state.

## 2026-12-20 — Runtime shader log and shoulder-view hotkey

- Read the current user-run `Player.log` and `Player-prev.log` without
  launching or controlling Phoenix. The current log shows
  `Forcing GfxDevice: Vulkan`, the mod activation line
  `*** Adding Mod [MaddoScientisto.MagiaExedraLocalPlayerModel] ***`, and
  repeated `Desired shader compiler platform 18 is not available in shader
  blob` errors while `LoadCharacterBundle` calls
  `AssetBundle.LoadAsset<GameObject>("Space_01")`. It later logs
  `[Magia Exedra Player Model] Loaded the local character bundle.` This
  confirms mod/plugin discovery, but not that the model rendered correctly.
- The installed Unity Editor `6000.2.7f2` metadata identifies
  `UnityEditor.Rendering.ShaderCompilerPlatform.Vulkan` as value 18. The
  bundle builder previously built `StandaloneWindows64` without explicitly
  selecting target graphics APIs. It now temporarily sets the target list to
  include the current Windows APIs plus Vulkan, builds the bundle, and restores
  the prior automatic/explicit setting.
- Rebuilt with Unity CLI. The build log reports
  `StandaloneWindows64 graphics APIs: Direct3D12, Direct3D11, Vulkan`, shows
  HDRP/Lit shader compilation, and ends with `Built and verified`. The updated
  bundle is 4,516,602 bytes. This is a build-time fix only; the user must
  relaunch Phoenix and confirm the shader error is gone and the model renders.
- Decompiled the installed `LocalPlayerScript.UpdateShoulderView` for the
  camera question. In an active Survival game, a **Backspace** key-down
  toggles the shoulder-view request. It is not a console command. The key is
  ignored while gameplay input is blocked (for example, paused, console/UI
  open, cursor shown, or controller wheel open); shoulder view is also
  suppressed in VR, while teleporting/riding/orbiting, with a disabled camera,
  at 20-degree FOV, or when the active weapon disallows it.
- At this point in the investigation, the assistant had not launched the
  game; shader appearance and shoulder-view behavior still awaited user-run
  confirmation. See the later user-confirmation entry.

## 2026-12-20 — Magenta model and HDRP bundle configuration

- The user reports that the model mesh is visible but entirely magenta. This
  confirms the replacement mesh is being instantiated; the appearance is
  consistent with a shader/rendering failure, not a missing model.
- Read the newer user-run `Player.log` without launching Phoenix. It reports
  Vulkan as the graphics device and `Phoenix HDRP Asset` as both the active
  and default render pipeline. It contains the mod/bundle load messages and no
  longer contains the earlier `Desired shader compiler platform 18 is not
  available in shader blob` error.
- The Unity bundle project referenced HDRP `17.2.0`, but its
  `GraphicsSettings.asset` had no active render pipeline asset. The builder
  now creates/assigns an HDRP build asset before bundle generation and checks
  that all renderer materials use `HDRP/Lit` with a base-color map.
- Rebuilt with Unity `6000.2.7f2` CLI. The generated `GraphicsSettings.asset`
  now points to the HDRP asset, the bundle report lists all four expected
  HDRP/Lit materials and maps, and the rebuilt AssetBundle is 4,615,057 bytes.
  This verifies the build configuration and serialized material references,
  not successful Phoenix rendering.
- Next: fully restart Phoenix to load the updated bundle and check whether
  the model has its expected colors. If it is still magenta, inspect the new
  `Player.log` for shader diagnostics and log the runtime material/shader
  state before changing the shader again. No game files or settings were
  changed.

## 2026-12-20 — User confirmed color rendering

- The user restarted Phoenix and confirmed that the local character now
  renders with its colors after the HDRP build-pipeline change.
- The model's appearance is still imperfect; the user asked to defer further
  model/mapping fixes. No changes were made for those issues.
- This confirms the bundle loads and its materials render in the user's
  Phoenix setup. Animation quality, exact scale/orientation, and lifecycle
  behavior remain separate manual checks. The assistant did not launch or
  control the game.

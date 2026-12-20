# Magia Exedra Local Player Model for FortressCraft: Phoenix

**Status:** local implementation prototype built (2026-12-20). The adapted
`Space_01` prefab has all 61 Phoenix shoulder-animation paths, four skinned
renderers with intact bone references, and a verified Windows AssetBundle.
The native Phoenix plugin compiles against the installed assemblies.
FortressCraft: Phoenix has not been launched; runtime loading, rendering,
animation, camera behavior, and respawn remain for the user to test.
**Feasibility:** the local asset/build/plugin route is statically proven for
this installed Unity/Phoenix build. The plugin uses reflection against private
local-player fields and an internal factory, so it remains version-bound and
is not considered runtime-compatible until manually tested.

## Goal and initial scope

Replace the local player model in FortressCraft: Phoenix with any suitable
Magia Exedra character for v1; Madoka is not required. The initial runtime
target is the local shoulder-view avatar in a single-player world. Do not
replace remote-player avatars or change networking. First-person body/hand
presentation still needs inspection to determine whether it uses a separate
local visual path.

The work is a **visual replacement**, not a new character, gameplay ability,
or server-side feature. Preserve local movement, camera behavior, collision,
and other gameplay. Phoenix's actual avatar visibility and first-person
presentation still need a manual check; static assembly evidence alone does not
prove which model is visible in each camera mode.

## Feasibility verdict

- **Phoenix integration:** implemented as a native `FortressCraftMod` plugin.
  It loads the local bundle beside its plugin DLL, finds the local
  `LocalPlayerScript`, creates the built-in `ShoulderAvatarMotion` graph on the
  replacement rig, and replaces only the local `shoulderMotion` field. The
  plugin build succeeds against the current Phoenix managed assemblies;
  discovery and runtime behavior are not yet user-tested.
- **Magia Exedra model:** a promising candidate is now established. Its
  exported FBX contains four mesh objects (14,417 vertices, 17,786 triangles),
  146 limb nodes, skin/cluster deformers, 65 blend-shape channels, and 12
  materials. The final Unity import uses Generic/NoAvatar with `globalScale`
  100; the adapted model measures about 1.67 units tall at root scale 1. The
  build maps the four color textures to HDRP/Lit materials. The prefab report
  confirms all four skinned renderers retain their bone references and
  matching bind-pose counts. The Phoenix appearance has not been rendered or
  checked in-game.
- **Animation:** `LocalPlayerScript.PrepareShoulderVisuals` finds a child
  named `Space_01` and returns its `Animation` component. The internal
  `ShoulderAvatarMotion.Create(Animation)` factory requires a descendant
  `HumanSpine1`, loads the nine non-legacy clips from
  `Resources/ShoulderAvatarMotion`, and adds its `Animator` to the `Space_01`
  GameObject. Its Transform paths are relative to that root. The 61 generic
  Transform path hashes in the Phoenix   shoulder `walk` clip match the 61 human paths in the legacy movement clips.
  The Unity builder renames/reparents the Exedra rig, inserts the missing
  `HumanSpine3` and `HumanNeck2` nodes, and validates every required path.
  It preserves the mesh's Transform references and bind-pose counts. This is
  structural validation only; the user must confirm the animated deformation
  in Phoenix. No static-pose fallback is planned.
- **Overall:** static prefab/bundle and plugin builds are complete. In-game
  animation quality, HDRP appearance, local-avatar lifecycle, first-person
  presentation, and runtime AssetBundle compatibility remain unverified.

## Target game and boundaries

- Game: FortressCraft: Phoenix, Steam AppID `1038080`; use Phoenix only, not
  FortressCraft Evolved.
- Installed build fingerprint: Unity Mono, Unity `6000.2.7f2`, 64-bit game
  executable. `um scan` detected no anti-cheat in the install; this is not a
  complete online-play safety determination.
- Current `Assembly-CSharp.dll` inspected by REA:
  - SHA-256: `8bfb8d05eedbac32748d5a920d041d3823595d2b34fcb74ee8523983924a976e`
  - MVID: `39fc61f8-2d1e-4f0b-b2b5-b302854768c4`
  - Unity HDRP types are referenced by the assembly.
- Testing: user-run, disposable single-player world only. Back up or isolate
  saves before the first modded run. Do not test on public multiplayer
  servers.
- Keep the Phoenix installation, user data, and existing Mods folder read-only
  except for the already-established workspace-mod link. Do not install
  BepInEx, MelonLoader, or another loader.
- Keep Magia Exedra source/extracted assets in the existing
  `ma-ex-data` workspace. Do not commit or publish those assets or a derived
  model bundle; generated local-only build outputs must be Git-ignored. The
  existing `processed` directory is Git-ignored.

## Verified Phoenix player and plugin surfaces

REA inspected the current installed assembly statically (no code execution).
The selected evidence records are `ev_0bb878d8f6b9536ee4eb5f285b0e502c3c22ae11bc4d30282f99dc3c656366d5`
for player/avatar types and `ev_fbdbbaedc3223d63195ae9a28af62550ff0ebd26cbb392a0604bf47a83b906f5`
for the native mod API.

- `LocalPlayerScript` has a `shoulderAvatar` field of type
  `NetworkPlayerScript`, with `PrepareShoulderAvatar`,
  `PrepareShoulderVisuals`, and `SetShoulderAvatarVisible` methods. This
  establishes a distinct local shoulder-avatar path to investigate.
- `NetworkPlayerScript` has an `AvatarHolder` transform, a
  `NetworkPlayerSkin` control, and Unity `Animation` components for the model
  and helmet. `ShoulderAvatarMotion` also accepts legacy `Animation` /
  `AnimationClip` data.
- REA method-body evidence adds a local-avatar animation contract:
  `LocalPlayerScript.PrepareShoulderAvatar` instantiates the network-player
  prefab for the local shoulder view. `PrepareShoulderVisuals` finds
  `Space_01` and its `Animation` component. The internal
  `ShoulderAvatarMotion.Create(Animation)` factory checks for `HumanSpine1`,
  validates the expected baked clips, and constructs the Animator graph on the
  `Space_01` GameObject. `LocalPlayerScript.UpdateShoulderView` calls
  `shoulderMotion.Step(...)`; both `shoulderMotion` and `shoulderAvatar` are
  private fields. A separate model therefore needs a plugin-side reflection
  bridge to the built-in factory and local motion field. These are static
  findings, not runtime proof.
- The installed `data.unity3d` is UnityFS version 8 for Unity
  `6000.2.7f2`, about 4.85 GB. Its directory was parsed by reading the
  compressed block metadata and only decompressing selected file ranges; the
  full bundle was not loaded. `resources.assets` contains the
  `ShoulderAvatarMotion` resource and its nine clip references:
  `idle`, `walk`, `run`, `hover`, `flying`, `idle fight`, `jump`,
  `strafe left`, and `strafe right`. Those clip objects have
  `m_Legacy=false` and muscle-clip data.
- `sharedassets1.assets` contains a separate legacy clip set. Its humanoid
  `idle`, `walk`, `run`, `jump`, `idle fight`, and related clips have 61
  transform curves bound under paths such as `HumanPelvis/HumanSpine1`.
  Another clip also named `walk` is a Constructor Bot animation bound under
  `Armature`; clip names alone are not sufficient to select an animation.
- These are static asset facts, not runtime proof of which set Phoenix plays
  in each camera mode. The copied serialized files and the local UnityPy
  inspection utility remain under the Git-ignored
  `ma-ex-data/processed/phoenix-inspection` directory. The user has since
  installed the matching Unity Editor; see the verified import section below.
- `NetworkPlayerSkin.AssignSkin` loads Unity resources and assigns materials
  to suit LOD renderers. That is evidence for material/skin changes, not a
  complete mesh or character replacement.
- `PlayerShadowController` separately references a renderer and animation;
  its behavior with a replacement model must be checked.
- `ModManager.LoadPlugins` statically references `Directory.GetFiles`,
  `Assembly.LoadFrom`, `Assembly.GetTypes`, `Type.IsSubclassOf`, and
  `GameObject.AddComponent`, after a plugin-security confirmation check.
  `FortressCraftMod` / `ModRegistrationData` expose entity, mob, UI,
  communications, and ore registration; no player-model registration method
  was present in those inspected types. `FortressCraftMod` inherits
  `MonoBehaviour`, so a plugin component can monitor the local avatar lifecycle
  with Unity callbacks. The current native plugin path is the selected route;
  no external loader is required.
- The established local plugin example is
  [`StorageCratesPlugin.cs`](../storage-crates-plugin/StorageCratesPlugin.cs).
  Its project references Phoenix's managed assemblies and builds for
  `.NET Standard 2.1`; this is a project precedent, not proof that arbitrary
  player-model assets will load.

These are static findings only. They do not prove that a new asset bundle can
be loaded, that a plugin can reliably observe every avatar spawn, or that a
replacement model will animate correctly in-game.

## Magia Exedra asset status

The handoff in [`ma-ex-data`](../../../ma-ex-data/HANDOFF.md) reports:

- `processed/all_assets` contains 1,196 exports: 1,146 JSON, 47 PNG, two FBX,
  and one OBJ.
- The FBX files `Animator/200131/200131.fbx` and
  `Animator/200162/200162.fbx` have zero geometry/vertex/polygon data and
  appear to represent 2D/Cubism character data.
- The OBJ is `Mesh/eff_cmn_disc_05.obj`, an effect mesh, not a character body.
- The decrypted Unity library at `processed/gallery/library` contains 879
  files. The earlier handoff did not identify a character model; the
  AssetStudio export below is newer evidence.

**Viewer progress:** after the user set AssetStudioModGUI to Unity
`2022.3.21f1` and reimported, it loaded 146 files and reported 14,893
exportable assets. The Scene Hierarchy contains
`chara_100201_battle_unit > VisualRoot > chara_100201_model >
chara_100201 > Root > Hip`. The selected GameObject root reports “Preview not
available”; that did not prevent the model export.

The user exported
`processed/model_exports/GameObject/chara_100201_model/chara_100201_model.fbx`
and 13 associated PNG maps into the Git-ignored `ma-ex-data/processed`
directory. A local structural read of the FBX (binary FBX 7.3) found four
mesh objects with 14,417 vertices and 17,786 triangles; 146 `LimbNode`
models; four skin deformers and 197 clusters; two blend shapes with 65
channels; 12 materials; and no animation stacks. The color maps include body,
face, and hair textures. These counts establish exported mesh and rig data,
not correct texture assignment, a good rendered pose, usable game animations,
or in-game success. The Unity version entered in AssetStudio (`2022.3.21f1`)
is not independently confirmed as the source game's exact version.

The separate existing `200131.fbx` and `200162.fbx` exports each contain 16
named `motion_*` stacks and 16 layers, but no `AnimationCurve` or
`AnimationCurveNode` objects. Their model nodes include parameter names such
as `ParamAngleX` and `ParamEyeLOpen`; treat them as likely Cubism-style motion
data, not as confirmed retargetable 3D animations.

Blender 5.1.2 imported the FBX as four character meshes, one `Cube` mesh
(excluded from the preview), and a 146-bone armature. It rendered
recognizably in a T-pose after scaling
the root 100x for preview (about 1.6 units tall); this scale is not a verified
Phoenix size. The preview used manually assigned body/face/hair color maps;
the FBX materials imported without those albedo connections, so the preview
does not validate the original toon shader or final Phoenix appearance. A
matching-named `processed/gallery/library/style/10020101_animation` source
file exists but has not been inspected.

**Asset gate:** geometry, rig, and a basic local render are confirmed.
Animation extraction/retargeting, original material reconstruction, and
Phoenix scale remain open. The export and preview stay private and outside the
mod package.

## Unity CLI import proof

- Unity Editor `6000.2.7f2` was confirmed with its CLI and used in batch mode.
   The source project is `mods/madoka-player-model-unity`; its manifest pins
   HDRP `17.2.0`, matching the package bundled with that Editor. The game's HDRP
   runtime assembly carries assembly version `0.0.0.0`, so that alone does not
   prove Phoenix's exact package version.
- A previous import pass set `Human` / `CreateFromThisModel` and produced a
   valid Avatar, but the final build deliberately uses `Generic` / `NoAvatar`:
   Phoenix's shoulder graph applies transform-path clips and does not require
   Humanoid retargeting. The FBX importer is set to `globalScale=100`; the
   prefab root remains at scale 1.
- The final prefab has the Phoenix `Space_01` root, root `Animation` component,
   all 61 required child paths, and four skinned renderers. The report checks
   that every renderer bone is still a descendant of the root and that
   `bindposes.Length == bones.Length`. Its combined bounds are about
   `1.44 x 1.67 x 0.78` Unity units.
- The builder assigns the source body, face, hair, and accessory color maps to
   HDRP/Lit materials. The project references HDRP `17.2.0`, matching the
   package bundled with Unity `6000.2.7f2`. The build now activates a generated
   HDRP asset before generating the bundle; the game's exact HDRP package
   version remains unknown. The user has confirmed that the colors render in
   Phoenix, although the overall model appearance is still imperfect.
- Unity built a `StandaloneWindows64` bundle and reopened it to verify that
   it contains `Space_01`, its `Animation` component, and four skinned
   renderers. This is editor-side validation; subsequent user testing confirmed
   runtime loading and color rendering, but not animation quality or other
   model behavior.

## Implemented prototype

1. **Rig adapter:** the Unity builder creates a Generic `Space_01` prefab,
   adapts the Exedra hierarchy to all 61 Phoenix shoulder-animation paths,
   and checks all four skinned renderers' bones and bind-pose counts.
2. **Materials and scale:** it assigns the body, face, hair, and accessory
   color maps to HDRP/Lit materials. The imported model is about 1.67 units
   tall at root scale 1. The user confirmed that colors render, but the
   appearance is imperfect and exact scale/orientation has not been compared
   with Phoenix's original avatar.
3. **Runtime prototype:** the native `FortressCraftMod` plugin loads the
   sibling `exedra_local_avatar` bundle, creates `ShoulderAvatarMotion` for
   the replacement's `Animation` component, aligns it with the original
   `AvatarHolder`, and hides the original local renderers. It leaves network
   players and gameplay systems untouched. The user has confirmed the local
   character renders with colors in Phoenix.
4. **Static checks:** Unity `6000.2.7f2` built and reopened the Windows bundle;
   the .NET Standard 2.1 plugin build completed with zero warnings/errors; and
   `mod.config` parses as XML. These checks do not prove runtime behavior.
5. **Private assets:** the source FBX/maps and derived bundle remain local and
   ignored by version control. The plugin source remains outside the deployed
   package. Do not distribute the extracted character assets or bundle.

## Remaining verification and limitations

- The workspace package root is now exposed under the native local Mods root
  by a directory symlink. The user has confirmed that the model appears in
  game; a separate check of the in-game Mods list was not reported. See
  [README.md](./README.md).
- The user confirmed color rendering but reports imperfect model appearance;
  further mapping/shape fixes are deferred at the user's request. Still check
  stock movement/idle/jump/flight deformation, scale/orientation, shadows,
  first-person presentation, and that camera/movement/collision remain
  unchanged.
- Test respawn and world reload; the mod manager's persistence across scene
  changes is not established. Review the current Phoenix log for plugin or
  AssetBundle errors if any check fails.
- Reflection targets private fields and an internal factory identified in the
  installed Phoenix assembly. A game update may change those contracts.
- The Unity `-nographics` build and bundle reload validate serialization, not
  HDRP rendering. The source toon shader is approximated with HDRP/Lit, and
  the model's dimensions are not yet matched against the stock avatar.
- The user-run test confirms the model now renders with colors after the
  builder began activating an HDRP asset. The earlier Vulkan shader-blob
  error is absent from the latest log. The build validates the bundled
  `HDRP/Lit` materials and color maps; remaining animation and model-quality
  checks are not yet established.
- Only the local shoulder-view model is in scope. Remote players, first-person
  arms/body, networking, and gameplay systems are not intentionally modified.

## References

- [Phoenix modding guide](../../docs/fortresscraft-phoenix-modding.md) —
  native package/plugin conventions and environment boundaries.
- [Storage Crates plugin project](../storage-crates-plugin/StorageCrates.Plugin.csproj) —
  existing build target and Phoenix assembly references.
- [Magia Exedra extraction handoff](../../../ma-ex-data/HANDOFF.md) — current
  export inventory and unresolved 3D-model search.
- [Phoenix developer discussion: Phoenix and Evolved](https://steamcommunity.com/app/1038080/discussions/0/604152368068619836/) —
  developer describes Phoenix as Unity HDRP and notes modding/custom assets
  as future-facing; this is not a player-model API specification.

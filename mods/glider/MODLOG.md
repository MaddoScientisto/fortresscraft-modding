# Glider mod log

## Route

Use Phoenix's native mod package for the item, recipe, and block-preview icon.
Use a `FortressCraftMod` plugin with Harmony for the narrow suit-panel,
movement, grapple-release, and fall-damage hooks that XML cannot provide.
Plugin source stays in `mods\glider-plugin`; its built plugin and
`0Harmony.dll` go into `mods\glider\1`.

## Verified static facts

- Target build: FortressCraft: Phoenix 1.03c. The inspected
  `Assembly-CSharp.dll` SHA-256 is
  `b3eff0cff3e6132d3af68f25abab2636daea265e7150fc1db5bf1a2f49f04463`;
  MVID `1f50d8de-a9f8-43bd-a3ff-2644082f0576`.
- `Xml\Items.xml` is loaded as `OverrideItemEntry[]`. Its XML type name is
  `ItemEntry`, preserving the `ArrayOfItemEntry` / `ItemEntry` serializer
  names. New item IDs are assigned by Phoenix; keys need the author's prefix.
- `SuitPanelScript.CanStoreInSuit` uses a hard-coded allowed-item list.
  `PlayerInventory.PrefersSuitInventory` controls automatic suit placement.
  Both are patched only for the Glider ID.
- `ModRegistrationData.OnVerifySuitUpgrades` receives
  `ModVerifySuitUpgradeParameters`, whose `Player` can be checked for the
  local player's suit-only Glider count.
- The post-resolution `LocalPlayerScript.ApplyMovement` method copies the
  resolved velocity and movement flags back to the player. Capping negative
  vertical velocity there leaves the current tick's resolved position intact.
- `LocalPlayerScript.UpdateMovement` captures the incoming vertical movement
  before applying the resolved movement. Its Survival-mode fall-damage branch
  checks that value against `-0.25`, and reads `mbDisableFallDamage` before
  applying damage and potentially causing a fall death. The velocity cap
  alone can therefore be too late to protect against damage from a high-speed
  impact in that same update.
- REA identifies `mbDisableFallDamage` as a public Boolean field
  (`0x04002b8c`) and confirms its read in `UpdateMovement` (`0x060024b8`, IL
  offset 4075). The plugin temporarily sets it only when the Glider is
  equipped and actively gliding, then restores the previous value in a
  Harmony finalizer. This does not disable ordinary fall damage.
- `UpdateMovementInput` (`0x060024c2`) receives the public
  `LocalPlayerScript.MovementResolutionData` class and a delta-time float.
  The ordinary airborne-input path uses a `60 * deltaTime` response
  coefficient, which can almost replace horizontal velocity with the
  requested direction each frame. The plugin filters that result before
  collision resolution, limiting heading changes to 70 degrees per second and
  retaining at least 50% of horizontal speed captured at glide start when it
  was above 0.1 units per second.
- When an equipped Glider's Jump input is held while airborne, the movement
  prefix clears `mbGrapple` and `mbWinching` before Phoenix copies them into
  movement data. It does not clear `mVelocity`. The native
  `SurvivalGrapplingHook.Update` path observes `mbGrapple == false` during
  reeling, starts the grapple-hook disable timer, and moves the hook to its
  put-away state.
- If grapple/winch flags become active during a glide session, that session is
  ended. If Jump was held at interruption, a release is required before a
  fresh Jump press can release the grapple and start a new glide. A grapple
  begun without a preceding glide can still be released by holding Jump.
- On glide entry, the plugin initializes its fall-speed envelope from the
  current descent speed, then reduces the allowed speed toward 1 world unit
  per second at 6 units per second squared. The scoped fall-damage guard stays
  active during valid glide input, including while the envelope is reducing
  high descent speed.
- `PhoenixInput.GetButton("Jump", null)` and the game's pause, cursor, console,
  text-input, and movement-allowed guards are used instead of a hard-coded key.
- `ManufacturerRecipes.xml` is a supported recipe-set filename and
  `TinBar` is the single test cost. The item sprite key is matched to a PNG
  stem in `BlockPreview`.

## Asset and validation

The glider icon was generated for this mod and fitted to the game's observed
64x64 block-preview icon size. The first deployed build used a 5 world
units-per-second cap, which the user confirmed worked. The user later reported
that the revised 2.5-unit cap still felt too fast. The 1-unit cap and
fall-damage guard were then tested by the user, who reported a death after
exiting a high-momentum grapple and overly responsive steering. This revision
adds reciprocal grapple/glide cancellation with a Jump release/repress gate,
gradual reduction of descent speed, and softer horizontal inertia: a
70-degree-per-second turn limit and 50%-of-starting-speed floor. These tuning
values and cancellation behavior need manual retest.

`dotnet build mods\glider-plugin\Glider.Plugin.csproj --configuration Release`
succeeded for this revision with zero warnings and errors. Both XML files
parsed; the item key, mod ID, sprite path, and one-Tin-Bar recipe agree. The
generated icon is 64x64 with transparency. The packaged `0Harmony.dll` matches
the pinned Harmony 2.4.2 .NET Framework 4.7.2 asset.

The agent did not launch the game. The existing Mods directory symlink points
to the workspace package, so rebuilding updates the deployed files without
replacing that link or copying package files. Reciprocal grapple/glide
cancellation, jump gating, fall-speed easing, momentum preservation, and
steering need a manual retest after restarting Phoenix.

# Equippable Glider - Feasibility Analysis

**Status:** The movement, item, recipe, icon, and suit-panel paths are now
implemented for the inspected Phoenix 1.03c build. The user reports that the
1-unit-per-second revision still allowed a death after exiting a high-momentum
grapple and allowed turns that felt too sharp. This revision releases an
active grapple when airborne glide input is held, makes a newly active grapple
cancel the glide, gates re-gliding until Jump is released and pressed again,
gradually eases descent speed, and relaxes horizontal momentum constraints.
These changes need a manual retest.

## Goal and scope

Add an equippable glider that reduces descent while the player holds the
existing Jump action (Space by default). It activates only while airborne and
descending, preserves the ordinary jump impulse, and provides no upward
thrust. If the player is grappled without an active glide session, holding
Jump with the equipped Glider releases the grapple before movement resolution
without clearing velocity. A grapple beginning during a glide cancels the
glide; if Jump was held, the player must release it before pressing again to
resume gliding or release the grapple.

## Findings

### Player movement and input

REA inspection of the installed Phoenix 1.03c assembly resolves the movement
flow:

1. The private, parameterless `LocalPlayerScript.UpdateMovement()` creates a
   `MovementResolutionData` and copies `mVelocity`, `mPosition`, and movement
   flags from `LocalPlayerScript` into it (`UpdateMovement` token
   `0x060024b8`, IL offsets `0x0058`-`0x0221`).
2. It calls `UpdateMovementInput(data, deltaTime)` at `0x022e`. That method
   reads the `"Jump"` action with `PhoenixInput.GetButton`; normal jump impulse
   is applied separately by `DoJump`.
3. The movement branches call `UpdateGravity` and `PlayerCollision.ResolveMovement`
   one or more times. `ResolveMovement` takes three booleans, two `Vector3`
   values, and a step-adjustment float, and returns a
   `PlayerCollision.ResolveMovementResults`; it does not take or mutate the
   player component's `MovementResolutionData` directly.
4. The final `ApplyMovement(data)` call is at `UpdateMovement` offset `0x0e34`.
   `ApplyMovement` copies `data.mVelocity` back to `LocalPlayerScript.mVelocity`
   at its offset `0x01fe`, then applies the resolved position to the player
   transform at `0x0300`. At the next movement tick, `UpdateMovement` copies
   that stored velocity back into the new movement data at `0x0062`-`0x0067`.

Gravity and velocity scale are also resolved. `UpdateGravity` subtracts
`WorldData.mrGravity * Time.deltaTime` from vertical movement in the ordinary
gravity path; fluid gravity uses a `0.1` multiplier and anti-gravity has its
own damping path. `CheckGravityLimits` clamps vertical movement against
`WorldData.mrMaxFallingSpeed * Time.deltaTime`. Therefore the stored vertical
movement value is compared to a per-tick, delta-time-scaled limit. A glider
limit expressed as a speed must use the same convention:
`glideMaxFallSpeed * Time.deltaTime`. Do not compare a per-second speed
directly to `mVelocity.y`.

`DoJump` changes the positive vertical movement and clears `mbGrounded`; the
glider need not patch this method. Capping only negative `mVelocity.y` leaves
the jump impulse and ascent alone. Likewise, do not change global gravity or
replace `PlayerCollision.ResolveMovement`: the resolver has many branches and
returns a custom collision result, while the final player velocity is already
stored at the end of the normal pipeline.

`UpdateMovementInput` runs before collision resolution and receives the public
`MovementResolutionData` object. Its ordinary air-control path moves horizontal
velocity toward the requested direction with a `60 * deltaTime` coefficient,
which nearly replaces the old direction each frame at common frame rates.
Phoenix has a separate just-grappled path with small input increments, but
gliding previously excluded that transient state.

### Minimum movement override

The smallest targeted movement change is a postfix on
`LocalPlayerScript.ApplyMovement(MovementResolutionData)`, the final resolver
called by `UpdateMovement()`. It copies the resolved velocity and movement
flags back to `LocalPlayerScript`; the postfix runs after that copy. Only while
the glider and held Jump action are active, clamp the stored negative y
component:

```text
if glider-equipped
   and Jump is held
   and gameplay input is allowed
   and mVelocity.y < 0
   and not grounded, riding, orbiting, flying-through, jetpacking,
       in fluid/magma, or in anti-gravity:
    if fall-speed envelope is uninitialized:
        allowedFallSpeed = max(1, -mVelocity.y / deltaTime)
    else:
        allowedFallSpeed = max(1, allowedFallSpeed - 6 * deltaTime)
    mVelocity.y = max(mVelocity.y, -allowedFallSpeed * deltaTime)
```

The current implementation uses a maximum fall speed of 1 world unit per
second, reduced from 5 and then 2.5 at the user's request. On glide entry, the
plugin records the current descent speed as the starting point of a fall-speed
envelope. It reduces the allowed speed by 6 world units per second squared
toward the 1-unit-per-second target, avoiding an immediate speed cap when
gliding begins during a fast fall. The envelope is applied as
`allowedFallSpeed * deltaTime` because Phoenix stores per-tick movement in
`mVelocity.y`. This is a tuning rate, not a measured balance value. Releasing
Jump stops applying the envelope, after which ordinary gravity accelerates the
fall again. Fluid, magma, riding, orbiting, fly-through, anti-gravity,
jetpack, and grounded states are excluded. When Jump is held in an otherwise
valid airborne state and the player was not already gliding, an active grapple
or winch is released before movement data is copied.

### Grapple release and horizontal momentum

When an equipped Glider's Jump input is held while airborne and the player is
not already gliding, the `UpdateMovement` prefix clears `mbGrapple` and
`mbWinching` without changing `mVelocity`. Phoenix's
`SurvivalGrapplingHook.Update()` observes that the reeling player is no longer
grappled, enters its put-away state, and starts the hook's disable timer. This
prevents `ApplyGrapple` from replacing the player's motion while keeping the
velocity that existed at release.

Conversely, if grapple/winch flags become active while a glide session exists,
that session is ended. If Jump was held when this happens, a latch ignores the
held input until the player releases Jump; only a subsequent press can start
another glide or release the grapple. If Jump was already released at
interruption, the next press is immediately eligible. A grapple started when
no glide session exists retains the direct Jump-to-release behavior. The code
uses the player's `mbGrapple`/`mbWinching` flags rather than the hook component
state, which may lag the player's release by a frame.

The glide session captures horizontal speed and direction when descent begins,
or when glide input releases a grapple while airborne. A postfix on
`UpdateMovementInput` applies a maximum turn rate of 70 degrees per second and
keeps horizontal speed at or above 50% of the captured speed. The momentum
constraint is enabled only when starting horizontal speed exceeds 0.1 world
units per second. Starting without meaningful horizontal momentum therefore
still allows an in-place glide. These provisional values soften the former
35-degree/75% constraints and need manual adjustment based on playtesting.

### Fall-damage suppression

`LocalPlayerScript.UpdateMovement()` captures the incoming vertical movement
in a local before it calls `ApplyMovement`. In Survival mode, its later
fall-damage branch checks that value against `-0.25`, requires the player to
be airborne and `mrFallDamageScaling > 0`, and skips damage when
`mbDisableFallDamage` is true. The branch can call the fall-death path when
damage takes health below zero. Because the movement postfix caps the stored
velocity only after the incoming value has been captured, that cap alone
cannot prevent damage from a high-speed impact in the same update.

REA confirms `mbDisableFallDamage` is a public Boolean field and that
`UpdateMovement` reads it in this guard (method token `0x060024b8`, field
token `0x04002b8c`, at IL offset 4075). The plugin's `UpdateMovement` prefix
temporarily sets the native flag only when the equipped Glider is actively
gliding: Jump input is allowed and held, and the player is airborne,
descending, and outside the movement exclusions. When gliding releases an
active grapple/winch, the guard applies on that same movement update. A
Harmony finalizer restores the previous flag value even if the original method
exits early or throws. Ordinary falls and other damage paths are not disabled.
This is statically verified against Phoenix 1.03c; the new behavior still
needs an in-game test.

Use Phoenix's `"Jump"` action, not a hard-coded Space key, so player bindings
are respected. In the inspected build, the relevant `LocalPlayerScript`
movement fields and `PhoenixInput.GetButton` are public. The patch also checks
`Console.IsOpen`, `UIManager.GamePaused`, `CursorShown`, `mbEditingTextField`,
`AllowMovement`, and `PhoenixInput.GameplayInputAllowed`; a postfix must apply
equivalent input guards because it still runs when the original input path
returns early. Harmony 2.4.2 supplies the postfix. Its .NET Framework 4.7.2
runtime `0Harmony.dll` is copied next to the .NET Standard 2.1 plugin. Static
compilation does not establish that Phoenix's Mono plugin loader resolves or
executes that assembly at runtime.

The inspected native `FortressCraftMod` callbacks include `LowFrequencyUpdate`
and entity, mob, and item-action hooks, but no per-player movement callback.
There is no Harmony-named DLL in the installed Phoenix `Managed` directory;
the plugin therefore packages its Harmony dependency beside the plugin DLL.
Do not add another loader as a workaround. Multiplayer/server authority and
synchronization are unverified; initial verification should remain
single-player.

### Equippable item and art

The 1.03c item path is established statically. `ItemEntry.LoadEntries` loads
mod `Xml\Items.xml` as `OverrideItemEntry[]`; the wrapper's
`XmlType(TypeName = "ItemEntry")` preserves the `ArrayOfItemEntry` /
`ItemEntry` XML names. Phoenix assigns the ID to a new author-prefixed key.
`Category=SuitUpgrade` provides categorization but does not bypass
`SuitPanelScript.CanStoreInSuit`'s hard-coded allowed-item list. The plugin
patches that method and `PlayerInventory.PrefersSuitInventory` only for the
Glider's dynamic ID, allowing both suit-panel placement and the usual
auto-placement path.

`ModRegistrationData.OnVerifySuitUpgrades` receives
`ModVerifySuitUpgradeParameters`, which contains the `Player`. The plugin
updates its local equipped flag using
`Player.mInventory.GetSuitItemCount(gliderId)`. This limits gliding to a Glider
in the suit inventory, not one carried in the main inventory.

The item sprite key matches a same-stem PNG in `BlockPreview`; Phoenix's icon
path uses the mod block-preview atlas. `ManufacturerRecipes.xml` is an
already-listed recipe-set filename, and the test recipe costs one `TinBar`.

No loose file or XML entry identifies a glider asset. A case-insensitive
raw-string scan of `resources.assets` and `sharedassets0.assets` through
`sharedassets2.assets` found no `glider` or jump-boot strings. This is not an
object-level asset inventory, so it does not establish that no reusable model
or icon exists.

## Recommended route

The implemented package is `mods/glider/1`; plugin source is
`mods/glider-plugin`, and the build emits `plugin_MaddoScientisto.Glider.dll`
and `0Harmony.dll` into the package. It contains a `SuitUpgrade` item, a
one-Tin-Bar `ManufacturerRecipes.xml` recipe, and a 64x64 generated
`BlockPreview` icon. The plugin patches suit acceptance, suit auto-placement preference, the
post-resolution downward-velocity cap, scoped grapple release/fall-damage
guarding, and pre-collision horizontal momentum steering. The existing native
plugin loader is used; no other loader is added.

Keep the downward-speed cap on `LocalPlayerScript.ApplyMovement`, the grapple
release/fall-damage guard on `LocalPlayerScript.UpdateMovement`, and horizontal
steering on `LocalPlayerScript.UpdateMovementInput`. Do not alter `DoJump`,
global gravity, collision resolution, or the transform. Tune movement values
using the game's delta-time-scaled `mVelocity` convention, not Unity Rigidbody
assumptions.

The general plugin and UI constraints are documented in the
[Phoenix modding guide](./fortresscraft-phoenix-modding.md). Do not add another
loader as a workaround.

## Manual acceptance checks

In a disposable single-player world, verify:

1. The Glider recipe appears and costs exactly one Tin Bar.
2. The item can be dragged into a suit slot and auto-placed by the usual
   inventory-move action.
3. Normal jump ascent is unchanged; holding Jump while descending gradually
   reduces fall speed toward the 1-unit-per-second limit, and releasing it
   restores ordinary acceleration.
4. Holding Jump from takeoff does not produce a second jump or extra lift.
5. In Survival mode, hold Jump while descending from a lethal height with the
   Glider equipped and confirm fall damage cannot kill the player. Compare
   against an ordinary fall without actively gliding.
6. While attached to a grapple and airborne, hold Jump with the Glider
    equipped. Confirm the hook releases, existing momentum is retained, and
    the fall-damage guard applies while descending.
7. Start gliding with horizontal momentum, try to stop and turn sharply, and
    confirm movement keeps at least 50% of its starting speed while direction
    changes are gradual. Start from rest and confirm in-place gliding remains
    possible.
8. While gliding, start a grapple. Confirm glide effects stop, Jump must be
    released before pressing it again, then confirm the new press releases the
    grapple while preserving momentum and resumes gliding when descending.
9. Grounded movement, riding, orbit/fly-through, fluid/magma, anti-gravity,
    jetpack, pause/console/text input, unequip, respawn, and save/reload remain
    correct.

The agent did not launch the game. The existing Mods directory symlink points
to the workspace package, so rebuilding updates the deployed plugin without
replacing that link or copying package files. Reciprocal grapple/glide
cancellation, jump gating, fall-speed easing, and horizontal momentum changes
are not runtime-verified until the user tests them.

## Evidence and build identity

Static inspection used the installed
`FortressCraftPhoenix_Data\Managed\Assembly-CSharp.dll` (SHA-256
`b3eff0cff3e6132d3af68f25abab2636daea265e7150fc1db5bf1a2f49f04463`, MVID
`1f50d8de-a9f8-43bd-a3ff-2644082f0576`). The installed version file says
`1.03c - Scrumping for cars`. REA static evidence for the movement,
collision, input, and native plugin surfaces is `ev_65b352ed033155481d8e0f91a65c262bdfc25a441316dfaf8a36fac39f0041ec`,
`ev_1b6dee1a602bfbb99af1dc415753f4e8096eb6f67e16a697e861659692fdc66b`,
`ev_3cd31174dd54732b2007e1085797771121903fc02c6966509dad7fb68db6fb2e`, and
`ev_4a6d26334c8276aad325b16bdf1fb8bdf3318424903670999823b4f60c5a0f37`.
The item and callback inspection additionally used
`ev_b0af76a45c9fcbaeee2e62c37beae25888db3b3eb2e45471421b897829019a34`,
`ev_98e7ad6a50a6cf4d64b633036d7e21e93e0dabb226919463059819fe2d996abb`,
and `ev_e9e1b5c1675a1eb8feda912e0ae3890a6db421a4ccf82947f98d2617725e63ad`.
The fall-damage field access was filtered from
`ev_98e7ad6a50a6cf4d64b633036d7e21e93e0dabb226919463059819fe2d996abb` as
`ev_26dfa78dfb2260179e7e2ad532b73570c2db55cf4d15774eb336ee2eb8cc2113`;
field metadata was filtered as
`ev_de1d684603ad0e096e0e7829c53177713cd88799826b054acfa549c636d72917`.
`UpdateMovementInput` metadata/body inspection is `ev_93a85a4cdfca729e4615344f64801c93ff8804916c8a46c87026ce9ef549ef15`;
grapple-state accesses are `ev_85da7c6e9cd4501e2a37942c2ff07896e0d1f65ff95b02d968b849a69ac72e99`
and `ev_7c809e980ecf32f89ee0f5dc1560c66075f613ab73827bf7ed94624eb0aa080c`.
These are file-backed metadata/CIL observations; the assembly was not loaded
or executed. The latest available `Player.log` records a previous `1.02b`
session, so runtime behavior on `1.03c` remains unverified. See the
[general Phoenix modding guide](./fortresscraft-phoenix-modding.md).

The [Phoenix Workshop](https://steamcommunity.com/app/1038080/workshop/)
was checked as the current native distribution/community surface. Its
existence does not verify this feature or an asset.

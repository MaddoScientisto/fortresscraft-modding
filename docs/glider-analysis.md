# Equippable Glider - Feasibility Analysis

**Status:** Concept analysis only. No mod code or assets were created, and no
in-game test was performed.

## Goal and scope

Add an equippable glider that reduces descent while the player holds the
existing Jump action (Space by default). Recommended first behavior: activate
only while airborne and descending, preserve the ordinary jump impulse, and
provide no upward thrust. Whether holding Space from takeoff should deploy the
glider immediately is a design choice; delaying deployment until descent is
the safer default.

## Findings

### Player movement and input

In the installed build, `LocalPlayerScript.UpdateMovement` copies velocity and
movement flags into `MovementResolutionData`, calls `UpdateMovementInput`, and
then resolves movement and collisions. `UpdateMovementInput` reads the
continuous `PhoenixInput.GetButton("Jump")` state; the ordinary jump and
creative jetpack paths also react to `GetButtonDown("Jump")`.

A plugin can detect the held action, but changing the player's transform or
velocity from an unrelated frame callback may be overwritten by the movement
step. A reliable gliding effect should be applied within the movement
calculation, for example by limiting downward speed while the equipped item is
active and the player is falling. The native plugin registration API does not
expose a player-movement callback, so reaching that point likely requires a
version-sensitive managed hook or equivalent verified interception.

The effect must not reuse the creative `mbJetPack` state: that state controls a
separate flight behavior. It should also avoid triggering while grounded,
ascending, riding a cart, grappling, or when gameplay input is blocked by a
console/text-entry UI. Multiplayer/server authority and synchronization are
unverified; initial verification should remain single-player.

### Equippable item and art

The assembly contains an `InvBaseItem.Slot.Boots` slot and an `InvEquipment`
component, but the latter is labelled `NGUI/Examples/Equipment`. This does not
prove that Phoenix's active player inventory has a supported modded equipment
path. The inspected native mod API has no dedicated item/equipment
registration method, and the documented mod XML loader does not load mod
`Items.xml`. A new glider item therefore needs an item-definition/equipment
solution before the movement behavior can be exposed to players.

No loose file or XML entry identifies a glider asset. A case-insensitive
raw-string scan of `resources.assets` and `sharedassets0.assets` through
`sharedassets2.assets` found no `glider` or jump-boot strings. This is not an
object-level asset inventory, so it does not establish that no reusable model
or icon exists.

## Recommended route

Use the native Phoenix plugin loader, but treat both item integration and
movement interception as unresolved engineering work. First prove the
equipment path and held-item detection. Then prototype the movement effect
with placeholder art and a temporary test condition before adding a new item
definition or final visual.

Prefer a descent-speed cap over changing global gravity: it keeps the effect
local to the glider, can stop when the player releases Space, and avoids
changing other physics. Tune the cap against the actual movement step rather
than assuming Unity's Rigidbody gravity controls this player.

The general plugin and UI constraints are documented in the
[Phoenix modding guide](./fortresscraft-phoenix-modding.md). Do not add another
loader as a workaround.

## Manual acceptance checks

In a disposable single-player world, verify:

1. Normal jump apex and ascent are unchanged.
2. Holding Space while descending slows the fall; releasing it restores normal
   descent promptly.
3. Holding Space from takeoff does not cause a second jump or extra lift.
4. Grounded movement, low ceilings, grapple, cart, fluid, creative jetpack,
   pause/console/text input, unequip, respawn, and save/reload remain correct.
5. The glider has no effect unless the intended item is equipped.

Do not report the mod as working based on a successful build or static
inspection. The movement and item behavior need a manual game test.

## Evidence and build identity

Static inspection used the installed
`FortressCraftPhoenix_Data\Managed\Assembly-CSharp.dll` (SHA-256
`add39ad16698e9b2002c37737ede69b0478c8c852e08f9bac4264b93ccade049`, MVID
`09af20cc-aa55-4f4f-a357-0da5812d2a4f`), including `LocalPlayerScript`,
`InvEquipment`, `InvBaseItem`, and the native plugin registration types. The
installed version file says `1.03a - Scrumping for cars`; the latest available
`Player.log` records a previous `1.02b` session. Runtime behavior on `1.03a`
has not been verified. See the
[general Phoenix modding guide](./fortresscraft-phoenix-modding.md).

The [Phoenix Workshop](https://steamcommunity.com/app/1038080/workshop/)
was checked as the current native distribution/community surface. Its
existence does not verify this feature or an asset.

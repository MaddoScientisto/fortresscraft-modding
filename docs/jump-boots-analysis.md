# Jump Boots - Feasibility Analysis

**Status:** Concept analysis only. No mod code or assets were created, and no
in-game test was performed.

## Goal and scope

Add equippable boots that raise the player's maximum jump apex by one terrain
block while equipped. "One block higher" should mean one block above the
unmodified jump apex under the same world, movement, and equipment conditions,
not merely a larger initial impulse or easier step-up.

Crafting materials, research unlock, stacking with other movement effects, and
whether the boots can be worn with other footwear are not specified yet.

## Findings

### Player movement

The installed Phoenix assembly has `LocalPlayerScript.UpdateMovement`,
`UpdateMovementInput`, and `DoJump`. Movement state is copied into a
`MovementResolutionData`, jump input is processed there, and the resulting
movement is collision-resolved before being applied. `DoJump` calculates the
vertical velocity from the world's jump-speed and gravity values.

This makes a normal plugin `Update()` write to the player's transform or
velocity a risky implementation: the movement step may overwrite it or resolve
it against collisions at a different point in the tick. There is no dedicated
player-jump callback in the inspected native mod-registration surface. A
behavioral implementation therefore needs a build-specific hook into the jump
path, or another precisely timed way to modify the resolved jump state. The
current native plugin loader is the preferred host; adding BepInEx or another
loader is not warranted.

The game also uses the "Jump" action for creative jetpack behavior. A boot
change must affect the normal jump impulse only, not add lift, alter jetpack
activation, or change grapple, cart, or flight movement.

### Equipment and item definition

The assembly contains `InvEquipment`, an `InvBaseItem.Slot.Boots` slot, and
attachment points. However, `InvEquipment` is labelled
`NGUI/Examples/Equipment`; its presence proves that equipment-related code
exists, not that Phoenix's current player inventory or survival HUD uses it.

The native mod API inspected for this build exposes entity, UI, mob, ore, and
item-action hooks, but no dedicated mod item/equipment registration method.
This note is based on Phoenix 1.03a and predates the 1.03c finding that the
native loader reads mod `Xml\Items.xml` as `OverrideItemEntry[]`; see the
[Glider analysis](./glider-analysis.md). Item XML support does not by itself
admit a custom ID into the hard-coded suit-panel list, so the actual
player-facing equipment path still needs a focused patch and runtime test.

### Candidate boot assets

No loose asset filename or `Default` XML entry identifies a jump boot or
glider. A case-insensitive raw-string scan of the installed
`resources.assets` and `sharedassets0.assets` through `sharedassets2.assets`
found no `jump...boot`, `boot...jump`, or `glider` strings. This is not an
object-level Unity asset inventory: differently named assets, referenced
textures, or content in other files may still exist. The proposed unused boot
model/icon is unconfirmed; do not plan on reusing it until its Unity object,
mesh/texture, and references are inspected.

## Recommended route

Treat this as a code-backed feature, not an XML-only content mod. Before
building the wearable:

1. Trace whether the current player inventory uses `InvEquipment` or another
   equipment path, and whether a plugin can add an item to that path without
   replacing unrelated inventory UI.
2. Confirm whether the native plugin can identify the equipped item on the
   local player and how that state is saved.
3. Locate the actual jump impulse branch and measure the stock apex in-game.
   Use that baseline to target exactly one additional block; do not choose an
   arbitrary velocity multiplier.
4. Inspect the serialized Unity assets with an object-level asset viewer.
   Reuse an asset only after its object name, contents, and use references are
   confirmed. Otherwise use original mod-owned art.

The main risk is item/equipment integration, not the existence of a jump
calculation. A first vertical slice should prove that the intended item can be
equipped and detected before tuning movement or creating final art.

## Manual acceptance checks

In a disposable single-player world, compare normal and equipped jumps from
the same flat surface. Measure the feet/collider apex against block boundaries
and confirm the equipped jump is one block higher. Also check a low ceiling,
uneven ground, ordinary step-up, grapple, cart, creative jetpack, unequipping,
respawn, and save/reload. Confirm there is no extra upward force when the boots
are absent and no collision clipping when they are equipped.

Static inspection does not prove that an item can be equipped or that the
measured apex is correct. The user should test manually and report the current
`Player.log` if the plugin or movement behavior fails.

## Evidence and build identity

Static inspection used the installed
`FortressCraftPhoenix_Data\Managed\Assembly-CSharp.dll` (SHA-256
`add39ad16698e9b2002c37737ede69b0478c8c852e08f9bac4264b93ccade049`, MVID
`09af20cc-aa55-4f4f-a357-0da5812d2a4f`), including `LocalPlayerScript`,
`InvEquipment`, `InvBaseItem`, `ModRegistrationData`, and `ModManager`.
The installed version file says `1.03a - Scrumping for cars`, while the
latest available log is from a `1.02b` session; see the
[general Phoenix modding guide](./fortresscraft-phoenix-modding.md) for that
build distinction and the supported mod-data boundaries.

The [Phoenix Workshop](https://steamcommunity.com/app/1038080/workshop/)
was checked as the current native distribution/community surface. Its
existence does not verify this feature or an asset.

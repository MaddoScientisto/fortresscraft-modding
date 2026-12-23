# Glider

Adds a non-stacking `SuitUpgrade` item named Glider. Craft one for one Tin Bar.
Place it in the suit panel and hold the configured Jump action while descending
to gradually reduce the fall speed toward 1 world unit per second. The
reduction rate is 6 world units per second squared, so engaging the Glider does
not immediately brake a fast fall. While actively gliding, fall damage is
suppressed for that movement update. The glider does not add lift or change the
current jump.

Holding Jump while airborne releases an active grapple without clearing your
velocity. Starting a grapple during a glide cancels the glide; release Jump and
press it again before using the Glider to release that grapple. Horizontal
momentum is retained: when gliding starts above 0.1 units per second, turns are
limited to 70 degrees per second and speed cannot drop below 50% of the
starting horizontal speed. Starting without horizontal momentum still allows
gliding in place.

The plugin patches only the Glider's suit-slot acceptance/auto-placement and
the player's movement, grapple, and fall-damage paths. It requires Phoenix's
native plugin loader and ships Harmony 2.4.2 (`0Harmony.dll`) beside the
plugin, with its MIT license. It does not use BepInEx or MelonLoader.

## Build

Set `FortressCraftPhoenixManagedDir` to the installed Phoenix
`FortressCraftPhoenix_Data\Managed` directory, then build
`mods\glider-plugin\Glider.Plugin.csproj`. The plugin and its Harmony runtime
are emitted into this versioned package.

## Verification status

The plugin builds locally with zero warnings or errors. This revision makes
grapple and glide cancel each other, adds a Jump release/repress gate when a
grapple interrupts gliding, softens horizontal momentum constraints, and
gradually reduces descent speed. Restart Phoenix and manually retest these
changes. No game installation files or save data are modified.

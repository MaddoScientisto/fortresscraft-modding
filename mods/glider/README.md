# Glider

Adds a non-stacking `SuitUpgrade` item named Glider. Craft one for one Tin Bar.
Place it in the suit panel and hold the configured Jump action while descending
to cap the fall speed at 1 world unit per second. While actively gliding, fall
damage is suppressed for that movement update. The glider does not add lift or
change the current jump.

Holding Jump while airborne also releases an active grapple without clearing
your velocity. If the glide starts with horizontal momentum above 0.1 units per
second, it limits turns to 35 degrees per second and preserves at least 75% of
the starting horizontal speed. Starting without horizontal momentum still
allows gliding in place.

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

The user reports that the previous 1-unit-per-second revision still allowed a
death after exiting a high-momentum grapple and that steering felt too
responsive. This revision releases the grapple while preserving velocity and
adds horizontal turn/speed limits. It needs a manual retest after restarting
Phoenix. The plugin builds locally with zero warnings or errors. No game
installation files or save data are modified.

# Glider

Glider adds a wearable suit upgrade that slows your descent while you hold
Phoenix's Jump action. It does not provide lift.

## What it does

- Craft one Glider for one Tin Bar. The recipe is tier 0 and can be crafted
  anywhere.
- Put the Glider in a suit slot. While airborne and descending, hold Jump to
  ease your fall toward 1 world unit per second. It takes time to slow a fast
  fall.
- Active gliding suppresses fall damage for that movement update.
- The Glider preserves horizontal momentum. When gliding starts with enough
  speed, turns are limited to 70 degrees per second and speed stays above half
  the starting speed.
- Holding Jump while airborne releases an active grapple. A grapple started
  during a glide interrupts it. Release Jump before pressing it again to
  resume gliding or release that grapple.

## Requirements

- FortressCraft: Phoenix 1.03c.
- Phoenix's native mod and plugin loader.
- No separate Harmony installation is needed. The package includes Harmony
  2.4.2 and its MIT license.

The latest movement changes build cleanly, but still need an in-game retest.
Multiplayer behavior has not been verified. Test in a disposable single-player
world first.

## Install

After publication, subscribe through Steam Workshop and enable Glider in
Phoenix's mod manager.

For a local install, place the version folder under
`<ModsRoot>\MaddoScientisto.Glider\`. Keep `mod.config`, `Xml`, the plugin DLL,
and `0Harmony.dll` together. Restart Phoenix after installing or updating.
Do not install BepInEx or MelonLoader for this mod.

## Remove

Back up your world and remove the Glider from suit slots and inventories
before disabling or unsubscribing. Removing the mod while its item remains in a
save has not been tested.

## Troubleshooting

Check `Player.log` at
`%USERPROFILE%\AppData\LocalLow\ProjectorGames\FortressCraftPhoenix\Player.log`.
If the plugin fails to load, confirm that Phoenix's native loader can see both
`plugin_MaddoScientisto.Glider.dll` and `0Harmony.dll` in the version folder.
Include the relevant log entries when reporting a problem.

## Credits and license

- The Steam preview is AI-generated artwork made with the image-generation
  tool available in Copilot. The tool did not expose the model name. It is
  illustrative art, not a gameplay screenshot.
- The in-game Glider icon was generated for this mod. Its model attribution
  was not recorded.
- The mod code does not yet declare a license. Add one before permitting
  reuse or redistribution.
- Harmony 2.4.2 is distributed under the MIT license included in the package.
- Development used GitHub Copilot in VS Code. The model name is not available
  for this session.

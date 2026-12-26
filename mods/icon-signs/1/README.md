# Icon Signs and Hopper Projector

Icon Signs adds a craftable sign with a searchable picker for Phoenix's
research icons. The experimental Hopper Projector displays an icon and count
for an item in an adjacent hopper.

## Features

- Open an Icon Sign to search and select an icon.
- Keep the sign upright or set it to show the first item in an adjacent
  hopper. The sign remembers its manually selected icon when hopper mode is
  off.
- Place a Hopper Projector next to a hopper to display its first occupied
  inventory slot above a short blue holographic beam.
- The sign and projector check the block below first, then the other five
  face-adjacent blocks. They use the first matching hopper with an item.
- The projector does not combine multiple slots. If no adjacent hopper has an
  item, the beam remains visible with an `x0` count and no item icon.
- The optional Rubbish Hopper integration uses its terrain key. The Rubbish
  Hopper works without Icon Signs, and the projector also works with Phoenix's
  stock hoppers.

## Requirements and status

- FortressCraft: Phoenix 1.03c.
- Phoenix's native mod and plugin loader. No additional mod loader is
  required.
- Multiplayer behavior has not been verified.

The plugin builds against the inspected Phoenix assemblies with no warnings
or errors. The picker, icon rendering, projector, save and reload behavior,
and network synchronization still need manual in-game verification. The
projector is experimental. Test in a disposable single-player world before
relying on it.

## Install

After publication, subscribe through Steam Workshop and enable Icon Signs in
Phoenix's mod manager.

For a local install, place the version folder under
`<ModsRoot>\MaddoScientisto.IconSigns\`. Keep `mod.config`, `Xml`, and
`plugin_MaddoScientisto.IconSigns.dll` together. Restart Phoenix after
installing or updating.

## Remove

Back up your world and remove the Icon Sign and Hopper Projector blocks before
disabling or unsubscribing. Behavior for saved blocks after removing the mod
has not been tested.

## Troubleshooting

Check `Player.log` at
`%USERPROFILE%\AppData\LocalLow\ProjectorGames\FortressCraftPhoenix\Player.log`.
If the plugin does not load, confirm that the DLL is in the version folder
and that Phoenix's native loader accepts it. Include relevant log entries
when reporting a problem.

## Credits and license

- The included block icons and Steam preview are AI-generated artwork made
  with image-generation tools available in Copilot. The tools did not expose
  their model names. The Steam preview is illustrative art, not a gameplay
  screenshot.
- Development used GitHub Copilot in VS Code. The model name is not available
  for this session.
- The mod code does not yet declare a license. Add one before permitting
  reuse or redistribution.

# Storage Crates

A native FortressCraft: Phoenix mod that adds a craftable, manually operated
storage crate. Nearby modded crates are grouped into a shared inventory.

## Requirements

- FortressCraft: Phoenix with its native mod manager.
- No external mod loader is required.
- The installed game reports version 1.00 Early Access. The latest mod test
  was user-reported; compatibility with other game builds has not been
  verified.

## Install

Subscribe to this Workshop item, restart Phoenix, and enable **Storage Crates**
for the world in the mod selection screen. Phoenix may show a security
confirmation for the plugin on first use; review the plugin before approving
it.

## Crafting and use

After **Base Building** is available, craft **Wooden Storage Crate** in the
Manufacturer / Manufacturing Plant storage list for five Wooden Planks. Place
crates adjacent to each other to form a group.

## Compatibility and limitations

- The modern crate panel opens and adjacent crates display a shared group
  inventory in the latest user-reported test.
- Manual item transfer, automation isolation, save/reload, and multiplayer
  behavior have not been independently verified.
- Sorting is not implemented.
- The mod references Phoenix's existing `StorageCrate` icon key and does not
  bundle the game's icon artwork; the icon's availability has not been
  confirmed.

Use a disposable world and keep a backup before testing. Removing or disabling
the mod from a world containing crates has not been tested.

## Troubleshooting

Confirm that the mod is enabled for the world and that any plugin security
confirmation was reviewed. For errors, inspect:

```text
%USERPROFILE%\AppData\LocalLow\ProjectorGames\FortressCraftPhoenix\Player.log
```

## Credits and release terms

- Mod ID / author prefix: `MaddoScientisto`.
- Uses Phoenix's native mod API and built-in crate window; no external loader
  or third-party assets are bundled.
- Code license: not yet selected.
- AI assistance and model disclosure: not yet documented.

## Changelog

- `1` — Initial Workshop release candidate.

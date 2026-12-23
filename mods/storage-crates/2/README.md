# Storage Crates for FortressCraft: Phoenix

**Release 2 — experimental; not fully tested**

Add a craftable wooden crate for manually storing items in FortressCraft:
Phoenix.

## How it works

- Craft **Wooden Storage Crate** from five Wooden Planks in the
  Manufacturer / Manufacturing Plant after **Base Building** is available.
- Place crates next to one another to connect them into a shared inventory.
  Each crate adds storage, up to the maximum connected-group size supported by
  Phoenix; the practical maximum has not been verified.
- Sorting is not implemented. The mod does not add automation support.

## Requirements and compatibility

- FortressCraft: Phoenix with its native mod manager.
- No external mod loader is required.
- Built for the Phoenix build used during development. Compatibility with other
  game builds has not been verified.

## Install

Subscribe to this Workshop item, restart Phoenix if needed, and enable
**Storage Crates** for the world. If Phoenix displays a plugin security
confirmation, review the plugin before approving it.

## Limitations and testing

This is an experimental release and has not been fully tested. The latest
user-reported test confirmed that the crate panel opens and adjacent crates
share an inventory.

- The practical maximum connected-group size has not been verified.
- Manual item transfers, automation behavior, and save/reload have not been
  independently verified.
- Multiplayer has not been tested. Compatibility with other Phoenix builds is
  also unverified.
- Removing or disabling the mod from a world containing crates has not been
  tested.
- This release works around a Phoenix holographic-map
  `IndexOutOfRangeException` for affected crates: it skips only that crate's
  map visual and logs one warning. Saved orientation and inventory remain
  unchanged. This workaround has not yet been verified in-game.

Use a disposable world and keep a backup before testing.

## Technical notes

Implementation details and supporting evidence are in
[`../../../docs/storage_crates.md`](../../../docs/storage_crates.md).

## Troubleshooting and bug reports

Make sure the mod is enabled for the world and review any plugin security
confirmation. For problems, please [report a bug on GitHub
Issues](https://github.com/MaddoScientisto/fortresscraft-modding/issues).
Include the Phoenix version, steps to reproduce, expected and actual behavior,
and relevant `Player.log` details:

```text
%USERPROFILE%\AppData\LocalLow\ProjectorGames\FortressCraftPhoenix\Player.log
```

## Source and disclosure

- Source code: [MaddoScientisto/fortresscraft-modding](https://github.com/MaddoScientisto/fortresscraft-modding)
- Disclosure: Agents were used to write the code.

## Changelog

- **2** — Work around the Phoenix holographic-map face-rotation exception for
  affected crates without changing their saved orientation or inventory.
- **1** — Initial Workshop release candidate with craftable wooden crates and
  adjacent shared storage.

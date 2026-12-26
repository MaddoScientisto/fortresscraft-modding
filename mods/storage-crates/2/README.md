# Storage Crates for FortressCraft: Phoenix

**Release 2 — experimental; not fully tested**

Add a craftable wooden crate for manually storing items in FortressCraft:
Phoenix.

## How it works

- Craft **Wooden Storage Crate** from five Wooden Planks in the
  Manufacturer / Manufacturing Plant after **Base Building** is available.
  The recipe takes about one second in the Company Manufacturing Plant; the
  same shared recipe is about 0.1 seconds in standard/Basic plants before speed
  multipliers.
- Place crates next to one another to connect them into a shared inventory.
  Each crate adds storage, up to the maximum connected-group size supported by
  Phoenix; the practical maximum has not been verified.
- The block uses Phoenix's built-in wooden-crate graphic and is configured to
  be paintable.
- Quick transfers work in both directions: Ctrl-click transfers a full stack,
  Shift-click transfers up to 10 items, and Ctrl+Shift-click transfers one.
  Capacity limits leave any unaccepted remainder at the source. Compatible
  deposits merge before using empty group slots; normal click-and-drag remains
  available.
- Sorting is not implemented. The mod does not add automation support.

## Requirements and compatibility

- FortressCraft: Phoenix with its native mod manager.
- No external mod loader is required.
- Built for the Phoenix build used during development. Compatibility with other
  game builds has not been verified.

## Install

Subscribe to the [Storage Crates Workshop item
(#3861198883)](https://steamcommunity.com/sharedfiles/filedetails/?id=3861198883),
restart Phoenix if needed, and enable **Storage Crates** for the world. If
Phoenix displays a plugin security confirmation, review the plugin before
approving it.

## Limitations and testing

This is an experimental release and has not been fully tested. The latest
user-reported test confirmed that the crate panel opens and adjacent crates
share an inventory.

- The practical maximum connected-group size has not been verified.
- Quick-transfer behavior, painting, automation isolation, and save/reload
  have not been independently verified in the latest build.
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

- **2** — Add hopper-style quick transfers, use Phoenix's wooden-crate graphic,
  enable paintability, shorten the Company plant craft time, and work around
  the holographic-map face-rotation exception without changing saved
  orientation or inventory.
- **1** — Initial Workshop release candidate with craftable wooden crates and
  adjacent shared storage.

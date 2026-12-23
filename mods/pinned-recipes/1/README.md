# Pinned Recipes for FortressCraft: Phoenix

**Release 0.3 — experimental; not fully tested**

Pin recipes while playing and keep an at-a-glance view of their ingredients
and your current inventory.

## Features

- Add or remove recipe pins from Self-Craft, manufacturing, and Toolkit
  Handbook material and machine-output pages.
- Clear every recipe pin at once with `Unpin All` from Self-Craft or
  manufacturing.
- View pinned recipes with machine and output icons, ingredient requirements,
  inventory counts, and progress in a HUD panel that grows with its contents
  and scrolls on overflow, up to the bottom of the screen.
- A pin count represents recipe batches. For multi-output recipes, the card
  shows both batches and total output, for example `x2 (18 total)` when each
  batch yields 9. Long names ellipsize before the total, which is aligned near
  the divider. Ingredient requirements still scale by batch count, not output
  yield.
- `Pin +1` stays in a fixed position; `Unpin` and `Unpin All` appear to its
  left, with `Unpin All` at the far left.
- Shared inventory is allocated top-to-bottom in recipe-list order, so the
  same items are not counted as fulfilling multiple recipe bars.
- Successful output retrieval from the shared Toolkit manufacturing UI or
  world-hover Q (`Extract`) pickup automatically reduces the matching pin by
  the complete recipe batches collected.
- Pin order and batch counts are saved in client-local settings and restored
  across worlds and game restarts. Recipes unavailable in the current world
  remain listed and can be unpinned.
- The panel is informational only: it does not craft, reserve, move, or
  consume items.

## Requirements and compatibility

- FortressCraft: Phoenix with its native mod manager.
- No external mod loader is required.
- Built for the Phoenix build used during development. Compatibility with
  other game builds has not been verified.

## Install

Subscribe to this Workshop item, restart Phoenix if needed, and enable
**Pinned Recipes** for the world. If Phoenix displays a plugin security
confirmation, review the plugin before approving it.

## Limitations and testing

This is an early release and has not been fully tested. Limited testing has
confirmed that the panel and inventory counts display, the Handbook controls
appear on a multi-recipe page and on Simplified Experimental Pod, and a Pin
action can be triggered.

The following are not yet verified:

- Unpin/decrement behavior, including removing a recipe when its count reaches
  zero; automatic decrement after Toolkit or Q/`Extract` output retrieval,
  including multi-output stacks; and `Unpin All` clearing the crafting UI's
  entire pin list.
- Handbook control placement on machine-output pages, including Research
  Assembler outputs.
- Ingredient totals and progress when a recipe is pinned multiple times;
  long-name truncation and total alignment; and stable pin-control placement.
- Handbook pages with no recipes, and behavior after changing recipes or
  rebuilding the interface.
- The machine icons in recipe headers and the content-sized panel's scrollbar
  layout on overflow.
- Pin/unpin controls on older crafting or Handbook screens that do not use
  Phoenix's shared Toolkit; world-hover Q/`Extract` pickup is handled separately.
- Multiplayer behavior and compatibility with other Phoenix builds.

Pin persistence is implemented but has not yet been verified in-game.
Files written by the first persistence build contain only a schema version and
cannot restore the pins that were in memory; those recipes must be pinned
again after updating.
Automatic decrement is attempted only after output removal and an inventory
increase confirm collection. If the machine's output cannot be matched
unambiguously to a pinned recipe, its pins are left unchanged.

## Troubleshooting and bug reports

Make sure the mod is enabled for the world and review any plugin security
confirmation. For problems, please [report a bug on GitHub
Issues](https://github.com/MaddoScientisto/fortresscraft-modding/issues).
Include the Phoenix version, steps to reproduce, expected and actual behavior,
and relevant `Player.log` details:

```text
%USERPROFILE%\AppData\LocalLow\ProjectorGames\FortressCraftPhoenix\Player.log
```

## Source, disclosure, and permission

- Source code: [MaddoScientisto/fortresscraft-modding](https://github.com/MaddoScientisto/fortresscraft-modding)
- Disclosure: Agents were used to write the code.
- Permission is granted for partial or total usage of the code in the original
  game.

## Changelog

- **Unreleased** — save ordered recipe keys and batch counts in client-local
  settings using Phoenix's shipped JSON library; restore pins across worlds
  and restarts, retaining unavailable recipes for removal.
- **0.3** — Show total output for multi-output recipes; prevent long recipe
  names from overlapping totals and align totals near the divider; keep
  `Pin +1` fixed as `Unpin` and `Unpin All` expand to the left.
- **0.2** — Added Handbook pin controls for machine-output recipes and fixed
  recipe-section matching; added `Unpin All` to Self-Craft and manufacturing;
  added machine icons and a content-sized HUD panel that scrolls on overflow,
  up to the bottom of the screen; added automatic pin decrement after confirmed
  Toolkit and Q/`Extract` manufacturing output collection; changed ingredient
  progress to allocate inventory sequentially across pinned recipes.
- **0.1** — Initial experimental release.

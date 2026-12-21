# Pinned Recipes for FortressCraft: Phoenix

**Release 0.2 — experimental; not fully tested**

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
- Pin counts are per recipe, so pinning the same recipe more than once
  increases the displayed ingredient totals.
- Successful output retrieval from the shared Toolkit manufacturing UI
  automatically reduces the matching pin by the complete recipe batches
  collected.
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
  zero; automatic decrement after output retrieval; and `Unpin All` clearing
  the crafting UI's entire pin list.
- Handbook control placement on machine-output pages, including Research
  Assembler outputs.
- Ingredient totals and progress when a recipe is pinned multiple times.
- Handbook pages with no recipes, and behavior after changing recipes or
  rebuilding the interface.
- The machine icons in recipe headers and the content-sized panel's scrollbar
  layout on overflow.
- Older crafting or Handbook screens that do not use Phoenix's shared Toolkit.
- Multiplayer behavior and compatibility with other Phoenix builds.

Pins are held in memory only; they do not persist across worlds or game
restarts. Automatic decrement is attempted only after output removal and an
inventory increase confirm collection. If the machine's output cannot be
matched unambiguously to a pinned recipe, its pins are left unchanged.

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

- **0.2** — Added Handbook pin controls for machine-output recipes and fixed
  recipe-section matching; added `Unpin All` to Self-Craft and manufacturing;
  added machine icons and a content-sized HUD panel that scrolls on overflow,
  up to the bottom of the screen; added automatic pin decrement after confirmed
  Toolkit manufacturing output collection.
- **0.1** — Initial experimental release.

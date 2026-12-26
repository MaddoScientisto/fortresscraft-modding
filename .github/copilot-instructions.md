# Copilot instructions

## Project boundaries

- Keep all mod source, build output, extracted/derived research data, and
  documentation inside this workspace.
- Treat the Phoenix and Evolved installs, user data/saves, and Workshop folders
  as read-only. For explicitly requested local Phoenix deployment only, the
  canonical `Mods` root may receive a directory symbolic link to a workspace
  package. Never copy package files, overwrite or remove existing entries, or
  modify other files there.
- In-game testing is manual. Do not launch or control the game, change user
  settings or saves, or install another loader. The user tests and reports
  results; inspect logs read-only when needed.
- Use generic paths in documentation, such as `%LOCALAPPDATA%` and
  `SteamLibrary\steamapps\...`; never include this machine's drive letters or
  user name.

## Research and evidence

- Work against FortressCraft: Phoenix, not FortressCraft Evolved. The supplied
  `FortressCraft` install is Evolved. Treat its modding PDF and data as
  historical comparison only; do not assume its APIs, framework target,
  numeric IDs, texture indices, or file layout apply to Phoenix.
- Before relying on game behavior, inspect the installed Phoenix build and its
  managed assembly/data with REA. Read
  `docs/fortresscraft-phoenix-modding.md` first, then the relevant focused
  document. Use installed source-of-truth artifacts rather than guesses.
- Separate static evidence from runtime evidence. Assembly metadata and CIL
  establish types, fields, call paths, and parser contracts; they do not prove
  a mod works in-game. Compare XML against the actual loader and shipped data.
  Treat an example mod as evidence only for the features it actually contains.
- When a mod fails, inspect the current game log and trace the reported path
  into the game or plugin code. State the observed failure, identify the
  unverified hypothesis, make a focused fix, and rebuild. Do not claim runtime
  success until the user confirms the manual test.

## Phoenix modding conventions

- Prefer Phoenix's built-in mod manager and supported XML formats. Do not add
  BepInEx, MelonLoader, or another loader as a workaround.
- `Xml\TerrainData.xml` is deserialized as `OverrideTerrainDataEntry[]` while
  retaining the `ArrayOfTerrainDataEntry`, `TerrainDataEntry`, and
  `ValueEntry` XML names. Recipe files use `ArrayOfCraftData` and `CraftData`,
  and only recipe-set filenames already listed by the game's
  `Default\Data\RecipeSets.xml` are loaded from mods. Do not assume arbitrary
  XML files, new recipe sets, research definitions, or item definitions are
  supported.
- Use unique author-prefixed keys for new content and let Phoenix assign
  numeric IDs. Never copy Evolved numeric IDs into Phoenix content.
- XML fields such as `hasEntity` or `ObjectName` do not by themselves bind a
  new mod key to a built-in entity. When XML cannot provide the behavior, use
  Phoenix's native plugin registration API and verify the entity/UI path
  against the installed assembly. Keep plugin source outside the deployed mod
  package so the mod scanner does not treat it as another package.
- For local deployment, follow `.github/skills/deploy-phoenix-mod/SKILL.md`.
  Check whether the exact ModId-named symlink already points to the workspace
  package; if it does, leave it unchanged. If a conflicting entry exists, stop
  and ask rather than overwriting it.
- Build against the current Phoenix managed assemblies and the existing
  project configuration. Do not infer framework compatibility from the
  Evolved guide.

## Workflow and documentation

1. Define the smallest feature slice and identify which existing behavior or
   API it needs.
2. Read the general modding guide and any relevant focused notes. Use REA and
   installed files to verify uncertain contracts before coding.
3. Implement a focused change using the existing project structure and
   conventions. Build or run the smallest relevant check; keep generated
   artifacts in the workspace.
4. Give the user a concise manual test. Use their result and, on failure, the
   current log to guide the next focused iteration.
5. Keep `docs/fortresscraft-phoenix-modding.md` about general Phoenix modding
   only. Put a particular mod's implementation/status in its own document and
   analysis of a particular example mod in a separate document.
6. Document verified facts concisely, identify the evidence source, and mark
   unresolved or untested behavior clearly. Keep paths generic.
7. When asked to update a mod README, also update the matching version
   package's `mod.config` `<ChangeNode>` in the same change with a concise list
   of that version's actual changes. Keep it consistent with the README and do
   not list unimplemented features as completed.

Make surgical changes, preserve existing behavior, and avoid unrelated
refactors or speculative fixes.

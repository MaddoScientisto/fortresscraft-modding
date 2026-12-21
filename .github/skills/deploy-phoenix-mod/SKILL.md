---
name: deploy-phoenix-mod
description: Deploy or check deployment of a local FortressCraft: Phoenix mod by exposing its workspace package through a ModId-named directory symlink in Phoenix's native Mods root. Check for the correct existing link first; never copy package files.
---

# Deploy a local Phoenix mod

Use this skill when the user asks to deploy, expose, or check local deployment
of a FortressCraft: Phoenix mod. This is not a Workshop publishing workflow and
does not apply to FortressCraft Evolved.

## Procedure

1. Read `docs/fortresscraft-phoenix-modding.md` and the target mod's README.
   Identify the workspace package root, which contains one or more version
   directories. Each version directory contains `mod.config`; a plugin DLL, if
   required, is beside that manifest. Keep plugin source in its sibling
   workspace project, outside the deployed package.
2. Read the exact `<Id>` from the version's `mod.config`. Use that value as the
   link name. The link target is the package root, not the version directory
   and not the plugin source directory.
3. Confirm the package is complete before linking. If it requires a plugin DLL
   and the DLL is missing, use the existing plugin project's documented build
   command and Phoenix managed assemblies. Keep build output in the workspace.
   If the build fails or the required package files are still missing, stop
   before deployment and report the failure.
4. Resolve Phoenix's canonical local Mods root from `%LOCALAPPDATA%`:

   ```powershell
   $modsRoot = Join-Path $env:LOCALAPPDATA 'ProjectorGames\FortressCraftPhoenix\Mods'
   ```

   Do not use the game installation's `Mods` path, the LocalLow user-data
   directory, the Workshop directory, or the Evolved installation.
5. Check the exact `<ModsRoot>\<Id>` entry before changing anything:
   - If it is a directory symbolic link resolving to the workspace package
     root, verify the package through the link and report that it is already
     deployed. Do not recreate or alter it.
   - If an entry exists but is not that exact symlink, stop and ask the user.
     Never overwrite, remove, or repoint an existing directory, file, junction,
     or symlink.
   - Only when the entry is absent and the user explicitly asked for local
     deployment, create the directory symbolic link:

     ```powershell
     $packageRoot = '<absolute workspace package root>'
     $modId = '<exact Id from mod.config>'
     $linkPath = Join-Path $modsRoot $modId
     New-Item -ItemType SymbolicLink -Path $linkPath -Target $packageRoot
     ```

6. Verify the link type and target with `Get-Item -LiteralPath $linkPath
   -Force`. Confirm the version's `mod.config` and, when required, its
   `plugin_*.dll` are reachable through the link. Treat a mismatch as a failed
   deployment; do not try a copy-based fallback.
7. Report whether the mod was already linked or a link was created. Ask the
   user to restart Phoenix and enable the mod for a disposable world. Do not
   launch or control the game, and do not claim runtime success.

## Boundaries

- The only change to the canonical Mods root is the one requested directory
  symlink. Do not copy separate package files there or modify any other entry.
- Do not create a link unless the user explicitly requests local deployment.
- If the package root, manifest ID, or required build output is ambiguous, ask
  the user rather than guessing.
- Keep all source and build output inside the workspace. Do not alter game
  files, saves, settings, author allowlists, security confirmations, or
  Workshop content.

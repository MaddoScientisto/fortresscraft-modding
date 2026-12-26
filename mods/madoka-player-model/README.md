# Magia Exedra Local Player Model

This prototype replaces the local shoulder-view player model in FortressCraft:
Phoenix with the adapted Magia Exedra character exported as `chara_100201`.
Phoenix's baked shoulder animations drive the replacement through a native
plugin. Remote players, networking, gameplay, and first-person arms/body are
outside the current scope.

The Steam preview is AI-generated artwork of an original generic avatar. It
does not depict the character included in the mod. The image-generation tool
available in Copilot did not expose its model name.

The Unity bundle and plugin build are complete, but the game has not been run
with this mod. Treat visibility, animation, materials, and lifecycle as
unverified until the manual test below succeeds.

## Private asset inputs

The Unity project expects the following extracted files under
`mods\madoka-player-model-unity\Assets\SourceCharacter`:

- `chara_100201_model.fbx`
- `chara_100201_body_color.png`
- `chara_100201_face_color.png`
- `chara_100201_hair_color.png`
- `chara_100201_acc_color.png`

These are local source inputs, not distributable mod content. Keep the source
files and generated AssetBundle private and out of version control.

## Rebuild

Run Unity Editor `6000.2.7f2` in batch mode from PowerShell, substituting the
Unity and workspace paths for your installation:

```powershell
& "<UnityEditorRoot>\Editor\Unity.exe" `
  -batchmode -nographics -quit `
  -projectPath "<Workspace>\mods\madoka-player-model-unity" `
  -executeMethod MadokaPlayerModel.UnityProject.BuildExedraLocalAvatar.BuildWindowsBundle `
  -logFile -
```

The builder validates the adapted prefab and writes
`mods\madoka-player-model\1\AssetBundles\exedra_local_avatar`.
`-nographics` allows the build without a display; it does not verify HDRP
rendering. Before building, it ensures an HDRP asset is active in the Unity
project; Phoenix's current log identifies its active pipeline as HDRP. It also
checks that the bundled materials use `HDRP/Lit` and have their base-color
maps assigned. During bundle generation it explicitly includes Vulkan
alongside the Windows graphics APIs, then restores the Unity project's
previous automatic/explicit API setting. These checks validate bundle setup,
not in-game rendering.

Build the plugin against the installed Phoenix managed assemblies:

```powershell
dotnet build `
  "<Workspace>\mods\madoka-player-model-plugin\MagiaExedraLocalPlayerModel.Plugin.csproj" `
  -p:FortressCraftPhoenixManagedDir="<PhoenixInstall>\FortressCraftPhoenix_Data\Managed"
```

This writes `plugin_MaddoScientisto.MagiaExedraLocalPlayerModel.dll` beside
`mod.config` in the versioned package. The expected local package layout is
`<ModsRoot>\MaddoScientisto.MagiaExedraLocalPlayerModel\1\mod.config`.
The workspace mod root `mods\madoka-player-model` is exposed through a
directory symlink at
`%LOCALAPPDATA%\ProjectorGames\FortressCraftPhoenix\Mods\<ModId>`. To recreate
that link in PowerShell, substitute the workspace path:

```powershell
$link = Join-Path $env:LOCALAPPDATA 'ProjectorGames\FortressCraftPhoenix\Mods\MaddoScientisto.MagiaExedraLocalPlayerModel'
$target = '<Workspace>\mods\madoka-player-model'
if (-not (Test-Path -LiteralPath $link)) {
  New-Item -ItemType SymbolicLink -Path $link -Target $target
} else {
  Write-Warning "Inspect existing path before changing it: $link"
}
```

Do not copy the private Unity source files into the game installation. Restart
Phoenix to rescan local packages; the in-game list has not yet been checked.

## Manual test

1. Back up a disposable single-player world. Enable the package with Phoenix's
   Mod Manager; do not test on a public server or with remote-player behavior.
2. Load into an active Survival world, then press **Backspace** once to toggle
   the over-the-shoulder view. Phoenix ignores the key while paused, the
   console or other blocking UI is open, or gameplay input is unavailable.
   Check that the mod appears in the in-game list and that the local character
   is visible, correctly positioned/oriented, and not clipping through the
   camera or equipment. Press Backspace again to toggle the view off.
3. Check idle, walk, run, jump, hover/flight, and turning animations. Confirm
   the model deforms acceptably, its colors/materials and shadows look usable,
   and player movement, camera, collision, and gameplay are unchanged.
4. Check first-person presentation separately; it is not intentionally
   replaced by this prototype.
5. Respawn and reload the world. Confirm the replacement remains installed
   and that the original model is restored cleanly if the mod/plugin unloads.
6. If the character is missing or errors occur, capture the current Phoenix
   `Player.log` from
   `%USERPROFILE%\AppData\LocalLow\ProjectorGames\FortressCraftPhoenix` and
   report the exact symptom. If the model is magenta/pink, include the fresh log
   after restarting so shader errors can be checked. Do not treat successful
   compilation as runtime verification.

The plugin depends on private Phoenix player fields and an internal motion
factory. A Phoenix update may change those contracts.

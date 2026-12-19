# FortressCraft: Phoenix Vulkan Crash Analysis

## Summary

The user clarifies that the crashes are sporadic, occur with Vulkan, and have
never occurred in their D3D11 or D3D12 sessions. They are not reliably tied to
closing a machine menu and turning. The available artifacts confirm repeated
native crashes while Phoenix is running with Vulkan on an NVIDIA GeForce RTX
4080. Windows records an access violation (`0xc0000005`) in `nvoglv64.dll`, an
NVIDIA user-mode graphics component. The API-specific pattern points toward
the Vulkan rendering path, but does not establish whether the defect is in
Phoenix, Unity's Vulkan backend, the NVIDIA driver, or an interaction between
them.

Windows Debugger analysis of the saved dumps confirms read access violations
inside `nvoglv64.dll`; most exception threads are Unity job workers. The
minidumps also show OBS and Steam Vulkan hooks loaded in every captured crash.
The OBS module is registered as a global Vulkan implicit layer, so its
presence does not require the OBS application to be running. The layer can
intercept Vulkan calls without proving OBS was actively recording. The UI
Toolkit warning in `Player.log` is not the native exception stack. No explicit
`VK_ERROR_DEVICE_LOST` appears in the inspected logs. In the newest run, the
user set Steam's layer-specific overlay opt-out. The crash recurred with
`SteamOverlayVulkanLayer64.dll` absent, while Steam's Fossilize layer, overlay
renderer, OBS hook, and NVIDIA Game Proxy remained loaded.

## Evidence

- Eleven Unity crash-report folders are present for December 15–17, 2026, each
  with a `crash.dmp` of roughly 1.9–2.2 MB. The latest is
  `Crash_2026-12-17_213941379`; its matching Windows Application Error event
  occurred at 22:39:50. Unity report-folder timestamps are about one hour
  behind the Windows event timestamps.
- The reports identify Unity `6000.2.7f2` / player binary `6000.2.7.20866`.
  Their startup logs say `Forcing GfxDevice: Vulkan` and identify an NVIDIA
  GeForce RTX 4080.
- The user reports that crashes are sporadic and have not occurred when using
  D3D11 or D3D12. This is user-provided runtime comparison, not independently
  verified by the saved crash artifacts.
- Windows reports faulting module `nvoglv64.dll` and exception code
  `0xc0000005`. Nine dumps show module version `32.0.16.2147`; two earlier
  dumps show `32.0.16.1088`. The crashes therefore span both driver builds.
- Windows Debugger `10.0.28000.2957` examined all eleven minidumps. Every saved
  exception is a read access violation (`ExceptionInformation[0] == 0`) at an
  instruction in `nvoglv64.dll`. Seven dumps from build `32.0.16.2147` share
  image offset `0xEC69EC` and fault on `cmp byte ptr [rbx+0xA0], 0`; the
  attempted address is unreadable. In the 22:01 dump, `rbx` is
  `0x000001dd4ad5aef0`, so the failed read is from
  `0x000001dd4ad5af90`. In the newest dump, `rbx` is
  `0x00000164e6257080` and the failed read is from `0x00000164e6257120`.
  Both target addresses are absent from their dump's captured memory ranges;
  neither dump has a `MemoryInfoListStream`. The debugger displays `??`, so
  the dumps confirm the failed reads but cannot reveal the byte values or
  whether either address was unmapped, uncommitted, or protected against
  reads. Two other dumps from that build fault 17 bytes apart at
  `0xECFA20` and `0xECFA31`, while reading through invalid pointers (one is
  null plus `0x104`). The two older-build
  dumps fault at distinct sites: one dereferences `rcx == 0` at `0xE14877`,
  and the other reads through `rax == 0x1000000080000` at `0xA974CB`.
  This is strong evidence of invalid pointer reads in the driver path, but
  the partial dumps cannot establish why those pointers are invalid.
- The current `nvoglv64.dll` matches the crash artifact
  (`SHA-256 51bccfa7335c863735b4d3223ae35f2c6720bcbd1ce678a4399be87d224951de`,
  42,521,320 bytes; PE32+ x86-64, preferred image base `0x180000000`).
  Ghidra 12.2 Headless completed auto-analysis in 920 seconds and saved a
  reusable project in the workspace. A follow-up script ran against that
  project with `-noanalysis`, without repeating auto-analysis. At RVA
  `0xEC69EC` (`0x180EC69EC`), the instruction is inside
  `FUN_180ec6970`, whose body is `[0x180EC6970, 0x180EC6F70)`. The preceding
  code loads an entry pointer from an array and skips it only if it is null;
  the faulting instruction then tests the byte at entry offset `0xA0`.
  When that byte is nonzero, the function calls `FUN_1815c92b0` with pointers
  from entry offsets `0x108` and `0xF8`, and a size derived from the 32-bit
  value at `*(entry + 0xB8) + 0x180` (falling back to the value at entry
  offset `0x110` when that field is `-1`). The size is four times that value,
  rounded up to a 128-byte boundary. The helper's analyzed code implements an
  overlap-safe memory copy; after it returns, the byte at entry offset `0xA0`
  is cleared. This makes the byte appear to be a pending-copy/dirty flag,
  though the driver's private structure and field names are unavailable.
  The direct caller `FUN_180ec6870` invokes this routine for several
  flag-selected modes. This establishes the local code path, not which
  application-level resource the entry represents or why the pointer became
  unreadable. Reports and scripts are retained under
  `analysis/nvoglv64-ghidra/`. Earlier REA import attempts timed out or
  reported heap problems; they did not prevent the successful standalone
  Headless analysis.
- Among the first ten dumps, the exception thread is named `Job.Worker` in
  seven, `UnityGfxDeviceWorker` in one, `Vulkan Submission Thread` in one, and
  unnamed in one. The newest dump records exception thread ID 15000; its name
  was not established. This is not evidence that the UI warning is on the
  faulting thread.
- The Vulkan loader in the two older-driver dumps is
  `C:\Windows\System32\vulkan-1.dll` version `1.4.341.0`; in the eight newer
  driver dumps it is version `1.4.357.0`. The NVIDIA driver and Vulkan loader
  therefore both differ between the two groups.
- The first ten module lists include Steam's `gameoverlayrenderer64.dll`,
  `SteamOverlayVulkanLayer64.dll`, and `VkLayer_steam_fossilize64.dll`, plus
  OBS's `graphics_hook64.dll` from
  `%PROGRAMDATA%\obs-studio-hook\`. The newest dump still includes
  `gameoverlayrenderer64.dll`, `VkLayer_steam_fossilize64.dll`,
  `graphics_hook64.dll`, and NVIDIA App's `nvspcap64.dll` (`NVIDIA Game
  Proxy`), but not `SteamOverlayVulkanLayer64.dll`. The crash therefore
  recurred without the Steam overlay Vulkan layer; the remaining loaded
  modules are not thereby implicated.
- The OBS hook folder contains `obs-vulkan64.json`. Its manifest declares the
  global implicit layer `VK_LAYER_OBS_HOOK`, loads
  `.\graphics-hook64.dll`, and specifies the opt-out
  `DISABLE_VULKAN_OBS_CAPTURE=1`. The manifest is registered at
  `HKLM\SOFTWARE\Khronos\Vulkan\ImplicitLayers`; the current registry value is
  `0`, which the Vulkan loader treats as an active manifest registration.
  The opt-out variable is currently unset. These are current-state checks;
  they do not prove the registry or environment was identical at crash time.
  The Vulkan loader automatically enables implicit layers, independently of
  whether OBS's user interface is open.
- Steam's registered manifests declare `VK_LAYER_VALVE_steam_overlay` and
  `VK_LAYER_VALVE_steam_fossilize`, with separate opt-outs
  `DISABLE_VK_LAYER_VALVE_steam_overlay_1=1` and
  `DISABLE_VK_LAYER_VALVE_steam_fossilize_1=1`. The user-level overlay
  opt-out now reads `1`, and the newest dump confirms the corresponding
  `SteamOverlayVulkanLayer64.dll` is absent. The separate Fossilize layer
  remains loaded.
- The per-application WER LocalDumps key and its configured dump folder are
  absent. The latest capture is still Unity's roughly 2.2 MB minidump, not a
  full user-mode dump.
- A System-log search found no Display/TDR recovery or `nvlddmkm` reset event
  during the crash period. It found three informational WHEA event-3 records
  mentioning `PciRoot(0x0)`, hours before the crash windows; these do not
  identify a GPU fault or show a timing relationship. A UserPnp event records
  installation of the `nvlddmkm` service on December 16 at 00:07.
- Unity's `Crash!!!` section contains only unsymbolicated `UnityPlayer.dll`
  addresses. The C# stack printed immediately before that section belongs to
  the last logged message; it does not by itself identify the thread or
  function that faulted.
- The latest `Player.log` prints
  `No Theme Style Sheet set to PanelSettings, UI will not render properly`,
  with a stack through `PanelSettings.OnEnable`,
  `ShortcutToolkitSurface..ctor`, and `HotbarPanelScript.LateUpdate`
  before `Crash!!!`. Many saved logs contain the same warning and
  hotbar-surface stack (24 such stack entries in the newest log), but the
  minidumps do not connect it to the native exception.
- Static inspection of Phoenix's `ShortcutToolkitSurface` shows it loads and
  validates the theme resource, calls `CreateInstance<PanelSettings>()`, and
  then assigns `settings.themeStyleSheet`. `PanelSettings.OnEnable` therefore
  runs before that assignment; the warning alone does not prove the theme
  resource is missing. `HotbarPanelScript.LateUpdate` recreates the surface
  when it is absent, unbound, or the language changes. The saved logs contain
  between 0 and 33 logged surface-construction stacks per report (20 in the
  latest); these are log occurrences, not proof of a leak.
- The last managed log activity differs between reports, including hotbar
  surface creation, crafting-popup updates, UI pointer dispatch, hotbar
  settings saves, hopper deletion, and manufacturing actions. These contexts
  are not the native faulting stack and do not identify a common trigger.

## Diagnosis and confidence

**High confidence:** The recorded failure is a CPU-side read access violation
in NVIDIA's user-mode graphics/Vulkan path, not a managed exception or a
logged GPU device reset. The exception stacks pass through Unity and the
Windows Vulkan loader into `nvoglv64.dll`. The user's observation that D3D11
and D3D12 have not crashed is consistent with the Vulkan-only evidence.

**Likely failure shape:** Repeated invalid reads in the same NVIDIA driver
region, including five crashes at one instruction, suggest invalid or stale
driver-side state. The partial memory captures cannot distinguish a driver
defect from state corrupted or invalidated earlier by Unity, the Vulkan
loader, or an injected layer.

**Worth testing:** OBS's graphics-capture hook and Steam's Vulkan overlay
layers were loaded in the first ten dumps. The newest crash recurred with the
Steam overlay Vulkan layer absent, so that layer is not required for this
failure to occur. The Steam Fossilize layer and OBS hook remain loaded; their
contribution is still untested. Module presence alone does not implicate them.

**UI hypothesis downgraded:** The `PanelSettings` warning and hotbar stack are
near the end of `Player.log`, but the native exception is on a Unity worker
thread inside the graphics driver. The warning may be timing coincidence; a
queued rendering operation could still be involved, but the evidence does not
connect the UI code to the fault.

**Not established:** The dumps cannot identify whether Phoenix, Unity, the
NVIDIA driver, the Vulkan loader, or an injected layer first creates the bad
state. The two NVIDIA driver builds also coincide with different Vulkan
loader versions, so the version change does not isolate the driver as the
cause.

**Code-level Ghidra result:** The crash is a read of `[entry + 0xA0]` after
only a null check on `entry`. If the byte is set, the routine copies a
calculated byte range from the pointer at `entry + 0xF8` to the pointer at
`entry + 0x108`, then clears the flag. The callee is an overlap-safe memory
copy helper. This is consistent with processing a pending host-memory update
in a graphics resource, but the object type and exact meaning of the field
cannot be proven without NVIDIA's private symbols or additional evidence.
In the dumps, `rbx` is nonzero but the target address `rbx + 0xA0` is absent
from captured memory. A nonzero invalid, stale, or corrupted entry pointer
would explain the fault; static code and the partial dumps do not identify
which component first invalidated it. The displayed `vkGetInstanceProcAddr`
name in the debugger is not enough to conclude that the failing function
implements that exported API; it may only be the nearest available symbol
without NVIDIA's private symbols.

## Further investigation

The D3D11/D3D12 comparison is unnecessary; the user has already observed no
crashes on those APIs. The most informative next checks keep Vulkan selected and change one layer at
a time:

1. The Steam overlay-layer test is complete: the user-level
   `DISABLE_VK_LAYER_VALVE_steam_overlay_1=1` setting is present, and the new
   dump confirms `SteamOverlayVulkanLayer64.dll` is absent. The crash still
   occurred with the same driver instruction, so this layer is not necessary
   for reproducing the failure.
2. Keep that opt-out in place and isolate the remaining layers one at a time.
   The new dump confirms Steam's separate pipeline-caching layer is still
   loaded; test it with `DISABLE_VK_LAYER_VALVE_steam_fossilize_1=1`. Test OBS
   separately with `DISABLE_VULKAN_OBS_CAPTURE=1`. Fully restart Steam after
   changing its environment, and verify the corresponding DLL is absent in
   any new dump.
3. Record the play duration and the action immediately before any crash.
   Because the issue is sporadic, one short crash-free run is not strong
   evidence. Do not change the graphics API, driver, and hooks together.
4. For a future crash, capture a full user-mode dump for
   `FortressCraftPhoenix.exe` using per-application Windows Error Reporting
   LocalDumps. If Unity's crash handler prevents WER from producing one, use
   ProcDump to monitor the process for the exception instead. Keep the dump
   count low and store dumps locally: full dumps can be large and contain the
   process's memory. A full dump may reveal surrounding object data and more
   thread context, but cannot restore bytes from memory that was already
   unmapped or protected. If it points to heap corruption or a stale heap
   object, full page heap/Application Verifier could catch the problem closer
   to its origin, at a performance and memory cost. Private NVIDIA symbols
   would still be needed to identify the driver's internal field/function.
5. Standalone Ghidra Headless analysis is complete. The reusable project,
   scripts, function reports, and logs are under
   `analysis/nvoglv64-ghidra/`. The remaining gap is runtime provenance:
   static analysis cannot show who supplied or invalidated the entry pointer,
   nor whether its field at `+0xA0` was valid immediately before the crash.
   A fuller user-mode dump with memory information and nearby heap contents,
   or a more targeted runtime capture, may add context; it still may not
   recover memory that was already unmapped. Any new test remains a manual
   user test.

The dumps are partial user minidumps: they contain registers, stacks, and
portions of memory, not complete process memory. Windows Debugger recovered
the exception contexts and disassembled faulting instructions, but matching
private symbols were unavailable; its automated failure bucket was invalid
because it resolved mismatched `ntdll` symbols. No symbol server was used.
The user produced the newest crash during manual testing; this analysis only
read the resulting logs and dump and did not launch the game or change
settings, saves, or dump files.

## Evidence locations

- `%USERPROFILE%\AppData\LocalLow\ProjectorGames\FortressCraftPhoenix\Player.log`
- `%USERPROFILE%\AppData\LocalLow\ProjectorGames\FortressCraftPhoenix\Player-prev.log`
- `%LOCALAPPDATA%\Temp\ProjectorGames\FortressCraftPhoenix\Crashes\Crash_*\Player.log`
- `%LOCALAPPDATA%\Temp\ProjectorGames\FortressCraftPhoenix\Crashes\Crash_*\crash.dmp`
- `%PROGRAMDATA%\obs-studio-hook\obs-vulkan64.json`
- `%PROGRAMFILES(X86)%\Steam\SteamOverlayVulkanLayer64.json`
- `%PROGRAMFILES(X86)%\Steam\SteamFossilizeVulkanLayer64.json`
- `HKLM\SOFTWARE\Khronos\Vulkan\ImplicitLayers`
- Windows Application log, Application Error event ID 1000
- Workspace Ghidra project, scripts, reports, and headless logs:
  `../analysis/nvoglv64-ghidra/`
- [Vulkan Loader Interface: Windows layer discovery](https://github.com/KhronosGroup/Vulkan-Loader/blob/main/docs/LoaderLayerInterface.md#windows-layer-discovery)


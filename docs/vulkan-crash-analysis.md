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

Windows Debugger analysis confirms read access violations inside
`nvoglv64.dll`; most exception threads are Unity job workers. The December 19
crash is a different instruction from the repeated earlier fault: it reads
from `0x104` because a driver register is zero. Its stack passes through the
Vulkan loader and UnityPlayer. This report has
`SteamOverlayVulkanLayer64.dll` loaded again after the user re-enabled it; a
previous crash occurred while that layer was absent. The latest module list
does not contain OBS's `graphics_hook64.dll`, while Steam Fossilize and NVIDIA
Game Proxy are present. These observations show the failure can occur with
the Steam overlay both absent and present, but do not rule out a contributing
effect from any layer. No explicit `VK_ERROR_DEVICE_LOST` appears in the
inspected logs.

## December 21 follow-up crash

A later dump, `Crash_2026-12-21_180628616`, has a different recorded fault
from the earlier crashes in this report. Its exception stream records a read
access violation (`0xc0000005`, attempted address `0x608`) at an instruction
inside `UnityPlayer.dll` at image offset `0x47ed63`. A bounded scan of the
captured exception-thread stack found addresses in UnityPlayer and Windows
runtime modules, but none in the Vulkan loader, NVIDIA driver, or Steam
overlay modules. This is a raw
module-address scan, not a symbolicated stack unwind.

The crash log still says Phoenix was using Vulkan, and its module list still
contains Vulkan/NVIDIA components. Module presence does not establish that
they caused this event. This fault differs from the earlier recorded
`nvoglv64.dll` access violations, so the available dump does not identify it
as the same recurring Vulkan-driver crash. It also does not rule out an
indirect graphics-backend interaction or establish whether the mod
contributed.

## Evidence

- The latest report in the earlier NVIDIA-fault series is
  `Crash_2026-12-19_125303871` (`crash.dmp` 2,219,016 bytes), with a matching
  Windows Application Error event at 13:53:13 local time. The debugger records
  the dump at 13:53:04 after a process uptime of 16 minutes 9 seconds; as in
  earlier reports, the Unity crash-folder label is about one hour earlier
  than the event time.
- The later December 21 follow-up dump is under
  `%LOCALAPPDATA%\Temp\ProjectorGames\FortressCraftPhoenix\Crashes\Crash_2026-12-21_180628616`.
  Its exception stream records the `UnityPlayer.dll` read access violation
  described above. No Windows Debugger symbolication or full stack unwind was
  performed for that dump.
- The reports identify Unity `6000.2.7f2` / player binary `6000.2.7.20866`.
  Their startup logs say `Forcing GfxDevice: Vulkan` and identify an NVIDIA
  GeForce RTX 4080.
- The user reports that crashes are sporadic and have not occurred when using
  D3D11 or D3D12. This is user-provided runtime comparison, not independently
  verified by the saved crash artifacts.
- Windows reports faulting module `nvoglv64.dll` and exception code
  `0xc0000005`. The captured crashes span module versions `32.0.16.2147` and
  `32.0.16.1088`.
- Windows Debugger `10.0.28000.2957` examined the saved minidumps. Every saved
  exception is a read access violation (`ExceptionInformation[0] == 0`) at an
  instruction in `nvoglv64.dll`. Seven earlier dumps from build
  `32.0.16.2147` share image offset `0xEC69EC` and fault on
  `cmp byte ptr [rbx+0xA0], 0`. In one earlier dump, `rbx` is
  `0x000001dd4ad5aef0`, so the failed read is from
  `0x000001dd4ad5af90`; in the previously newest dump, `rbx` is
  `0x00000164e6257080` and the failed read is from `0x00000164e6257120`.
  Those target bytes are absent from the partial dumps, so their mapping and
  protection state and byte values remain unknown. The December 19 dump is a
  distinct fault at RVA `0xECFA31`: the instruction is
  `mov ebp,dword ptr [r15+0x104]`, `r15 == 0`, and the exception record says
  the read address was `0x104`. The preceding instruction loaded `r15` from
  `[r9+0x108]`. The minidump does not contain memory at the source object to
  independently inspect that field, but the saved register and instruction
  sequence establish that the driver dereferenced a null pointer plus
  `0x104`. The exception thread is named `Job.Worker 15`. Earlier dumps also
  faulted at the adjacent instruction `0xECFA20`; two older-build dumps fault
  at distinct sites: one dereferences `rcx == 0` at `0xE14877`, and the other
  reads through `rax == 0x1000000080000` at `0xA974CB`. These are invalid
  pointer reads in the driver path, but the partial dumps cannot establish
  why the pointers are invalid.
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
- The December 19 fault is in a separate function, `FUN_180ecf9d0`, at RVA
  `0xECFA31` (`0x180ECFA31`). Ghidra shows the previous instruction loading
  `R15` from `[R9+0x108]`; the fault then reads a 32-bit value at
  `[R15+0x104]` without checking `R15`. In the decompiled flow, that value is
  used as a count/bound for a table whose records are accessed through a
  pointer at offset `0x110`. Its direct wrapper, `FUN_180ecec90`, forwards a
  context argument into this routine. The dump confirms `R15 == 0`, but its
  partial memory does not show the context field or explain why it was null.
  The Ghidra function labels are analysis-generated, not NVIDIA symbols.
  The function report is `analysis/nvoglv64-ghidra/fault-ecfa31-analysis.txt`;
  the caller report is `analysis/nvoglv64-ghidra/fault-caller-analysis.txt`.
- The caller's return address in the dump is RVA `0x3B36D` in the matching
  Vulkan loader. It is immediately after an indirect dispatch call in a thunk
  whose invalid-device diagnostic names
  `vkUpdateDescriptorSetWithTemplateKHR`; the thunk validates the dispatch
  pointer and magic before calling a function pointer at dispatch-table offset
  `0x7A0`. Phoenix's startup log reports
  `VK_KHR_descriptor_update_template [enabled=1]` in both `Player.log:209`
  and `Player-prev.log:209`. This
  strongly identifies the loader command path, but not the reason for the
  driver's null field. There is also an unresolved ABI oddity: the Vulkan
  [reference signature](https://docs.vulkan.org/refpages/latest/refpages/source/vkUpdateDescriptorSetWithTemplate.html)
  has four arguments, while `FUN_180ecec90` saves original `R8`, overwrites
  `R9` with original `RCX`, and does not visibly use original `R9`. The
  wrapper therefore does not visibly forward the API's fourth argument;
  without NVIDIA symbols or runtime argument capture, do not infer that the
  application's `pData` argument was null or caused this fault. Details are in
  `analysis/nvoglv64-ghidra/vulkan-loader-dispatch-analysis.txt` and
  `analysis/nvoglv64-ghidra/driver-dispatch-wrapper-analysis.txt`.
- A focused scan found similar `+0x108` pointer fields in helper-managed
  driver objects. `FUN_180ecba60` assigns a pointer on a newly allocated
  helper object and reads the pointed-to object's `+0x104` count and `+0x110`
  table. `FUN_180ecb970` releases and clears the helper object's own
  `[object+0x108]` field; setup and teardown routines call these helpers.
  However, the crashing function's `param_4` is the original first Vulkan
  argument, forwarded unchanged as `RCX` by `FUN_180ecec90`. The nearby
  setter writes at `+0x108` on a different base object, and the static
  evidence does not establish that it owns the pointer read by the crash.
  Treat this as a structurally similar candidate, not the identified
  initializer or cleanup path. The relevant reports are
  `analysis/nvoglv64-ghidra/candidate-device-field-writers.txt` and
  `analysis/nvoglv64-ghidra/descriptor-context-lifecycle.txt`.
- Among the first ten dumps, the exception thread is named `Job.Worker` in
  seven, `UnityGfxDeviceWorker` in one, `Vulkan Submission Thread` in one, and
  unnamed in one. The newest dump's exception thread is `Job.Worker 15`.
  This is not evidence that the most recent managed log line caused the
  native fault.
- The older-driver reports identify `C:\Windows\System32\vulkan-1.dll`
  version `1.4.341.0`; the reports with the newer NVIDIA driver identify
  version `1.4.357.0`. The NVIDIA driver and Vulkan loader therefore both
  differ between the two groups.
- Earlier dumps include Steam's `gameoverlayrenderer64.dll`,
  `SteamOverlayVulkanLayer64.dll`, and `VkLayer_steam_fossilize64.dll`, plus
  OBS's `graphics_hook64.dll` from `%PROGRAMDATA%\obs-studio-hook\`. A
  December 17 crash occurred without `SteamOverlayVulkanLayer64.dll`. The
  December 19 report includes `gameoverlayrenderer64.dll`,
  `SteamOverlayVulkanLayer64.dll`, `VkLayer_steam_fossilize64.dll`, and
  NVIDIA App's `nvspcap64.dll` (`NVIDIA Game Proxy`); its captured module list
  does not contain `graphics_hook64.dll`. The crash therefore occurred with
  Steam's overlay Vulkan layer both absent and present, and with no OBS hook
  listed in the latest report. Layer presence alone does not establish
  involvement.
- The OBS hook folder contains `obs-vulkan64.json`. Its manifest declares the
  global implicit layer `VK_LAYER_OBS_HOOK`, loads
  `.\graphics-hook64.dll`, and specifies the opt-out
  `DISABLE_VULKAN_OBS_CAPTURE=1`. The manifest is registered at
  `HKLM\SOFTWARE\Khronos\Vulkan\ImplicitLayers`. A prior read-only check found
  the registry value `0` (an active manifest registration) and the opt-out
  variable unset; the December 19 module list does not contain the hook DLL.
  These observations do not establish the registry or environment state at
  every crash. The Vulkan loader automatically enables implicit layers,
  independently of whether OBS's user interface is open.
- Steam's registered manifests declare `VK_LAYER_VALVE_steam_overlay` and
  `VK_LAYER_VALVE_steam_fossilize`, with separate opt-outs
  `DISABLE_VK_LAYER_VALVE_steam_overlay_1=1` and
  `DISABLE_VK_LAYER_VALVE_steam_fossilize_1=1`. A prior crash dump confirmed
  the overlay layer was absent while its opt-out was set. The user later
  removed that opt-out and relaunched Steam; the December 19 report confirms
  `SteamOverlayVulkanLayer64.dll` is loaded again. The separate Fossilize
  layer remains loaded.
- The per-application WER LocalDumps key and its configured dump folder are
  absent. The latest capture is still Unity's roughly 2.2 MB minidump, not a
  full user-mode dump.
- A read-only System-log check found no `Display`, `nvlddmkm`, or WHEA events
  between 13:30 and 14:15 local time around the December 19 crash. Earlier
  searches found three informational WHEA event-3 records mentioning
  `PciRoot(0x0)`, hours before prior crash windows; these do not identify a
  GPU fault or show a timing relationship. A UserPnp event records
  installation of the `nvlddmkm` service on December 16 at 00:07.
- Unity's `Crash!!!` section contains only unsymbolicated `UnityPlayer.dll`
  addresses. The C# stack printed immediately before that section belongs to
  the last logged message; it does not by itself identify the thread or
  function that faulted.
- The December 17 `Player.log` printed
  `No Theme Style Sheet set to PanelSettings, UI will not render properly`,
  with a stack through `PanelSettings.OnEnable`,
  `ShortcutToolkitSurface..ctor`, and `HotbarPanelScript.LateUpdate`
  before `Crash!!!`. Many saved logs contain the same warning and
  hotbar-surface stack (24 such stack entries in that report), but the
  minidumps do not connect it to the native exception. The December 19 log
  instead ends its application-side activity with `SegmentMeshRenderer`
  initialization/update messages.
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
Windows Vulkan loader into `nvoglv64.dll`. The December 19 dump shows a
specific null-pointer dereference (`R15 == 0`, read from `0x104`) in a second
driver routine, rather than the earlier `+0xA0` flag read. The user's
observation that D3D11 and D3D12 have not crashed is consistent with the
Vulkan-only evidence.

**Likely failure shape:** Several invalid reads in the NVIDIA driver point
to invalid or missing internal state, but the latest null pointer may be a
different failure mode from the earlier non-null pointer whose memory was not
captured. The partial dumps cannot distinguish a driver defect from state
corrupted or omitted earlier by Unity, the Vulkan loader, or an injected
layer.

**Worth testing:** The Steam overlay Vulkan layer is absent from a prior
crashing dump and present in the December 19 crash. Thus it is neither
necessary nor sufficient by itself to explain the observed crashes, though
sporadic timing means a contributing interaction is not ruled out. The
December 19 module list does not show OBS's graphics hook; Steam Fossilize and
NVIDIA Game Proxy are present. Their individual contribution remains
untested. Module presence alone does not implicate them.

**UI hypothesis downgraded:** Earlier `PanelSettings` warnings and hotbar
stacks do not identify the native exception. In the newest log, the last
application-side entries before `Crash!!!` mention `SegmentMeshRenderer`
construction, `internalUpdate`, and `Init`. They are not the faulting native
stack, and their proximity does not establish that mesh initialization
caused the crash.

**Not established:** The dump cannot show whether the device's `+0x108` field
was uninitialized, cleared, or corrupted before the read. The nearby
setter/cleanup operates on a separately allocated helper object; it has not
been tied to the crashing device field. The dumps cannot identify whether
Phoenix, Unity, the NVIDIA driver, the Vulkan loader, or an injected layer
first created the bad state. The two NVIDIA driver builds coincide with
different Vulkan loader versions, so the version change does not isolate the
driver as the cause.

**Code-level Ghidra result:** The earlier crash site reads `[entry + 0xA0]`
after a null check on `entry`; if the byte is set, the routine copies a
calculated range from `entry + 0xF8` to `entry + 0x108`, then clears the
flag. The December 19 routine loads a pointer from `[context + 0x108]` and
reads the pointee's count at `[pointer + 0x104]` without checking for null;
the saved `R15 == 0` makes the read fault at `0x104`. A scan found a similar
pointer field in a separately allocated helper object, but has not identified
the constructor or cleanup path for the device field used by the crash.
Consequently, a teardown race remains possible but is not yet supported by a
matched setter/clearer. The loader return address and command-specific VUID
point to the `vkUpdateDescriptorSetWithTemplateKHR` thunk. The driver's
wrapper also appears to pass original `R8` as an internal fifth argument
while not visibly forwarding original `R9`; this needs to be reconciled with
the Vulkan signature before attributing bad input or a driver defect. The
report's internal Ghidra labels are analysis-generated, not NVIDIA symbols.

## Further investigation

The D3D11/D3D12 comparison is unnecessary; the user has already observed no
crashes on those APIs. The most informative next checks keep Vulkan selected and change one layer at
a time:

1. The Steam overlay-layer test now has crash observations in both states:
   one dump was captured with `SteamOverlayVulkanLayer64.dll` absent, and the
   December 19 dump has it loaded again. The crash recurred in both states.
   This shows the layer is not required for the failure and its presence alone
   does not prevent it; because the crashes are sporadic, this is not a
   controlled test of whether it affects the crash rate.
2. The latest report does not list OBS's `graphics_hook64.dll`; the Steam
   Fossilize layer remains loaded. If further layer isolation is desired,
   keep the overlay enabled as the current baseline and test Fossilize
   separately with `DISABLE_VK_LAYER_VALVE_steam_fossilize_1=1`. Verify the
   corresponding module list in the next report rather than changing several
   layers at once.
3. Record the play duration and the action immediately before any crash.
   Because the issue is sporadic, one short crash-free run is not strong
   evidence. Do not change the graphics API, driver, and hooks together.
4. For a future crash, capture a full user-mode dump for
   `FortressCraftPhoenix.exe` using per-application Windows Error Reporting
   LocalDumps. If Unity's crash handler prevents WER from producing one, use
   ProcDump to monitor the process for the exception instead. Keep the dump
   count low and store dumps locally: full dumps can be large and contain the
   process's memory. The latest minidump contains thread, exception, and
   partial-memory streams but no process memory map; the source context field
   from which the null pointer was loaded is not captured. A full dump may
   reveal the bytes around the context's `+0x108` field and whether the
   pointee was mapped, while other thread stacks may show teardown activity.
   It still cannot prove the ordering of the setter, cleanup, and update call;
   that would require a runtime trace. A full dump cannot restore bytes from
   memory that was already unmapped or protected. If it points to
   heap corruption or a stale heap object, full page heap/Application
   Verifier could catch the problem closer to its origin, at a performance
   and memory cost. Private NVIDIA symbols would still be needed to identify
   the driver's internal field/function.
5. Standalone Ghidra Headless analysis is complete. The reusable project,
   scripts, function reports, and logs are under
   `analysis/nvoglv64-ghidra/`. The remaining gap is runtime provenance:
   static analysis cannot show who supplied the null pointer at
   `[context+0x108]` or whether it should have been initialized on this path.
   A fuller user-mode dump with memory information and nearby heap contents,
   or a more targeted runtime capture, may add context; it still may not
   recover memory that was already unmapped. Any new test remains a manual
   user test.

The dumps are partial user minidumps: they contain registers, stacks, and
portions of memory, not complete process memory. Windows Debugger recovered
the exception contexts and disassembled faulting instructions, but NVIDIA's
private symbols are unavailable; the driver names shown are nearest exported
symbol labels, not verified internal function names. An earlier automated
failure bucket was invalid because it resolved mismatched `ntdll` symbols.
The user produced the December 19 crash during manual testing; the December 21
follow-up was also inspected from saved artifacts only. This analysis did not
launch the game or change settings, saves, or dump files.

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


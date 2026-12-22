# Digital Storage Analysis

## Recommendation

Do not start by building a second storage backend. Phoenix already ships a connected mass-storage system with crates, a powered controller, input/output/stocking ports, a high-throughput I/O port, and item-selection UI. The strongest distinct feature to investigate is an improved searchable/player-accessible terminal or remote access experience. First verify whether the built-in I/O port already satisfies the intended deposit/withdraw workflow.

If the desired feature is more than a terminal—such as wireless access across a base, item cells, a new capacity model, or automated crafting—define that feature separately before implementing a new network.

## What Phoenix already provides

Static inspection used the installed Phoenix `Assembly-CSharp.dll` (SHA-256 `add39ad16698e9b2002c37737ede69b0478c8c852e08f9bac4264b93ccade049`, MVID `09af20cc-aa55-4f4f-a357-0da5812d2a4f`). The current data and code show:

- `MassStorageBlock` is the stock mass-storage crate. The terrain description says 25 capacity; `MassStorageCrate` groups connected crates and supports network storage.
- `MassStorageController` is a power-consuming controller for a connected mass-storage network.
- Stock `MassStorageInputPort`, `MassStorageOutputPort`, and `MassStorageStockingPort` tiers describe carrying 5, 12, or 25 resources per trip. Several older input-port recipes are marked mothballed in favor of stocking ports.
- `MassStorageIO` is described as high-throughput I/O. The current `MassStorageIOPort` implements storage interfaces and exposes `TryExtract` and `TryDeliverItem` paths. Whether its existing interaction is the desired player-facing terminal experience remains a runtime question.
- `MassStorageOutputPortWindow` requests and lists stored network items and lets the player choose an output exemplar. It is an output-port configuration UI, not evidence of an unrestricted remote inventory terminal.
- `MassStorageInventory.BuildInventoryList()` constructs aggregated item listings from a crate and its connected crates. Do not assume that this listing object is a safe transaction API.
- Important API qualification: `MassStorageCrate.StoreInNetwork(ItemBase)` is public, but `StoreItem(ItemBase, int)` is protected. In this build, `RemoveNetworkItem(int, int)` and `RemoveNetworkCube(ushort, ushort, int)` are stubs that return `0`; do not use them as extraction operations. The I/O-port path is the more relevant code to evaluate.

These are static facts from the installed build and shipped data, not proof that a proposed terminal or custom transaction works in-game. The available log is from an earlier Phoenix session, not a test of this idea.

## Design direction

### Preferred first prototype: terminal over native mass storage

Use a disposable single-player world to inspect the built-in I/O port's real workflow. If it already supports the required player inventory transfers, prototype only the missing terminal UX:

- Show one selected, powered native mass-storage network.
- Search/filter its item list and show counts.
- Deposit and withdraw through a verified server-side storage API; do not mutate crate arrays or connected-crate lists directly.
- Keep the first version local to the existing network. Defer wireless range, cells, autocrafting, and multiple-network routing.

This reuses Phoenix's existing storage behavior and avoids introducing another item-serialization, network-update, and save-compatibility system. If custom UI is needed, account for the current Machine Toolkit limitation: custom windows are not automatically eligible for the built-in Toolkit presentation. See the [Phoenix modding guide](./fortresscraft-phoenix-modding.md).

### Separate network only if required

If the target behavior cannot be built on the native system, a clean design would need explicit contracts for:

- Controller ownership and network connection/merge/split behavior.
- Storage-unit capacity semantics and item stack grouping.
- Import/export ports, filters, and backpressure.
- Server-authoritative insert/extract transactions.
- Save/load and network serialization for every unit and controller.
- Segment unloading, deletion, duplicate controllers, and recovery from interrupted transfers.

The [QuantumStorage repository](https://github.com/Jazornowsky/QuantumStorage) is useful as an architectural reference: it separates a controller, storage blocks, input/output ports, and a controller window; links storage by face adjacency; scans the network periodically; supports power and per-item input limits; and serializes stored items. It targets Evolved, not Phoenix. The repository is GPL-3.0; this document records design observations only. Any later code reuse or derivative implementation needs a deliberate license-compatibility decision.

Applied Energistics 2 is a broad design inspiration, not a single implementation requirement. Select the desired subset—searchable terminal, capacity/cell progression, remote access, or autocrafting—instead of treating all of those features as an MVP.

## Open questions

- Does the native I/O port already allow the player to deposit and withdraw the required item types, and what interaction opens that flow?
- Should the terminal be physically attached to a controller, or remotely accessible?
- Is the goal a better interface over native mass storage, or a new storage/capacity progression?
- Are item cells, filters, autocrafting, or cross-network transfers actually required?
- Is multiplayer support required? If so, all mutations must be validated and committed by the server.

## Manual verification plan

No game was launched for this analysis. In a disposable single-player world, have the user:

1. Build one controller, several connected mass-storage crates, and the native I/O and output ports.
2. Verify how the player deposits/withdraws items through the I/O port, including full stacks, unique items, a full network, and an unpowered controller.
3. Check which stored-item counts the output-port window displays and whether selecting an item only changes the output exemplar.
4. Save/reload, connect and disconnect crates, remove a port/controller, and check for lost or duplicated contents.
5. Use the current `Player.log` to investigate any observed failure. Do not infer multiplayer behavior from the single-player check.

## Evidence and research trail

- Primary local evidence: Phoenix `FortressCraftPhoenix_Data\Managed\Assembly-CSharp.dll`, `Default\Data\TerrainData.xml`, and `Default\Data\ManufacturerRecipes.xml`; inspected statically only.
- Related project notes: [Phoenix modding guide](./fortresscraft-phoenix-modding.md) and [Storage Crates analysis](./storage_crates.md).
- Reference project: [Jazornowsky/QuantumStorage](https://github.com/Jazornowsky/QuantumStorage), including [`QuantumStorageMachine.cs`](https://raw.githubusercontent.com/Jazornowsky/QuantumStorage/master/Jazornowsky.QuantumStorage/QuantumStorageMachine.cs), [`QuantumStorageControllerMachine.cs`](https://raw.githubusercontent.com/Jazornowsky/QuantumStorage/master/Jazornowsky.QuantumStorage/QuantumStorageControllerMachine.cs), [`StorageControllerService.cs`](https://raw.githubusercontent.com/Jazornowsky/QuantumStorage/master/Jazornowsky.QuantumStorage/service/StorageControllerService.cs), and [`QuantumStorageControllerWindow.cs`](https://raw.githubusercontent.com/Jazornowsky/QuantumStorage/master/Jazornowsky.QuantumStorage/QuantumStorageControllerWindow.cs). The repository's [`LICENSE`](https://raw.githubusercontent.com/Jazornowsky/QuantumStorage/master/LICENSE) is GPL-3.0.
- Lookups: exact GitHub repository `Jazornowsky/QuantumStorage`; local type/member inspection for `MassStorageCrate`, `MassStorageController`, `MassStorageIOPort`, `MassStorageInventory`, and `MassStorageOutputPortWindow`; local mass-storage terrain and recipe-data inspection. No screenshots were needed because no visual or runtime claim is made.

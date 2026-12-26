# Storage Crates Mod Log

## Bidirectional quick transfer

Inspected the installed Phoenix `Assembly-CSharp.dll` with SHA-256
`b8a6198d9b77d3fd2b37d313e15bb798f5056a8c9c8e8787b50e7b83f3cbe605` and MVID
`268df2a7-df7d-4b3b-9a18-2abf85f506eb` (REA managed-member evidence
`ev_9ed042b9ca558dd5a312cc2cbd032759710f7413d1a6579950021589dafbc015` and
`ev_5dbdec821c9a1292bdaf20550ba447a6cd00535fc4ef6783a222b1fe83480bbf`;
the later focused selection covering Toolkit inventory dispatch is
`ev_b8d6aefec348c20ab824b9ff9eccdd2acd1a02504153f51dd534c047e632ceec`).

- `MachineToolkitView.Icon` binds item slots to `MachineItemSource.Click`; a primary Toolkit click dispatches to `StorageCrateWindow.ButtonClicked`.
- Crate slot IDs use `crate<group-index>item<slot-index>`. `StorageCrateWindow.SetSlot` marks the changed physical crate dirty and updates the window's item state.
- `StorageHopperWindowNew.ButtonClicked` takes 10 items on Shift and one on Ctrl, then routes the transfer through its confirmed network path.
- `PlayerInventory.GetReceiveCapacity`, `AddItem`, and the internal `TryAddConfirmedItem` support inventory-capacity checks and local/remote insertion.
- `InventoryToolkitSurface.Build` binds inventory quick-move to Ctrl pointer-down; `ToolkitItemInteraction.Down` otherwise starts the drag. The legacy `InventoryPanelIconScript.OnPress` also handles native quick-move on Ctrl, not Shift. `InventoryPanelScript.GetItem` captures an `InventorySlotTransfer` snapshot, and `RemoveItem` validates it before replacing the source slot.

The plugin keeps the native crate window type. Ctrl-clicking an occupied crate slot withdraws the full stack, up to inventory capacity, through the validated `QuickTake` command; Shift withdraws up to 10 and Ctrl+Shift one. Inventory-side Ctrl quick-move already sends the full stack, while its Shift and Ctrl+Shift paths deposit up to 10 or one item across matching then empty slots in the connected mod-crate group. The plugin intercepts Toolkit `ToolkitItemInteraction.Down` before its drag handler and the Toolkit `TryToolkitQuickMove` callback for Ctrl+Shift, with a legacy `InventoryPanelIconScript.OnPress` fallback. Deposits remove from the captured inventory slot and use Phoenix's existing `SetSlotAndSendNetworkUpdate` path; normal drag/drop remains unchanged. Source inspection is static evidence; manual runtime validation is still required.

## Paintable terrain

The mod terrain entry now sets `isPaintable` alongside its existing `isColorised` flag. The XML requests paint support; the actual in-game paint-tool result remains unverified.

## Crate terrain graphic

The first preview incorrectly numbered the atlas as a 16-by-32 grid of 128-pixel tiles. Phoenix's installed `TerrainUV` instead uses 14 columns, 28 rows, and a 146-pixel pitch; its index-to-coordinate calculation uses `index % 14` and `index / 14` (REA evidence `ev_cf202e543c12e929260d1e8d6043b9211ca33356945634039d3ca679170270e5`). Phoenix's `Default\Data\TerrainData.xml` assigns texture index `145` to the built-in `WoodenCrate` and index `198` to `TitaniumOre`. After the user reported the wrong rocky appearance for `198`, the mod terrain entry was corrected to use `145` for top, side, bottom, and GUI. The Evolved entry's index `173` remains historical reference only; no Evolved texture was extracted or copied. The corrected appearance still needs the user's in-game confirmation.

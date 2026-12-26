using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UIElements;

internal static class StorageCratesQuickTransfer
{
    private const string HarmonyId = "MaddoScientisto.StorageCrates";
    private const string InterfaceName = "StorageCrateWindow";
    private const string QuickTakeCommand = "MaddoScientisto.QuickTake";
    private const int ShiftTransferCount = 10;
    private const int ControlTransferCount = 1;
    private const double MaximumInteractionDistanceSquared = 64.0;
    private const byte EquipmentFeedbackSuccess = 1;
    private const byte EquipmentFeedbackNeedsSpace = 3;

    private static readonly Harmony sHarmony = new Harmony(HarmonyId);
    private static MethodInfo sTryAddConfirmedItem;
    private static FieldInfo sInventoryIconHoverField;
    private static FieldInfo sToolkitItemInteractionKeyField;
    private static bool sInstalled;

    internal static void Install()
    {
        if (sInstalled)
        {
            return;
        }

        MethodInfo buttonClicked = AccessTools.Method(
            typeof(StorageCrateWindow),
            nameof(StorageCrateWindow.ButtonClicked),
            new[] { typeof(string), typeof(SegmentEntity) });
        MethodInfo handleNetworkCommand = AccessTools.Method(
            typeof(StorageCrateWindow),
            nameof(StorageCrateWindow.HandleNetworkCommand),
            new[] { typeof(Player), typeof(NetworkInterfaceCommand) });
        MethodInfo inventoryIconOnPress = AccessTools.Method(
            typeof(InventoryPanelIconScript),
            "OnPress",
            new[] { typeof(bool) });
        MethodInfo inventoryIconToolkitQuickMove = AccessTools.Method(
            typeof(InventoryPanelIconScript),
            nameof(InventoryPanelIconScript.TryToolkitQuickMove),
            Type.EmptyTypes);
        MethodInfo toolkitItemInteractionDown = AccessTools.Method(
            typeof(ToolkitItemInteraction),
            "Down",
            new[] { typeof(PointerDownEvent) });
        sInventoryIconHoverField = AccessTools.Field(
            typeof(InventoryPanelIconScript),
            "mbHover");
        sToolkitItemInteractionKeyField = AccessTools.Field(
            typeof(ToolkitItemInteraction),
            "key");
        sTryAddConfirmedItem = AccessTools.Method(
            typeof(PlayerInventory),
            "TryAddConfirmedItem",
            new[] { typeof(ItemBase), typeof(bool).MakeByRefType() });

        if (buttonClicked == null
            || handleNetworkCommand == null
            || inventoryIconOnPress == null
            || inventoryIconToolkitQuickMove == null
            || toolkitItemInteractionDown == null
            || sInventoryIconHoverField == null
            || sToolkitItemInteractionKeyField == null
            || sTryAddConfirmedItem == null)
        {
            throw new InvalidOperationException(
                "The installed Phoenix build is missing a required Storage Crates quick-transfer method or field.");
        }

        sHarmony.Patch(
            buttonClicked,
            prefix: new HarmonyMethod(typeof(StorageCratesQuickTransfer), nameof(ButtonClickedPrefix)));
        sHarmony.Patch(
            handleNetworkCommand,
            prefix: new HarmonyMethod(typeof(StorageCratesQuickTransfer), nameof(HandleNetworkCommandPrefix)));
        sHarmony.Patch(
            inventoryIconOnPress,
            prefix: new HarmonyMethod(typeof(StorageCratesQuickTransfer), nameof(InventoryIconOnPressPrefix)));
        sHarmony.Patch(
            inventoryIconToolkitQuickMove,
            prefix: new HarmonyMethod(typeof(StorageCratesQuickTransfer), nameof(InventoryIconTryToolkitQuickMovePrefix)));
        sHarmony.Patch(
            toolkitItemInteractionDown,
            prefix: new HarmonyMethod(typeof(StorageCratesQuickTransfer), nameof(ToolkitItemInteractionDownPrefix)));
        sInstalled = true;
        Debug.Log("[Storage Crates] Installed quick-transfer patches for both transfer directions.");
    }

    private static bool ButtonClickedPrefix(
        string name,
        SegmentEntity targetEntity,
        ref bool __result)
    {
        bool shiftDown = IsShiftDown();
        bool controlDown = IsControlDown();
        if (!shiftDown && !controlDown)
        {
            return true;
        }

        if (!TryParseSlotName(name, out int crateIndex, out int itemIndex)
            || !TryResolveSlot(targetEntity, crateIndex, itemIndex, out _, out _, out ItemBase item)
            || item == null)
        {
            return true;
        }

        int stackSize = ItemManager.GetCurrentStackSize(item);
        if (stackSize <= 0)
        {
            return true;
        }

        int transferCount = shiftDown
            ? (controlDown ? ControlTransferCount : ShiftTransferCount)
            : stackSize;
        int requestedCount = Math.Min(transferCount, stackSize);
        ItemBase expectedItem = ItemManager.CloneItem(item);

        if (WorldScript.mbIsServer)
        {
            __result = TryTransferFromCrate(
                WorldScript.mLocalPlayer,
                targetEntity as StorageCrate,
                crateIndex,
                itemIndex,
                requestedCount,
                expectedItem,
                out _);
            return false;
        }

        NetworkManager network = NetworkManager.instance;
        if (network?.mClientThread?.mInterfaceCommands == null)
        {
            Debug.LogError("[Storage Crates] Cannot send quick transfer: the interface command queue is unavailable.");
            return true;
        }

        string payload = $"{crateIndex},{itemIndex},{requestedCount}";
        network.SendInterfaceCommand(
            InterfaceName,
            QuickTakeCommand,
            payload,
            expectedItem,
            targetEntity,
            0f);
        __result = true;
        return false;
    }

    private static bool InventoryIconOnPressPrefix(
        InventoryPanelIconScript __instance,
        bool isPressed)
    {
        if (!isPressed
            || __instance == null
            || !IsShiftDown()
            || __instance.target == null
            || !(bool)sInventoryIconHoverField.GetValue(__instance))
        {
            return true;
        }

        UIManager uiManager = UIManager.instance;
        if (uiManager == null
            || (uiManager.mSplitPanel != null && uiManager.mSplitPanel.gameObject.activeSelf)
            || !TryGetOpenModStorageCrate(
                uiManager,
                out StorageCrate interactionCrate,
                out StorageCrate center)
            || !TryParseInventorySlotName(__instance.gameObject.name, out int inventoryX, out int inventoryY))
        {
            return true;
        }

        Player player = WorldScript.mLocalPlayer;
        if (player?.mInventory == null)
        {
            return true;
        }

        if (!TryQuickStoreFromInventory(
                __instance.target,
                __instance.gameObject.name,
                inventoryX,
                inventoryY,
                interactionCrate,
                center,
                player,
                IsControlDown() ? ControlTransferCount : ShiftTransferCount))
        {
            return true;
        }

        return false;
    }

    private static bool InventoryIconTryToolkitQuickMovePrefix(
        InventoryPanelIconScript __instance,
        ref bool __result)
    {
        if (__instance == null
            || !IsShiftDown()
            || __instance.target == null
            || !TryParseInventorySlotName(__instance.gameObject.name, out int inventoryX, out int inventoryY)
            || !TryGetOpenModStorageCrate(
                UIManager.instance,
                out StorageCrate interactionCrate,
                out StorageCrate center)
            || WorldScript.mLocalPlayer?.mInventory == null)
        {
            return true;
        }

        if (!TryQuickStoreFromInventory(
                __instance.target,
                __instance.gameObject.name,
                inventoryX,
                inventoryY,
                interactionCrate,
                center,
                WorldScript.mLocalPlayer,
                IsControlDown() ? ControlTransferCount : ShiftTransferCount))
        {
            return true;
        }

        __result = true;
        return false;
    }

    private static bool ToolkitItemInteractionDownPrefix(
        ToolkitItemInteraction __instance,
        PointerDownEvent evt)
    {
        if (__instance == null
            || evt == null
            || evt.button != 0
            || !evt.shiftKey
            || DragAndDropManager.mbDragging)
        {
            return true;
        }

        string slotName = (string)sToolkitItemInteractionKeyField.GetValue(__instance);
        if (!TryParseInventorySlotName(slotName, out int inventoryX, out int inventoryY)
            || !TryGetOpenModStorageCrate(
                UIManager.instance,
                out StorageCrate interactionCrate,
                out StorageCrate center)
            || !InventoryPanelScript.mbIsActive
            || InventoryPanelScript.instance == null
            || WorldScript.mLocalPlayer?.mInventory == null)
        {
            return true;
        }

        if (!TryQuickStoreFromInventory(
                InventoryPanelScript.instance,
                slotName,
                inventoryX,
                inventoryY,
                interactionCrate,
                center,
                WorldScript.mLocalPlayer,
                evt.ctrlKey ? ControlTransferCount : ShiftTransferCount))
        {
            return true;
        }

        evt.StopImmediatePropagation();
        return false;
    }

    private static bool TryGetOpenModStorageCrate(
        UIManager uiManager,
        out StorageCrate interactionCrate,
        out StorageCrate center)
    {
        interactionCrate = null;
        center = null;
        if (uiManager == null
            || (uiManager.mSplitPanel != null && uiManager.mSplitPanel.gameObject.activeSelf)
            || uiManager.mGenericMachinePanel == null
            || !uiManager.mGenericMachinePanel.gameObject.activeInHierarchy
            || !(uiManager.mGenericMachinePanel.currentWindow is StorageCrateWindow window)
            || !(uiManager.mGenericMachinePanel.targetEntity is ModStorageCrate targetCrate)
            || !(window.mCrateCentre is ModStorageCrate windowCenter))
        {
            return false;
        }

        interactionCrate = targetCrate;
        center = windowCenter.GetCenter();
        return center is ModStorageCrate
            && center.mItems != null
            && targetCrate.GetCenter() == center;
    }

    private static bool TryQuickStoreFromInventory(
        InventoryPanelScript inventoryPanel,
        string slotName,
        int inventoryX,
        int inventoryY,
        StorageCrate interactionCrate,
        StorageCrate center,
        Player player,
        int transferCount)
    {
        ItemBase sourceItem = inventoryPanel.GetItem(slotName);
        if (sourceItem == null)
        {
            return false;
        }

        if (player.mInventory.GetItemAt(inventoryX, inventoryY) != sourceItem)
        {
            Debug.LogWarning("[Storage Crates] Ignored quick store because the clicked inventory slot changed.");
            return true;
        }

        if (!IsPlayerInRange(player, interactionCrate))
        {
            UIManager.instance.SetInfoText("Too far from the Storage Crate.", 3f, true);
            return true;
        }

        int sourceCount = ItemManager.GetCurrentStackSize(sourceItem);
        if (sourceCount <= 0)
        {
            return true;
        }

        int requestedCount = Math.Min(transferCount, sourceCount);
        if (!TryPlanStoreToCrate(
                center,
                sourceItem,
                requestedCount,
                out List<(StorageCrate crate, int itemIndex, ItemBase item)> slotUpdates,
                out int acceptedCount))
        {
            UIManager.instance.SetInfoText("The Storage Crate is full.", 3f, true);
            return true;
        }

        ItemBase remainingItem = null;
        if (acceptedCount < sourceCount)
        {
            if (!IsStackable(sourceItem))
            {
                Debug.LogError("[Storage Crates] A non-stackable item had a partial quick-store plan.");
                return true;
            }

            remainingItem = ItemManager.CloneItem(sourceItem);
            ItemManager.SetItemCount(remainingItem, sourceCount - acceptedCount);
        }

        if (!inventoryPanel.RemoveItem(slotName, sourceItem, remainingItem))
        {
            Debug.LogWarning("[Storage Crates] Inventory changed before the quick store could commit.");
            return true;
        }

        foreach ((StorageCrate crate, int itemIndex, ItemBase item) in slotUpdates)
        {
            StorageCrateWindow.SetSlotAndSendNetworkUpdate(player, crate, itemIndex, item);
        }

        return true;
    }

    private static bool TryPlanStoreToCrate(
        StorageCrate center,
        ItemBase sourceItem,
        int requestedCount,
        out List<(StorageCrate crate, int itemIndex, ItemBase item)> slotUpdates,
        out int acceptedCount)
    {
        slotUpdates = new List<(StorageCrate crate, int itemIndex, ItemBase item)>();
        acceptedCount = 0;
        if (center == null
            || !(center is ModStorageCrate)
            || center.mItems == null
            || sourceItem == null
            || requestedCount <= 0)
        {
            return false;
        }

        int remainingCount = requestedCount;
        int crateCount = 1 + (center.mConnectedCrates?.Count ?? 0);
        if (IsStackable(sourceItem))
        {
            for (int crateIndex = 0; crateIndex < crateCount && remainingCount > 0; crateIndex++)
            {
                StorageCrate crate = GetGroupCrate(center, crateIndex);
                if (!(crate is ModStorageCrate) || crate.mItems == null)
                {
                    continue;
                }

                for (int itemIndex = 0; itemIndex < crate.mItems.Length && remainingCount > 0; itemIndex++)
                {
                    ItemBase existingItem = crate.mItems[itemIndex];
                    if (!IsStackable(existingItem)
                        || !ItemManager.AreItemsTheSame(sourceItem, existingItem))
                    {
                        continue;
                    }

                    int currentCount = ItemManager.GetCurrentStackSize(existingItem);
                    int capacity = Math.Max(0, GetCrateStackLimit(existingItem) - currentCount);
                    int amount = Math.Min(remainingCount, capacity);
                    if (amount <= 0)
                    {
                        continue;
                    }

                    ItemBase mergedItem = ItemManager.CloneItem(existingItem);
                    ItemManager.SetItemCount(mergedItem, currentCount + amount);
                    slotUpdates.Add((crate, itemIndex, mergedItem));
                    remainingCount -= amount;
                }
            }
        }

        for (int crateIndex = 0; crateIndex < crateCount && remainingCount > 0; crateIndex++)
        {
            StorageCrate crate = GetGroupCrate(center, crateIndex);
            if (!(crate is ModStorageCrate) || crate.mItems == null)
            {
                continue;
            }

            for (int itemIndex = 0; itemIndex < crate.mItems.Length && remainingCount > 0; itemIndex++)
            {
                if (crate.mItems[itemIndex] != null)
                {
                    continue;
                }

                int amount = Math.Min(remainingCount, GetCrateStackLimit(sourceItem));
                if (amount <= 0)
                {
                    continue;
                }

                ItemBase storedItem = ItemManager.CloneItem(sourceItem);
                if (IsStackable(storedItem))
                {
                    ItemManager.SetItemCount(storedItem, amount);
                }

                slotUpdates.Add((crate, itemIndex, storedItem));
                remainingCount -= amount;
            }
        }

        acceptedCount = requestedCount - remainingCount;
        return acceptedCount > 0;
    }

    private static StorageCrate GetGroupCrate(StorageCrate center, int crateIndex)
    {
        if (crateIndex == 0)
        {
            return center;
        }

        if (center.mConnectedCrates == null || crateIndex > center.mConnectedCrates.Count)
        {
            return null;
        }

        return center.mConnectedCrates[crateIndex - 1];
    }

    private static int GetCrateStackLimit(ItemBase item)
    {
        if (item is ItemCubeStack cubeStack)
        {
            return Math.Max(1, TerrainData.GetMaxStackSize(cubeStack.mCubeType));
        }

        if (item is ItemStack)
        {
            return Math.Max(1, ItemManager.GetMaxStackSize(item));
        }

        return 1;
    }

    private static bool IsStackable(ItemBase item)
    {
        return item is ItemCubeStack || item is ItemStack;
    }

    private static bool HandleNetworkCommandPrefix(
        Player player,
        NetworkInterfaceCommand nic,
        ref NetworkInterfaceResponse __result)
    {
        if (nic == null || nic.command != QuickTakeCommand)
        {
            return true;
        }

        StorageCrate targetCrate = nic.target as StorageCrate;
        __result = new NetworkInterfaceResponse
        {
            entity = targetCrate,
            inventory = player?.mInventory
        };

        if (!WorldScript.mbIsServer
            || player == null
            || targetCrate == null
            || nic.itemContext == null
            || !TryParseRequest(nic.payload, out int crateIndex, out int itemIndex, out int requestedCount))
        {
            return false;
        }

        bool transferred = TryTransferFromCrate(
            player,
            targetCrate,
            crateIndex,
            itemIndex,
            requestedCount,
            nic.itemContext,
            out bool needsSpace);
        if (transferred)
        {
            __result.equipmentFeedback = EquipmentFeedbackSuccess;
        }
        else if (needsSpace)
        {
            __result.equipmentFeedback = EquipmentFeedbackNeedsSpace;
        }

        return false;
    }

    private static bool TryTransferFromCrate(
        Player player,
        StorageCrate targetCrate,
        int crateIndex,
        int itemIndex,
        int requestedCount,
        ItemBase expectedItem,
        out bool needsSpace)
    {
        needsSpace = false;
        if (player?.mInventory == null
            || expectedItem == null
            || requestedCount <= 0
            || !IsPlayerInRange(player, targetCrate)
            || !TryResolveSlot(targetCrate, crateIndex, itemIndex, out _, out StorageCrate crate, out ItemBase sourceItem)
            || sourceItem == null
            || !ItemManager.AreItemsTheSame(sourceItem, expectedItem))
        {
            return false;
        }

        int sourceCount = ItemManager.GetCurrentStackSize(sourceItem);
        if (sourceCount <= 0
            || sourceCount != ItemManager.GetCurrentStackSize(expectedItem)
            || requestedCount > sourceCount)
        {
            return false;
        }

        PlayerInventory inventory = player.mInventory;
        int offeredCount = requestedCount;
        ItemBase transferredItem = ItemManager.CloneItem(sourceItem);
        if (offeredCount < sourceCount)
        {
            ItemManager.SetItemCount(transferredItem, offeredCount);
        }

        int acceptedCount = Math.Min(offeredCount, inventory.GetReceiveCapacity(transferredItem));
        if (acceptedCount <= 0)
        {
            needsSpace = true;
            return false;
        }

        if (acceptedCount < offeredCount)
        {
            ItemManager.SetItemCount(transferredItem, acceptedCount);
        }

        if (!TryAddToInventory(player, inventory, transferredItem))
        {
            return false;
        }

        ItemBase remainingItem = null;
        if (acceptedCount < sourceCount)
        {
            remainingItem = ItemManager.CloneItem(sourceItem);
            ItemManager.SetItemCount(remainingItem, sourceCount - acceptedCount);
        }

        StorageCrateWindow.SetSlot(player, crate, itemIndex, remainingItem);
        return true;
    }

    private static bool TryAddToInventory(Player player, PlayerInventory inventory, ItemBase item)
    {
        if (player.mbIsLocalPlayer)
        {
            return inventory.AddItem(item);
        }

        object[] arguments = { item, false };
        return (bool)sTryAddConfirmedItem.Invoke(inventory, arguments);
    }

    private static bool TryResolveSlot(
        SegmentEntity targetEntity,
        int crateIndex,
        int itemIndex,
        out StorageCrate center,
        out StorageCrate crate,
        out ItemBase item)
    {
        center = null;
        crate = null;
        item = null;

        if (!(targetEntity is StorageCrate targetCrate))
        {
            return false;
        }

        center = targetCrate.GetCenter();
        if (!(center is ModStorageCrate) || crateIndex < 0)
        {
            return false;
        }

        if (crateIndex == 0)
        {
            crate = center;
        }
        else if (center.mConnectedCrates != null && crateIndex <= center.mConnectedCrates.Count)
        {
            crate = center.mConnectedCrates[crateIndex - 1];
        }

        if (!(crate is ModStorageCrate)
            || crate.mItems == null
            || itemIndex < 0
            || itemIndex >= crate.mItems.Length)
        {
            return false;
        }

        item = crate.mItems[itemIndex];
        return true;
    }

    private static bool IsPlayerInRange(Player player, StorageCrate targetCrate)
    {
        if (targetCrate == null)
        {
            return false;
        }

        double x = (double)targetCrate.mnX - player.mnWorldX;
        double y = (double)targetCrate.mnY - player.mnWorldY;
        double z = (double)targetCrate.mnZ - player.mnWorldZ;
        return x * x + y * y + z * z <= MaximumInteractionDistanceSquared;
    }

    private static bool TryParseSlotName(string name, out int crateIndex, out int itemIndex)
    {
        crateIndex = -1;
        itemIndex = -1;
        if (string.IsNullOrEmpty(name)
            || !name.StartsWith("crate", StringComparison.Ordinal))
        {
            return false;
        }

        int itemSeparator = name.IndexOf("item", "crate".Length, StringComparison.Ordinal);
        if (itemSeparator <= "crate".Length
            || itemSeparator + "item".Length >= name.Length)
        {
            return false;
        }

        return int.TryParse(name.Substring("crate".Length, itemSeparator - "crate".Length), out crateIndex)
            && int.TryParse(name.Substring(itemSeparator + "item".Length), out itemIndex);
    }

    private static bool TryParseInventorySlotName(string name, out int inventoryX, out int inventoryY)
    {
        inventoryX = -1;
        inventoryY = -1;
        const string prefix = "Inventory_Slot";
        const string suffix = "_Collider";
        if (string.IsNullOrEmpty(name)
            || !name.StartsWith(prefix, StringComparison.Ordinal)
            || !name.EndsWith(suffix, StringComparison.Ordinal))
        {
            return false;
        }

        int numberLength = name.Length - prefix.Length - suffix.Length;
        if (numberLength <= 0
            || !int.TryParse(name.Substring(prefix.Length, numberLength), out int slotNumber)
            || slotNumber < 1
            || slotNumber > 80)
        {
            return false;
        }

        int inventoryIndex = slotNumber - 1;
        inventoryX = inventoryIndex % 10;
        inventoryY = inventoryIndex / 10;
        return true;
    }

    private static bool IsShiftDown()
    {
        return PhoenixInput.GetKey(KeyCode.LeftShift)
            || PhoenixInput.GetKey(KeyCode.RightShift);
    }

    private static bool IsControlDown()
    {
        return PhoenixInput.GetKey(KeyCode.LeftControl)
            || PhoenixInput.GetKey(KeyCode.RightControl);
    }

    private static bool TryParseRequest(
        string payload,
        out int crateIndex,
        out int itemIndex,
        out int requestedCount)
    {
        crateIndex = -1;
        itemIndex = -1;
        requestedCount = 0;
        if (string.IsNullOrEmpty(payload))
        {
            return false;
        }

        string[] parts = payload.Split(',');
        return parts.Length == 3
            && int.TryParse(parts[0], out crateIndex)
            && int.TryParse(parts[1], out itemIndex)
            && int.TryParse(parts[2], out requestedCount)
            && crateIndex >= 0
            && itemIndex >= 0
            && requestedCount > 0;
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public sealed class ModStorageCrate : StorageCrate
{
    private const float GroupScanRetryIntervalSeconds = 0.5f;

    private readonly byte mCreationFlags;
    private string mLastGroupScanDiagnostic;
    private bool mHolobaseProjectionUnavailable;
    private bool mGroupNeedsRebuild = true;
    private float mNextGroupScanTime;

    public ModStorageCrate(
        Segment segment,
        long x,
        long y,
        long z,
        ushort cube,
        byte flags,
        ushort value,
        bool fromDisk)
        : base(segment, x, y, z, cube, flags, value, fromDisk)
    {
        mCreationFlags = flags;
        mType = eSegmentEntity.Mod;
        mbNeedsUnityUpdate = true;
        EnsureTemporaryCenter();
    }

    public override HoloMachineEntity CreateHolobaseEntity(Holobase holobase)
    {
        if (mHolobaseProjectionUnavailable)
        {
            return null;
        }

        try
        {
            return base.CreateHolobaseEntity(holobase);
        }
        catch (IndexOutOfRangeException exception)
            when (IsFaceQuaternionIndexError(exception))
        {
            mHolobaseProjectionUnavailable = true;
            Debug.LogWarning(
                $"[Storage Crates] Skipping holographic-map visual for crate at " +
                $"({mnX}, {mnY}, {mnZ}); Phoenix's face-rotation lookup failed for " +
                $"creation flags 0x{mCreationFlags:X2}: {exception.Message}");
            return null;
        }
    }

    public override void UnityUpdate()
    {
        base.UnityUpdate();

        if (!mGroupNeedsRebuild
            || mSegment == null
            || WorldScript.instance == null
            || Time.time < mNextGroupScanTime)
        {
            return;
        }

        mNextGroupScanTime = Time.time + GroupScanRetryIntervalSeconds;
        if (!TryRebuildGroup(out string pendingReason))
        {
            LogPendingGroupScan(pendingReason);
        }
    }

    public override void LowFrequencyUpdate()
    {
        mbNeedsLowFrequencyUpdate = false;
    }

    private bool TryRebuildGroup(out string pendingReason)
    {
        List<ModStorageCrate> crates = GetConnectedCrates(out bool groupIsComplete, out pendingReason);
        if (!groupIsComplete)
        {
            return false;
        }

        crates.Sort(ComparePosition);
        ModStorageCrate center = crates[0];
        bool groupChanged = false;

        foreach (ModStorageCrate crate in crates)
        {
            bool isCenter = ReferenceEquals(crate, center);
            bool changed = crate.mState != State.Connected
                || crate.mbIsCenter != isCenter
                || crate.mConnectedCenter != (isCenter ? null : center)
                || crate.HasDifferentConnectedCrates(crates, center, isCenter);

            crate.mbIsCenter = isCenter;
            crate.mConnectedCenter = isCenter ? null : center;
            crate.mnConnectedX = isCenter ? 0 : center.mnX;
            crate.mnConnectedY = isCenter ? 0 : center.mnY;
            crate.mnConnectedZ = isCenter ? 0 : center.mnZ;
            crate.mState = State.Connected;
            crate.mConnectedCrates.Clear();

            if (isCenter)
            {
                foreach (ModStorageCrate connectedCrate in crates)
                {
                    if (!ReferenceEquals(connectedCrate, center))
                    {
                        crate.mConnectedCrates.Add(connectedCrate);
                    }
                }

            }

            if (changed)
            {
                crate.mbNetworkUpdated = true;
                if (WorldScript.mbIsServer)
                {
                    crate.MarkDirtyDelayed();
                    crate.RequestImmediateNetworkUpdate();
                }
            }

            groupChanged |= changed;
            crate.mbNeedsLowFrequencyUpdate = false;
            crate.mGroupNeedsRebuild = false;
            crate.mbNeedsUnityUpdate = false;
        }

        if (groupChanged)
        {
            Debug.Log(
                $"[Storage Crates] Group resolved at ({center.mnX}, {center.mnY}, {center.mnZ}) " +
                $"with {crates.Count} crate(s).");
        }

        mLastGroupScanDiagnostic = null;
        return true;
    }

    public override void OnDelete()
    {
        HashSet<ModStorageCrate> affectedCrates = new HashSet<ModStorageCrate>();

        if (mbIsCenter)
        {
            AddConnectedCrates(affectedCrates, mConnectedCrates);
        }

        if (mConnectedCenter is ModStorageCrate center)
        {
            affectedCrates.Add(center);
            AddConnectedCrates(affectedCrates, center.mConnectedCrates);
        }

        foreach (ModStorageCrate crate in affectedCrates)
        {
            if (ReferenceEquals(crate, this))
            {
                continue;
            }

            crate.ResetGroup();
            crate.QueueLowFrequencyUpdate();
        }

        mConnectedCrates.Clear();
        mConnectedCenter = null;
        mbIsCenter = false;

        if (!WorldScript.mbIsServer)
        {
            return;
        }

        foreach (ItemBase item in mItems)
        {
            if (item != null)
            {
                ItemManager.instance.DropItem(item, mnX, mnY, mnZ, Vector3.zero);
            }
        }
    }

    public bool EnsureWindowGroup()
    {
        if (TryRebuildGroup(out string pendingReason))
        {
            return true;
        }

        LogPendingGroupScan(pendingReason);
        QueueLowFrequencyUpdate();
        return false;
    }

    public override void Read(BinaryReader reader, int entityVersion)
    {
        base.Read(reader, entityVersion);
        mGroupNeedsRebuild = true;
        EnsureTemporaryCenter();
    }

    public override void ReadNetworkUpdate(BinaryReader reader)
    {
        base.ReadNetworkUpdate(reader);
        mGroupNeedsRebuild = true;
        EnsureTemporaryCenter();
        QueueLowFrequencyUpdate();
    }

    private List<ModStorageCrate> GetConnectedCrates(
        out bool groupIsComplete,
        out string pendingReason)
    {
        groupIsComplete = true;
        pendingReason = null;
        List<ModStorageCrate> crates = new List<ModStorageCrate>();
        HashSet<ModStorageCrate> visited = new HashSet<ModStorageCrate>();
        Queue<ModStorageCrate> pending = new Queue<ModStorageCrate>();

        visited.Add(this);
        pending.Enqueue(this);

        while (pending.Count > 0)
        {
            ModStorageCrate crate = pending.Dequeue();
            crates.Add(crate);

            for (int direction = 0; direction < 6; direction++)
            {
                long x = crate.mnX;
                long y = crate.mnY;
                long z = crate.mnZ;

                switch (direction)
                {
                    case 0:
                        x--;
                        break;
                    case 1:
                        x++;
                        break;
                    case 2:
                        y--;
                        break;
                    case 3:
                        y++;
                        break;
                    case 4:
                        z--;
                        break;
                    default:
                        z++;
                        break;
                }

                Segment segment = crate.AttemptGetSegment(x, y, z);
                if (segment == null)
                {
                    segment = WorldScript.instance.GetSegment(x, y, z);
                }

                if (segment == null || !segment.IsSegmentInAGoodState())
                {
                    groupIsComplete = false;
                    pendingReason ??= $"neighbor segment ({x}, {y}, {z}) is unavailable or not ready";
                    continue;
                }

                if (segment.GetCube(x, y, z) != crate.mCube)
                {
                    continue;
                }

                if (segment.FetchEntity(eSegmentEntity.Mod, x, y, z) is not ModStorageCrate adjacentCrate)
                {
                    groupIsComplete = false;
                    pendingReason ??= $"matching mod cube at ({x}, {y}, {z}) has no crate entity yet";
                    continue;
                }

                if (visited.Add(adjacentCrate))
                {
                    pending.Enqueue(adjacentCrate);
                }
            }
        }

        return crates;
    }

    private static bool IsFaceQuaternionIndexError(IndexOutOfRangeException exception)
    {
        var target = exception.TargetSite;
        return target != null
            && target.DeclaringType == typeof(SegmentCustomRenderer)
            && target.Name == "GetFaceQuaternion";
    }

    private void LogPendingGroupScan(string reason)
    {
        if (mLastGroupScanDiagnostic == reason)
        {
            return;
        }

        mLastGroupScanDiagnostic = reason;
        Debug.LogWarning(
            $"[Storage Crates] Group scan for ({mnX}, {mnY}, {mnZ}) is pending: {reason}.");
    }

    private bool HasDifferentConnectedCrates(
        List<ModStorageCrate> group,
        ModStorageCrate center,
        bool isCenter)
    {
        int expectedCount = isCenter ? group.Count - 1 : 0;
        if (mConnectedCrates.Count != expectedCount)
        {
            return true;
        }

        if (!isCenter)
        {
            return false;
        }

        int index = 0;
        foreach (ModStorageCrate crate in group)
        {
            if (ReferenceEquals(crate, center))
            {
                continue;
            }

            if (!ReferenceEquals(mConnectedCrates[index++], crate))
            {
                return true;
            }
        }

        return false;
    }

    private void ResetGroup()
    {
        mbIsCenter = false;
        mConnectedCenter = null;
        mnConnectedX = 0;
        mnConnectedY = 0;
        mnConnectedZ = 0;
        mConnectedCrates.Clear();
        mState = State.LookingForCenter;
        mGroupNeedsRebuild = true;
        EnsureTemporaryCenter();
    }

    private void EnsureTemporaryCenter()
    {
        if (mbIsCenter || mConnectedCenter != null)
        {
            return;
        }

        mbIsCenter = true;
        mConnectedCenter = null;
        mnConnectedX = 0;
        mnConnectedY = 0;
        mnConnectedZ = 0;
        mConnectedCrates.Clear();
        mState = State.Connected;
    }

    private void QueueLowFrequencyUpdate()
    {
        mGroupNeedsRebuild = true;
        mbNeedsUnityUpdate = true;
        mbNeedsLowFrequencyUpdate = true;
        if (mSegment == null)
        {
            return;
        }

        mSegment.mbNeedsLowFrequencyUpdate = true;
        if (!mSegment.mbIsQueuedForUpdate && WorldScript.instance != null)
        {
            WorldScript.instance.mSegmentUpdater.AddSegment(mSegment);
        }
    }

    private static void AddConnectedCrates(
        HashSet<ModStorageCrate> target,
        List<StorageCrate> connectedCrates)
    {
        foreach (StorageCrate crate in connectedCrates)
        {
            if (crate is ModStorageCrate modStorageCrate)
            {
                target.Add(modStorageCrate);
            }
        }
    }

    private static int ComparePosition(ModStorageCrate left, ModStorageCrate right)
    {
        int comparison = left.mnX.CompareTo(right.mnX);
        if (comparison != 0)
        {
            return comparison;
        }

        comparison = left.mnY.CompareTo(right.mnY);
        return comparison != 0 ? comparison : left.mnZ.CompareTo(right.mnZ);
    }
}

public sealed class ModStorageCrateWindow : BaseMachineWindow
{
    private const int SlotsPerRow = 5;
    private const int SlotSpacing = 60;
    private const int GridOffsetY = 60;

    private readonly StorageCrateWindow mCrateInteractions = new StorageCrateWindow();
    private StorageCrate[] mRenderedGroup;
    private string[] mRenderedIcons = Array.Empty<string>();
    private Color[] mRenderedColors = Array.Empty<Color>();
    private string[] mRenderedStackLabels = Array.Empty<string>();
    private string mRenderedSummary;

    public override void SpawnWindow(SegmentEntity targetEntity)
    {
        if (targetEntity is not ModStorageCrate crate)
        {
            Debug.LogError(
                $"[Storage Crates] Cannot open crate UI for entity type '{targetEntity?.GetType().Name ?? "null"}'.");
            HideWindow();
            return;
        }

        if (!crate.EnsureWindowGroup())
        {
            HideWindow();
            return;
        }

        StorageCrate center = crate.GetCenter();
        if (center == null)
        {
            Debug.LogError("[Storage Crates] Cannot draw crate UI without a group center.");
            HideWindow();
            return;
        }

        DrawWindow(center);
    }

    public override void UpdateMachine(SegmentEntity targetEntity)
    {
        if (targetEntity is not ModStorageCrate crate)
        {
            HideWindow();
            return;
        }

        if (targetEntity.mbNetworkUpdated)
        {
            targetEntity.mbNetworkUpdated = false;
        }

        if (mRenderedGroup == null)
        {
            return;
        }

        StorageCrate center = crate.GetCenter();
        if (!IsRenderedGroupCurrent(center))
        {
            manager.ClearWindow();
            SpawnWindow(crate);
            if (mRenderedGroup == null)
            {
                return;
            }
        }

        center = crate.GetCenter();
        if (center == null || !IsRenderedGroupCurrent(center))
        {
            manager.ClearWindow();
            SpawnWindow(crate);
            return;
        }

        RefreshWindow(center);
    }

    private void DrawWindow(StorageCrate center)
    {
        mRenderedGroup = new StorageCrate[center.mConnectedCrates.Count + 1];
        mRenderedGroup[0] = center;
        for (int i = 0; i < center.mConnectedCrates.Count; i++)
        {
            mRenderedGroup[i + 1] = center.mConnectedCrates[i];
        }

        int totalSlots = 0;
        foreach (StorageCrate crate in mRenderedGroup)
        {
            totalSlots += crate.mItems.Length;
        }

        mRenderedIcons = new string[totalSlots];
        mRenderedColors = new Color[totalSlots];
        mRenderedStackLabels = new string[totalSlots];
        mRenderedSummary = null;

        UIManager.instance.ShowInventoryPanel();
        Transform labelHolder = GenericMachinePanelScript.instance.Label_Holder.transform;
        Vector3 labelPosition = labelHolder.position;
        labelHolder.position = new Vector3(labelPosition.x, labelPosition.y, 69.3f);
        manager.SetTitle(PersistentSettings.GetString("Storage Crate"));
        manager.AddBigLabel(
            "UsedStorage",
            GetStorageSummary(mRenderedGroup),
            Color.white,
            10,
            0);
        manager.AddBigLabel(
            "ConnectedCrates",
            $"{mRenderedGroup.Length} crates",
            Color.cyan,
            180,
            0);

        int slotNumber = 0;
        for (int crateIndex = 0; crateIndex < mRenderedGroup.Length; crateIndex++)
        {
            StorageCrate crate = mRenderedGroup[crateIndex];
            for (int itemIndex = 0; itemIndex < crate.mItems.Length; itemIndex++)
            {
                string slotName = GetSlotName(crateIndex, itemIndex);
                GetSlotDisplay(crate.mItems[itemIndex], out string icon, out Color color, out string stackLabel);

                int column = slotNumber % SlotsPerRow;
                int row = slotNumber / SlotsPerRow;
                int x = column * SlotSpacing + 10;
                int y = row * SlotSpacing + GridOffsetY;
                manager.AddIcon(slotName, icon, color, x, y);
                manager.AddLabel(
                    GenericMachineManager.LabelType.OneLineHalfWidth,
                    GetStackLabelName(slotNumber),
                    stackLabel,
                    Color.white,
                    background: false,
                    x + 28,
                    y + 17);

                mRenderedIcons[slotNumber] = icon;
                mRenderedColors[slotNumber] = color;
                mRenderedStackLabels[slotNumber] = stackLabel;
                slotNumber++;
            }
        }

        mRenderedSummary = GetStorageSummary(mRenderedGroup);
    }

    private void RefreshWindow(StorageCrate center)
    {
        int slotNumber = 0;
        int usedSlots = 0;

        for (int crateIndex = 0; crateIndex < mRenderedGroup.Length; crateIndex++)
        {
            StorageCrate crate = mRenderedGroup[crateIndex];
            for (int itemIndex = 0; itemIndex < crate.mItems.Length; itemIndex++)
            {
                ItemBase item = crate.mItems[itemIndex];
                if (item != null)
                {
                    usedSlots++;
                }

                GetSlotDisplay(item, out string icon, out Color color, out string stackLabel);
                if (!string.Equals(mRenderedIcons[slotNumber], icon, StringComparison.Ordinal)
                    || !mRenderedColors[slotNumber].Equals(color))
                {
                    manager.UpdateIcon(GetSlotName(crateIndex, itemIndex), icon, color);
                    mRenderedIcons[slotNumber] = icon;
                    mRenderedColors[slotNumber] = color;
                }

                if (!string.Equals(mRenderedStackLabels[slotNumber], stackLabel, StringComparison.Ordinal))
                {
                    manager.UpdateLabel(GetStackLabelName(slotNumber), stackLabel, Color.white);
                    mRenderedStackLabels[slotNumber] = stackLabel;
                }

                slotNumber++;
            }
        }

        string summary = GetStorageSummary(usedSlots, mRenderedIcons.Length);
        if (!string.Equals(mRenderedSummary, summary, StringComparison.Ordinal))
        {
            manager.UpdateLabel("UsedStorage", summary, Color.white);
            mRenderedSummary = summary;
        }
    }

    private bool IsRenderedGroupCurrent(StorageCrate center)
    {
        if (center == null
            || mRenderedGroup == null
            || mRenderedGroup.Length != center.mConnectedCrates.Count + 1
            || !ReferenceEquals(mRenderedGroup[0], center))
        {
            return false;
        }

        int slotCount = center.mItems.Length;
        for (int i = 0; i < center.mConnectedCrates.Count; i++)
        {
            StorageCrate connectedCrate = center.mConnectedCrates[i];
            if (!ReferenceEquals(mRenderedGroup[i + 1], connectedCrate))
            {
                return false;
            }

            slotCount += connectedCrate.mItems.Length;
        }

        return slotCount == mRenderedIcons.Length;
    }

    public override void ButtonEnter(string name, SegmentEntity targetEntity)
    {
        mCrateInteractions.ButtonEnter(name, targetEntity);
    }

    public override void ButtonLeave(string name, SegmentEntity targetEntity)
    {
        mCrateInteractions.ButtonLeave(name, targetEntity);
    }

    public override List<HandbookContextEntry> GetContextualHelp(SegmentEntity targetEntity)
    {
        return mCrateInteractions.GetContextualHelp(targetEntity);
    }

    public override ItemBase GetDragItem(string name, SegmentEntity targetEntity)
    {
        return mCrateInteractions.GetDragItem(name, targetEntity);
    }

    public override bool RemoveItem(
        string name,
        ItemBase originalItem,
        ItemBase swapitem,
        SegmentEntity targetEntity)
    {
        return mCrateInteractions.RemoveItem(name, originalItem, swapitem, targetEntity);
    }

    public override void HandleItemDrag(
        string name,
        ItemBase draggedItem,
        DragAndDropManager.DragRemoveItem dragDelegate,
        SegmentEntity targetEntity)
    {
        mCrateInteractions.HandleItemDrag(name, draggedItem, dragDelegate, targetEntity);
    }

    private void HideWindow()
    {
        mRenderedGroup = null;
        mRenderedIcons = Array.Empty<string>();
        mRenderedColors = Array.Empty<Color>();
        mRenderedStackLabels = Array.Empty<string>();
        mRenderedSummary = null;
        GenericMachinePanelScript.instance.Hide();
        UIManager.RemoveUIRules("Machine");
    }

    private static string GetSlotName(int crateIndex, int itemIndex)
    {
        return $"crate{crateIndex}item{itemIndex}";
    }

    private static string GetStackLabelName(int slotNumber)
    {
        return $"StackSize{slotNumber}";
    }

    private static string GetStorageSummary(StorageCrate[] crates)
    {
        int totalSlots = 0;
        int usedSlots = 0;
        foreach (StorageCrate crate in crates)
        {
            totalSlots += crate.mItems.Length;
            foreach (ItemBase item in crate.mItems)
            {
                if (item != null)
                {
                    usedSlots++;
                }
            }
        }

        return GetStorageSummary(usedSlots, totalSlots);
    }

    private static string GetStorageSummary(int usedSlots, int totalSlots)
    {
        return string.Format(PersistentSettings.GetString("Used_X_X"), usedSlots, totalSlots);
    }

    private static void GetSlotDisplay(
        ItemBase item,
        out string icon,
        out Color color,
        out string stackLabel)
    {
        icon = "empty";
        color = Color.white;
        stackLabel = string.Empty;
        if (item == null)
        {
            return;
        }

        Util.GetIconAndCount(item, out icon, out _, out color);
        int count = ItemManager.GetCurrentStackSize(item);
        if (count == 100)
        {
            stackLabel = count.ToString();
        }
        else if (count < 10)
        {
            stackLabel = $"   {count}";
        }
        else
        {
            stackLabel = $" {count}";
        }
    }
}

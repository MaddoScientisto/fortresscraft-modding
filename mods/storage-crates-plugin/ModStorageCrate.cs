using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public sealed class ModStorageCrate : StorageCrate
{
    private string mLastGroupScanDiagnostic;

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
        mType = eSegmentEntity.Mod;
    }

    public override void LowFrequencyUpdate()
    {
        if (mSegment == null || WorldScript.instance == null)
        {
            mbNeedsLowFrequencyUpdate = false;
            return;
        }

        if (!TryRebuildGroup(out string pendingReason))
        {
            LogPendingGroupScan(pendingReason);
            return;
        }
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

            if (changed && WorldScript.mbIsServer)
            {
                crate.MarkDirtyDelayed();
                crate.RequestImmediateNetworkUpdate();
            }

            groupChanged |= changed;
            crate.mbNeedsLowFrequencyUpdate = false;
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

    public override void ReadNetworkUpdate(BinaryReader reader)
    {
        base.ReadNetworkUpdate(reader);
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
    }

    private void QueueLowFrequencyUpdate()
    {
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

public sealed class ModStorageCrateWindow : StorageCrateWindow
{
    public override void SpawnWindow(SegmentEntity targetEntity)
    {
        if (targetEntity is not ModStorageCrate crate)
        {
            Debug.LogError(
                $"[Storage Crates] Cannot open crate UI for entity type '{targetEntity?.GetType().Name ?? "null"}'.");
            return;
        }

        if (!crate.EnsureWindowGroup())
        {
            GenericMachinePanelScript.instance.Hide();
            UIManager.RemoveUIRules("Machine");
            return;
        }

        base.SpawnWindow(crate);
    }
}

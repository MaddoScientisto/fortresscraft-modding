using System;
using UnityEngine;

internal static class HopperInventoryLookup
{
    private const string StorageHopperTerrainKey = "StorageHopper";
    private const string RubbishHopperTerrainKey = "MaddoScientisto.RubbishHopper";

    private static readonly Vector3Int[] NeighborOffsets =
    {
        new Vector3Int(0, -1, 0),
        new Vector3Int(-1, 0, 0),
        new Vector3Int(1, 0, 0),
        new Vector3Int(0, 1, 0),
        new Vector3Int(0, 0, -1),
        new Vector3Int(0, 0, 1)
    };

    private static ushort sStorageHopperCube;
    private static ushort sRubbishHopperCube;
    private static bool sHasRubbishHopper;
    private static bool sInitialized;

    public static void Initialize()
    {
        if (sInitialized)
        {
            return;
        }

        TerrainData.GetCubeByKey(
            StorageHopperTerrainKey,
            out TerrainDataEntry hopperEntry,
            out _);
        if (hopperEntry == null)
        {
            throw new InvalidOperationException(
                $"Phoenix terrain key '{StorageHopperTerrainKey}' is unavailable.");
        }

        sStorageHopperCube = hopperEntry.CubeType;
        TerrainData.GetCubeByKey(
            RubbishHopperTerrainKey,
            out TerrainDataEntry rubbishHopperEntry,
            out _);
        if (rubbishHopperEntry != null)
        {
            sRubbishHopperCube = rubbishHopperEntry.CubeType;
            sHasRubbishHopper = true;
        }

        sInitialized = true;
    }

    public static bool HasAdjacentHopper(long x, long y, long z)
    {
        WorldScript world = WorldScript.instance;
        if (world == null)
        {
            return false;
        }

        foreach (Vector3Int offset in NeighborOffsets)
        {
            if (TryGetAdjacentHopper(
                    world,
                    x + offset.x,
                    y + offset.y,
                    z + offset.z,
                    out _))
            {
                return true;
            }
        }

        return false;
    }

    public static bool TryFindFirstAdjacentItem(
        long x,
        long y,
        long z,
        out ItemBase item)
    {
        item = null;
        WorldScript world = WorldScript.instance;
        if (world == null)
        {
            return false;
        }

        foreach (Vector3Int offset in NeighborOffsets)
        {
            if (!TryGetAdjacentHopper(
                    world,
                    x + offset.x,
                    y + offset.y,
                    z + offset.z,
                    out StorageHopper hopper))
            {
                continue;
            }

            item = GetFirstInventoryItem(hopper);
            if (item != null)
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryGetAdjacentHopper(
        WorldScript world,
        long x,
        long y,
        long z,
        out StorageHopper hopper)
    {
        hopper = null;
        Segment segment = world.GetSegment(x, y, z);
        if (segment == null || !segment.IsSegmentInAGoodState())
        {
            return false;
        }

        if (!sInitialized)
        {
            throw new InvalidOperationException(
                "HopperInventoryLookup.Initialize() must run before checking adjacent cells.");
        }

        ushort cube = segment.GetCube(x, y, z);
        if (cube != sStorageHopperCube
            && (!sHasRubbishHopper || cube != sRubbishHopperCube))
        {
            return false;
        }

        hopper = segment.FetchEntity(eSegmentEntity.StorageHopper, x, y, z) as StorageHopper;
        return hopper != null;
    }

    private static ItemBase GetFirstInventoryItem(StorageHopper hopper)
    {
        ItemBase[] inventory = hopper.maItemInventory;
        if (inventory == null)
        {
            return null;
        }

        for (int i = 0; i < inventory.Length; i++)
        {
            if (inventory[i] != null)
            {
                return inventory[i];
            }
        }

        return null;
    }
}

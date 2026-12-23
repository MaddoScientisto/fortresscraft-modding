using System;

internal static class RubbishHopperFilter
{
    private const string HardenedResinKey = "HardenedResin";
    private const string ScorchedEarthKey = "ScorchedEarth";

    private static ushort sHardenedResinCube;
    private static ushort sScorchedEarthCube;
    private static bool sInitialized;

    public static void Initialize()
    {
        if (sInitialized)
        {
            return;
        }

        TerrainData.GetCubeByKey(HardenedResinKey, out TerrainDataEntry hardenedResin, out _);
        if (hardenedResin == null)
        {
            throw new InvalidOperationException(
                $"Phoenix terrain key '{HardenedResinKey}' is unavailable.");
        }

        TerrainData.GetCubeByKey(ScorchedEarthKey, out TerrainDataEntry scorchedEarth, out _);
        if (scorchedEarth == null)
        {
            throw new InvalidOperationException(
                $"Phoenix terrain key '{ScorchedEarthKey}' is unavailable.");
        }

        sHardenedResinCube = hardenedResin.CubeType;
        sScorchedEarthCube = scorchedEarth.CubeType;
        sInitialized = true;
    }

    public static bool Accepts(ItemBase item)
    {
        return item is ItemCubeStack cubeStack
            && cubeStack.mnAmount > 0
            && IsRubbishCube(cubeStack.mCubeType);
    }

    public static bool IsRubbishCube(ushort cubeType)
    {
        if (!sInitialized)
        {
            throw new InvalidOperationException(
                "RubbishHopperFilter.Initialize() must run before checking item types.");
        }

        TerrainDataEntry[] entries = TerrainData.mEntries;
        if (entries == null || cubeType >= entries.Length)
        {
            return false;
        }

        return cubeType == sHardenedResinCube
            || cubeType == sScorchedEarthCube
            || CubeHelper.IsGarbage(cubeType);
    }
}

using System;
using UnityEngine;

public sealed class RubbishHopperPlugin : FortressCraftMod
{
    private const string RubbishHopperKey = "MaddoScientisto.RubbishHopper";
    private ushort mRubbishHopperCube;

    public override ModRegistrationData Register()
    {
        ModRegistrationData registration = base.Register();
        TerrainData.GetCubeByKey(RubbishHopperKey, out var entry, out _);
        if (entry == null)
        {
            throw new InvalidOperationException(
                $"Terrain key '{RubbishHopperKey}' was not loaded; the rubbish hopper entity handler cannot be registered.");
        }

        RubbishHopperFilter.Initialize();
        mRubbishHopperCube = entry.CubeType;
        registration.RegisterEntityHandler(RubbishHopperKey);
        registration.RegisterEntityUI(RubbishHopperKey, new RubbishHopperWindow());
        Debug.Log(
            $"[Rubbish Hopper] Registered the entity handler and filtered logistics window for '{RubbishHopperKey}'.");
        return registration;
    }

    public override void CreateSegmentEntity(
        ModCreateSegmentEntityParameters parameters,
        ModCreateSegmentEntityResults results)
    {
        if (parameters == null)
        {
            throw new ArgumentNullException(nameof(parameters));
        }

        if (results == null)
        {
            throw new ArgumentNullException(nameof(results));
        }

        if (parameters.Cube != mRubbishHopperCube)
        {
            throw new InvalidOperationException(
                $"The rubbish hopper plugin received unexpected mod cube type {parameters.Cube}.");
        }

        results.Entity = new RubbishHopper(
            parameters.Segment,
            parameters.X,
            parameters.Y,
            parameters.Z,
            parameters.Cube,
            parameters.Flags,
            parameters.Value,
            parameters.LoadFromDisk);
    }
}

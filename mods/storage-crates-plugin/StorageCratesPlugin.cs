using System;
using UnityEngine;

public sealed class StorageCratesPlugin : FortressCraftMod
{
    private const string CrateKey = "MaddoScientisto.StorageCrate";

    public override ModRegistrationData Register()
    {
        ModRegistrationData registration = base.Register();
        TerrainData.GetCubeByKey(CrateKey, out var terrainEntry, out _);
        if (terrainEntry == null)
        {
            throw new InvalidOperationException(
                $"Terrain key '{CrateKey}' was not loaded; the crate entity handler cannot be registered.");
        }

        registration.RegisterEntityHandler(CrateKey);
        StorageCratesQuickTransfer.Install();
        registration.RegisterEntityUI(CrateKey, new StorageCrateWindow());
        Debug.Log(
            $"[Storage Crates] Registered entity handler, {nameof(StorageCrateWindow)} UI, and quick transfer for '{CrateKey}'.");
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

        Debug.Log(
            $"[Storage Crates] Creating crate entity at ({parameters.X}, {parameters.Y}, {parameters.Z}); " +
            $"from disk: {parameters.LoadFromDisk}.");
        results.Entity = new ModStorageCrate(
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

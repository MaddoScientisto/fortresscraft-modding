using System;
using System.Collections.Concurrent;
using UnityEngine;

public sealed class IconSignsPlugin : FortressCraftMod
{
    private const string IconSignKey = "MaddoScientisto.IconSign";
    private const string HopperProjectorKey = "MaddoScientisto.HopperProjector";
    private static readonly ConcurrentQueue<ModHopperProjector> PendingProjectorCleanup =
        new ConcurrentQueue<ModHopperProjector>();

    private IconSignWindow mIconSignWindow;
    private IconSignPickerToolkit mPicker;
    private ModIconSign mPickerSign;
    private ushort mIconSignCube;
    private ushort mHopperProjectorCube;

    public override ModRegistrationData Register()
    {
        ModRegistrationData registration = base.Register();
        TerrainData.GetCubeByKey(IconSignKey, out var signEntry, out _);
        if (signEntry == null)
        {
            throw new InvalidOperationException(
                $"Terrain key '{IconSignKey}' was not loaded; the icon sign entity handler cannot be registered.");
        }

        TerrainData.GetCubeByKey(HopperProjectorKey, out var projectorEntry, out _);
        if (projectorEntry == null)
        {
            throw new InvalidOperationException(
                $"Terrain key '{HopperProjectorKey}' was not loaded; the hopper projector entity handler cannot be registered.");
        }

        HopperInventoryLookup.Initialize();
        mIconSignCube = signEntry.CubeType;
        mHopperProjectorCube = projectorEntry.CubeType;
        registration.RegisterEntityHandler(IconSignKey);
        registration.RegisterEntityHandler(HopperProjectorKey);
        mIconSignWindow = new IconSignWindow(this);
        registration.RegisterEntityUI(IconSignKey, mIconSignWindow);
        Debug.Log(
            $"[Icon Signs] Registered the icon sign and hopper projector entity handlers for " +
            $"'{IconSignKey}' and '{HopperProjectorKey}'.");
        return registration;
    }

    private void Update()
    {
        while (PendingProjectorCleanup.TryDequeue(out ModHopperProjector projector))
        {
            projector.CleanupDeletedVisuals();
        }

        if (mPicker == null)
        {
            return;
        }

        mPicker.Update();
        GenericMachinePanelScript panel = GenericMachinePanelScript.instance;
        if (panel == null
            || panel.currentWindow != mIconSignWindow
            || panel.targetEntity != mPickerSign
            || !panel.gameObject.activeInHierarchy
            || !mPicker.IsAttached)
        {
            ClosePicker(false);
        }
    }

    internal static void ScheduleProjectorCleanup(ModHopperProjector projector)
    {
        PendingProjectorCleanup.Enqueue(projector);
    }

    public bool TryOpenPicker(ModIconSign sign, out string error)
    {
        ClosePicker(false);
        mPickerSign = sign;

        if (!IconSignPickerToolkit.TryCreate(
                sign,
                SelectIcon,
                () => ClosePicker(true),
                out mPicker,
                out error))
        {
            mPickerSign = null;
            return false;
        }

        return true;
    }

    public void ClosePicker(bool closeMachinePanel)
    {
        mPicker?.Dispose();
        mPicker = null;
        mPickerSign = null;

        GenericMachinePanelScript panel = GenericMachinePanelScript.instance;
        if (closeMachinePanel
            && panel != null
            && panel.currentWindow == mIconSignWindow)
        {
            panel.Hide();
        }
    }

    private bool SelectIcon(string iconName)
    {
        if (mPickerSign == null || !mPickerSign.TrySetIcon(iconName))
        {
            return false;
        }

        ClosePicker(true);
        return true;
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

        if (parameters.Cube == mIconSignCube)
        {
            results.Entity = new ModIconSign(
                parameters.Segment,
                parameters.X,
                parameters.Y,
                parameters.Z,
                parameters.Cube,
                parameters.Flags,
                parameters.Value,
                parameters.LoadFromDisk);
            return;
        }

        if (parameters.Cube == mHopperProjectorCube)
        {
            results.Entity = new ModHopperProjector(
                parameters.Segment,
                parameters.X,
                parameters.Y,
                parameters.Z,
                parameters.Cube,
                parameters.Flags,
                parameters.Value,
                parameters.LoadFromDisk);
            return;
        }

        throw new InvalidOperationException(
            $"The icon signs plugin received unexpected mod cube type {parameters.Cube}.");
    }
}

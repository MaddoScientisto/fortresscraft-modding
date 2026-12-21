using System;
using UnityEngine;

public sealed class IconSignsPlugin : FortressCraftMod
{
    private const string IconSignKey = "MaddoScientisto.IconSign";

    private IconSignWindow mIconSignWindow;
    private IconSignPickerToolkit mPicker;
    private ModIconSign mPickerSign;

    public override ModRegistrationData Register()
    {
        ModRegistrationData registration = base.Register();
        TerrainData.GetCubeByKey(IconSignKey, out var terrainEntry, out _);
        if (terrainEntry == null)
        {
            throw new InvalidOperationException(
                $"Terrain key '{IconSignKey}' was not loaded; the icon sign entity handler cannot be registered.");
        }

        registration.RegisterEntityHandler(IconSignKey);
        mIconSignWindow = new IconSignWindow(this);
        registration.RegisterEntityUI(IconSignKey, mIconSignWindow);
        Debug.Log($"[Icon Signs] Registered the entity handler and picker window for '{IconSignKey}'.");
        return registration;
    }

    private void Update()
    {
        if (mPicker == null)
        {
            return;
        }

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

        results.Entity = new ModIconSign(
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

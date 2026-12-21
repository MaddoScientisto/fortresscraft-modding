using UnityEngine;

public sealed class IconSignWindow : BaseMachineWindow
{
    private readonly IconSignsPlugin mPlugin;

    public IconSignWindow(IconSignsPlugin plugin)
    {
        mPlugin = plugin;
    }

    public override void SpawnWindow(SegmentEntity targetEntity)
    {
        manager.ClearWindow();
        if (targetEntity is not ModIconSign sign)
        {
            ShowPickerError(
                $"Cannot open the picker for entity type '{targetEntity?.GetType().Name ?? "null"}'.");
            return;
        }

        if (!mPlugin.TryOpenPicker(sign, out string error))
        {
            Debug.LogError($"[Icon Signs] Cannot open the Toolkit picker: {error}");
            ShowPickerError(error);
        }
    }

    public override void UpdateMachine(SegmentEntity targetEntity)
    {
        if (targetEntity is not ModIconSign)
        {
            mPlugin.ClosePicker(false);
        }
    }

    public override bool ButtonClicked(string buttonName, SegmentEntity targetEntity)
    {
        if (string.Equals(buttonName, "close", System.StringComparison.Ordinal))
        {
            mPlugin.ClosePicker(true);
            return true;
        }

        return false;
    }

    private void ShowPickerError(string message)
    {
        manager.SetTitle("Icon Sign");
        manager.AddBigLabel("picker-error-title", "Icon picker unavailable", Color.red, 10, 0);
        manager.AddLabel(
            GenericMachineManager.LabelType.OneLineFullWidth,
            "picker-error-message",
            message,
            Color.white,
            false,
            10,
            54);
        manager.AddButton("close", "Close", 270, 120);
    }
}

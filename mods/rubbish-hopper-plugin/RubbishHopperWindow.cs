public sealed class RubbishHopperWindow : StorageHopperWindowNew
{
    public override void HandleItemDrag(
        string name,
        ItemBase draggedItem,
        DragAndDropManager.DragRemoveItem dragDelegate,
        SegmentEntity targetEntity)
    {
        if (!RubbishHopperFilter.Accepts(draggedItem))
        {
            return;
        }

        base.HandleItemDrag(name, draggedItem, dragDelegate, targetEntity);
    }
}

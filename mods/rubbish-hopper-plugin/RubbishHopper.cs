using UnityEngine;

public sealed class RubbishHopper : StorageHopper, StorageMachineInterface, ItemConsumerInterface
{
    public const int ItemCapacity = 1000;

    private static readonly Color BrownTint = new Color(0.46f, 0.29f, 0.16f, 1f);

    private MaterialPropertyBlock mColorProperties;
    private bool mBrownTintApplied;
    private bool mTintWaitLogged;

    public RubbishHopper(
        Segment segment,
        long x,
        long y,
        long z,
        ushort cube,
        byte flags,
        ushort value,
        bool fromDisk)
        : base(segment, x, y, z, cube, flags, LOGISTICS_HOPPER, fromDisk)
    {
        mnMaxStorage = ItemCapacity;
        mnStorageFree = ItemCapacity;
        mnStorageUsed = 0;
        maItemInventory = new ItemBase[ItemCapacity];
    }

    public new bool AddItem(ItemBase item)
    {
        return RubbishHopperFilter.Accepts(item) && base.AddItem(item);
    }

    public new int StoreItem(ItemBase item)
    {
        return RubbishHopperFilter.Accepts(item) ? base.StoreItem(item) : 0;
    }

    public new bool TryDeliverItem(
        StorageUserInterface sourceEntity,
        ItemBase item,
        ushort cubeType,
        ushort cubeValue,
        bool sendImmediateNetworkUpdate)
    {
        return (item != null
                ? RubbishHopperFilter.Accepts(item)
                : RubbishHopperFilter.IsRubbishCube(cubeType))
            && base.TryDeliverItem(
                sourceEntity,
                item,
                cubeType,
                cubeValue,
                sendImmediateNetworkUpdate);
    }

    public new bool TryInsert(
        InventoryInsertionOptions options,
        ref InventoryInsertionResults results)
    {
        bool accepts = options.Item != null
            ? RubbishHopperFilter.Accepts(options.Item)
            : RubbishHopperFilter.IsRubbishCube(options.Cube);
        return accepts && base.TryInsert(options, ref results);
    }

    public new bool TryInsert(StorageUserInterface sourceEntity, ItemBase item)
    {
        return RubbishHopperFilter.Accepts(item) && base.TryInsert(sourceEntity, item);
    }

    public new bool TryInsert(
        StorageUserInterface sourceEntity,
        ushort cube,
        ushort value,
        int amount)
    {
        return RubbishHopperFilter.IsRubbishCube(cube)
            && base.TryInsert(sourceEntity, cube, value, amount);
    }

    public new int TryPartialInsert(
        StorageUserInterface sourceEntity,
        ref ItemBase item,
        bool alwaysCloneItem,
        bool updateSourceItem)
    {
        return RubbishHopperFilter.Accepts(item)
            ? base.TryPartialInsert(sourceEntity, ref item, alwaysCloneItem, updateSourceItem)
            : 0;
    }

    public new int TryPartialInsert(
        StorageUserInterface sourceEntity,
        ushort cube,
        ushort value,
        int amount)
    {
        return RubbishHopperFilter.IsRubbishCube(cube)
            ? base.TryPartialInsert(sourceEntity, cube, value, amount)
            : 0;
    }

    public override void SpawnGameObject()
    {
        mBrownTintApplied = false;
        mTintWaitLogged = false;
        base.SpawnGameObject();
        mbNeedsUnityUpdate = true;
    }

    public override void DropGameObject()
    {
        mBrownTintApplied = false;
        mTintWaitLogged = false;
        base.DropGameObject();
    }

    public override void UnityUpdate()
    {
        base.UnityUpdate();

        if (mBrownTintApplied || PersistentSettings.mbHeadlessServer)
        {
            return;
        }

        if (mWrapper == null
            || mWrapper.mGameObjectList == null
            || mWrapper.mGameObjectList.Count == 0)
        {
            RequestTintRetry();
            return;
        }

        bool foundRenderer = false;
        bool appliedTint = false;
        mColorProperties ??= new MaterialPropertyBlock();

        foreach (GameObject root in mWrapper.mGameObjectList)
        {
            if (root == null)
            {
                continue;
            }

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null)
                {
                    continue;
                }

                foundRenderer = true;
                bool usesColor = false;
                bool usesBaseColor = false;
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (material == null)
                    {
                        continue;
                    }

                    usesColor |= material.HasProperty("_Color");
                    usesBaseColor |= material.HasProperty("_BaseColor");
                }

                if (!usesColor && !usesBaseColor)
                {
                    continue;
                }

                mColorProperties.Clear();
                renderer.GetPropertyBlock(mColorProperties);
                if (usesColor)
                {
                    mColorProperties.SetColor("_Color", BrownTint);
                }

                if (usesBaseColor)
                {
                    mColorProperties.SetColor("_BaseColor", BrownTint);
                }

                renderer.SetPropertyBlock(mColorProperties);
                appliedTint = true;
            }
        }

        if (appliedTint)
        {
            mBrownTintApplied = true;
            return;
        }

        if (foundRenderer)
        {
            Debug.LogError(
                $"[Rubbish Hopper] The Logistics Hopper model at ({mnX}, {mnY}, {mnZ}) has no color-tintable materials.");
            mBrownTintApplied = true;
            return;
        }

        RequestTintRetry();
    }

    private void RequestTintRetry()
    {
        if (!mTintWaitLogged)
        {
            Debug.Log(
                $"[Rubbish Hopper] Waiting for the Logistics Hopper model at ({mnX}, {mnY}, {mnZ}) before applying its brown tint.");
            mTintWaitLogged = true;
        }

        mbNeedsUnityUpdate = true;
    }
}

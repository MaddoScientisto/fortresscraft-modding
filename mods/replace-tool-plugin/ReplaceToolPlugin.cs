using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public sealed class ReplaceToolPlugin : FortressCraftMod
{
    private const string ToolKey = "MaddoScientisto.ReplaceTool";
    private const string RuntimeObjectName = "MaddoScientisto.ReplaceTool.Runtime";

    public override ModRegistrationData Register()
    {
        ModRegistrationData registration = base.Register();
        int itemId = ItemEntry.GetIDFromKey(ToolKey, true);
        if (itemId < 0)
        {
            throw new InvalidOperationException(
                $"Item key '{ToolKey}' was not loaded; the Replace Tool plugin cannot be registered.");
        }

        ReplaceToolRuntime existingRuntime =
            UnityEngine.Object.FindAnyObjectByType<ReplaceToolRuntime>();
        if (existingRuntime != null)
        {
            throw new InvalidOperationException(
                "A Replace Tool runtime already exists; refusing to register a duplicate.");
        }

        GameObject runtimeObject = new GameObject(RuntimeObjectName);
        UnityEngine.Object.DontDestroyOnLoad(runtimeObject);
        runtimeObject.AddComponent<ReplaceToolRuntime>().Initialize(itemId);
        Debug.Log($"[ReplaceTool] Registered F8 mode for item ID {itemId}.");
        return registration;
    }
}

internal sealed class ReplaceToolRuntime : MonoBehaviour
{
    private const KeyCode ModeKey = KeyCode.F8;
    private const string PickerInputRulesName = "MaddoScientisto.ReplaceTool.Picker";
    private const string GenericPipeKey = "GenericPipe";
    private const float ScannerSwitchTimeoutSeconds = 5f;
    private const float ReplacementTimeoutSeconds = 10f;

    private static readonly int[] AreaSizes = { 1, 3, 5 };
    private static readonly int[] PreviewBoxTriangleIndices =
    {
        4, 5, 6, 4, 6, 7,
        0, 2, 1, 0, 3, 2,
        0, 4, 7, 0, 7, 3,
        1, 2, 6, 1, 6, 5,
        3, 7, 6, 3, 6, 2,
        0, 1, 5, 0, 5, 4
    };
    private static readonly BindingFlags InstanceNonPublic =
        BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly MethodInfo IsBuildActionProtectedByBaseMethod =
        typeof(PlayerBuilder).GetMethod(
            "IsBuildActionProtectedByBase",
            InstanceNonPublic,
            null,
            new[] { typeof(long), typeof(long), typeof(long) },
            null);
    private static readonly MethodInfo TryDigExpectedBlockMethod =
        typeof(PlayerBuilder).GetMethod(
            "TryDigExpectedBlock",
            InstanceNonPublic,
            null,
            new[] { typeof(Segment), typeof(long), typeof(long), typeof(long), typeof(ushort) },
            null);
    private static readonly MethodInfo CheckInventoryResourcesMethod =
        typeof(CraftingManager).GetMethod(
            "CheckInventoryResources",
            BindingFlags.Static | BindingFlags.NonPublic,
            null,
            new[] { typeof(CraftData), typeof(PlayerInventory), typeof(int) },
            null);

    private readonly List<PendingReplacement> mPendingReplacements =
        new List<PendingReplacement>();
    private readonly List<ReplacementTarget> mTargets =
        new List<ReplacementTarget>(25);
    private readonly List<MeshRenderer> mPreviewRenderers =
        new List<MeshRenderer>(25);

    private int mToolItemId = -1;
    private ushort mPasteCubeType;
    private ushort mPasteCubeValue;
    private int mSuppressPrimaryUntilFrame;
    private int mLastLoggedPreviewAreaSizeIndex = -1;
    private int mLastLoggedPreviewTargetCount = -1;
    private float mNextLocalPlayerSearchTime;
    private float mNextPendingUpdateTime;
    private float mNextPreviewUpdateTime;
    private float mScannerSwitchDeadline;
    private LocalPlayerScript mCachedLocalPlayer;
    private LocalPlayerScript mModeLocalPlayer;
    private WeaponSelectScript mModeWeaponSelect;
    private eWeaponType mPreviousWeapon;
    private GameObject mOriginalScanner;
    private GameObject mScannerClone;
    private TextMesh mScannerText;
    private string mLastScannerText;
    private List<ReplaceToolOption> mOptions;
    private ReplaceToolOption mSelectedOption;
    private ReplaceToolPickerToolkit mPicker;
    private GameObject mPreviewRoot;
    private Mesh mPreviewMesh;
    private Material mPreviewMaterial;
    private int mAreaSizeIndex;
    private bool mModeActive;
    private bool mWaitingForScanner;
    private bool mPickerRulesAdded;
    private bool mCatalogWarningLogged;
    private bool mCatalogErrorLogged;
    private bool mMissingScannerLogged;
    private bool mPreviewInitializationFailed;
    private string mLastSourceRejection;

    internal void Initialize(int toolItemId)
    {
        if (toolItemId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(toolItemId));
        }

        if (IsBuildActionProtectedByBaseMethod == null
            || TryDigExpectedBlockMethod == null
            || CheckInventoryResourcesMethod == null)
        {
            throw new MissingMethodException(
                "Phoenix's base-protection, expected-block dig, or multi-cell resource check API is unavailable.");
        }

        if (mToolItemId >= 0)
        {
            throw new InvalidOperationException("The Replace Tool runtime was initialized more than once.");
        }

        mToolItemId = toolItemId;
    }

    private void Update()
    {
        if (mToolItemId < 0)
        {
            return;
        }

        CompletePendingReplacements();

        if (!CanReadGameplayInput())
        {
            return;
        }

        LocalPlayerScript localPlayer = GetLocalPlayer();
        if (localPlayer == null
            || localPlayer.mPlayer == null
            || localPlayer.mPlayer.mInventory == null
            || localPlayer.mWeaponSelectScript == null)
        {
            return;
        }

        if (mModeActive
            && (mModeLocalPlayer != localPlayer
                || mModeWeaponSelect != localPlayer.mWeaponSelectScript))
        {
            ExitToolMode(false);
        }

        bool ownsTool = localPlayer.mPlayer.mInventory.GetItemCount(mToolItemId) > 0;
        if (Input.GetKeyDown(ModeKey))
        {
            if (mModeActive)
            {
                ExitToolMode(true);
            }
            else if (ownsTool)
            {
                EnterToolMode(localPlayer);
            }
            else
            {
                Debug.Log("[ReplaceTool] Keep the Replace Tool in your inventory before pressing F8.");
            }
        }

        if (!mModeActive)
        {
            return;
        }

        if (!ownsTool)
        {
            Debug.Log("[ReplaceTool] The tool left the inventory; leaving Replace Tool mode.");
            ExitToolMode(true);
            return;
        }

        UpdateActiveMode(localPlayer);
    }

    private void OnDestroy()
    {
        if (mModeActive || mWaitingForScanner)
        {
            ExitToolMode(true);
        }
        else
        {
            ClosePicker();
        }

        if (mScannerClone != null)
        {
            Destroy(mScannerClone);
            mScannerClone = null;
        }

        if (mPreviewRoot != null)
        {
            Destroy(mPreviewRoot);
            mPreviewRoot = null;
        }

        if (mPreviewMesh != null)
        {
            Destroy(mPreviewMesh);
            mPreviewMesh = null;
        }

        if (mPreviewMaterial != null)
        {
            Destroy(mPreviewMaterial);
            mPreviewMaterial = null;
        }
    }

    private bool CanReadGameplayInput()
    {
        if (UIManager.GamePaused
            || UIManager.mbEditingTextField
            || global::Console.IsOpen)
        {
            return false;
        }

        if (mPicker != null)
        {
            return true;
        }

        return !UIManager.CursorShown && PhoenixInput.GameplayInputAllowed;
    }

    private LocalPlayerScript GetLocalPlayer()
    {
        if (mCachedLocalPlayer != null
            && mCachedLocalPlayer.mPlayer != null
            && mCachedLocalPlayer.mPlayer.mbIsLocalPlayer)
        {
            return mCachedLocalPlayer;
        }

        if (Time.unscaledTime < mNextLocalPlayerSearchTime)
        {
            return null;
        }

        mNextLocalPlayerSearchTime = Time.unscaledTime + 1f;
        LocalPlayerScript[] players = UnityEngine.Object.FindObjectsByType<LocalPlayerScript>(
            FindObjectsSortMode.None);
        for (int i = 0; i < players.Length; i++)
        {
            LocalPlayerScript player = players[i];
            if (player != null
                && player.mPlayer != null
                && player.mPlayer.mbIsLocalPlayer)
            {
                mCachedLocalPlayer = player;
                return player;
            }
        }

        mCachedLocalPlayer = null;
        return null;
    }

    private void EnterToolMode(LocalPlayerScript localPlayer)
    {
        if (localPlayer == null || localPlayer.mWeaponSelectScript == null)
        {
            Debug.LogError("[ReplaceTool] The local weapon selector is unavailable.");
            return;
        }

        if (!EnsureCatalog(localPlayer.mPlayer))
        {
            Debug.LogError("[ReplaceTool] Cannot enter mode because the cosmetic catalog is unavailable.");
            return;
        }

        mModeLocalPlayer = localPlayer;
        mModeWeaponSelect = localPlayer.mWeaponSelectScript;
        mPreviousWeapon = WeaponSelectScript.meActiveWeapon;
        mModeActive = true;
        mAreaSizeIndex = 0;
        mNextPreviewUpdateTime = 0f;
        mLastLoggedPreviewAreaSizeIndex = -1;
        mLastLoggedPreviewTargetCount = -1;
        mLastSourceRejection = null;
        mWaitingForScanner = mPreviousWeapon != eWeaponType.eHandheldScanner;

        if (mWaitingForScanner)
        {
            mScannerSwitchDeadline = Time.unscaledTime + ScannerSwitchTimeoutSeconds;
            WeaponSelectScript.SetNextWeapon(eWeaponType.eHandheldScanner);
            Debug.Log("[ReplaceTool] Switching to the handheld scanner. Press F8 again to leave mode.");
        }
        else
        {
            ActivateScannerClone();
        }
    }

    private void UpdateActiveMode(LocalPlayerScript localPlayer)
    {
        if (WeaponSelectScript.meActiveWeapon != eWeaponType.eHandheldScanner)
        {
            if (mWaitingForScanner
                && WeaponSelectScript.meActiveWeapon == mPreviousWeapon)
            {
                if (Time.unscaledTime >= mScannerSwitchDeadline)
                {
                    Debug.LogError("[ReplaceTool] Phoenix did not switch to the handheld scanner after F8.");
                    ExitToolMode(true);
                }

                return;
            }

            ExitToolMode(false);
            return;
        }

        mWaitingForScanner = false;
        if (!EnsureScannerClone(localPlayer.mWeaponSelectScript))
        {
            ExitToolMode(true);
            return;
        }

        if (mPicker != null && !mPicker.IsAttached)
        {
            Debug.LogWarning("[ReplaceTool] The picker overlay detached; closing it.");
            ClosePicker();
        }

        if (mPicker != null)
        {
            HandlePickerInput();
        }
        else
        {
            HandleToolInput(localPlayer);
        }

        UpdateScannerText();
        UpdateReplacementPreview(localPlayer);
    }

    private bool EnsureCatalog(Player player)
    {
        if (mOptions != null && mOptions.Count > 0)
        {
            return true;
        }

        if (!ReplaceToolCatalog.TryBuild(
                player,
                out List<ReplaceToolOption> options,
                out string warning,
                out string error))
        {
            if (!mCatalogErrorLogged)
            {
                Debug.LogError($"[ReplaceTool] {error}");
                mCatalogErrorLogged = true;
            }

            if (!string.IsNullOrWhiteSpace(warning) && !mCatalogWarningLogged)
            {
                Debug.LogWarning($"[ReplaceTool] {warning}");
                mCatalogWarningLogged = true;
            }

            return false;
        }

        TerrainDataEntry pasteEntry =
            FindTerrainEntry(ReplaceToolCatalog.ConstructionPasteKey);
        if (pasteEntry == null || pasteEntry.CubeType == 0)
        {
            if (!mCatalogErrorLogged)
            {
                Debug.LogError(
                    "[ReplaceTool] Phoenix's Construction Paste terrain entry is unavailable; "
                    + "the cosmetic catalog cannot be initialized.");
                mCatalogErrorLogged = true;
            }

            return false;
        }

        mOptions = options;
        mPasteCubeType = pasteEntry.CubeType;
        mPasteCubeValue = TerrainData.GetDefaultValue(mPasteCubeType);
        if (mSelectedOption == null)
        {
            mSelectedOption = mOptions[0];
        }

        if (!string.IsNullOrWhiteSpace(warning) && !mCatalogWarningLogged)
        {
            Debug.LogWarning($"[ReplaceTool] {warning}");
            mCatalogWarningLogged = true;
        }

        return true;
    }

    private void HandleToolInput(LocalPlayerScript localPlayer)
    {
        float scrollDelta = Input.mouseScrollDelta.y;
        if (scrollDelta > 0f)
        {
            CycleAreaSize(1);
        }
        else if (scrollDelta < 0f)
        {
            CycleAreaSize(-1);
        }

        if (PhoenixInput.GetButtonDown("Pick"))
        {
            CycleAreaSize(1);
        }

        if (PhoenixInput.GetButtonDown("SecondaryTool"))
        {
            OpenPicker();
        }

        if (Time.frameCount >= mSuppressPrimaryUntilFrame
            && PhoenixInput.GetButtonDown("PrimaryTool"))
        {
            ReplaceArea(localPlayer);
        }
    }

    private void CycleAreaSize(int offset)
    {
        mAreaSizeIndex = (mAreaSizeIndex + offset + AreaSizes.Length) % AreaSizes.Length;
        int areaSize = AreaSizes[mAreaSizeIndex];
        Debug.Log($"[ReplaceTool] Area size set to {areaSize}x{areaSize}.");
    }

    private void LogSourceRejection(string message)
    {
        if (string.Equals(mLastSourceRejection, message, StringComparison.Ordinal))
        {
            return;
        }

        mLastSourceRejection = message;
        Debug.Log($"[ReplaceTool] {message}");
    }

    private void HandlePickerInput()
    {
        if (PhoenixInput.GetButtonDown("SecondaryTool"))
        {
            ClosePicker();
            return;
        }

        if (PhoenixInput.GetButtonDown("Pick"))
        {
            mPicker.MoveSelection(1);
        }

        if (PhoenixInput.GetButtonDown("PrimaryTool"))
        {
            mPicker.SelectCurrent();
        }
    }

    private void OpenPicker()
    {
        if (mOptions == null || mOptions.Count == 0)
        {
            Debug.LogError("[ReplaceTool] The cosmetic catalog is empty; cannot open the picker.");
            return;
        }

        HideReplacementPreview();
        if (!ReplaceToolPickerToolkit.TryCreate(
                mOptions,
                mSelectedOption,
                OnPickerSelection,
                ClosePicker,
                out ReplaceToolPickerToolkit picker,
                out string error))
        {
            Debug.LogError($"[ReplaceTool] Cannot open the cosmetic picker: {error}");
            return;
        }

        mPicker = picker;
        UIManager.AddUIRules(
            PickerInputRulesName,
            UIRules.RestrictMovement
                | UIRules.RestrictLooking
                | UIRules.RestrictBuilding
                | UIRules.RestrictInteracting
                    | UIRules.ShowCursor
                | UIRules.SetUIUpdateRate);
        mPickerRulesAdded = true;
    }

    private void OnPickerSelection(ReplaceToolOption option)
    {
        if (option == null)
        {
            throw new ArgumentNullException(nameof(option));
        }

        mSelectedOption = option;
        mSuppressPrimaryUntilFrame = Time.frameCount + 1;
        ClosePicker();
        Debug.Log($"[ReplaceTool] Selected {option.Name} ({option.PasteCost} Construction Paste per block).");
    }

    private void ClosePicker()
    {
        if (mPicker != null)
        {
            mPicker.Dispose();
            mPicker = null;
        }

        if (mPickerRulesAdded)
        {
            UIManager.RemoveUIRules(PickerInputRulesName);
            mPickerRulesAdded = false;
        }
    }

    private void UpdateScannerText()
    {
        if (mScannerText == null)
        {
            return;
        }

        string pickerInstructions = mPicker == null
            ? "RIGHT: cosmetics"
            : "CLICK: choose   RIGHT/Esc: close";
        int areaSize = AreaSizes[mAreaSizeIndex];
        int pasteCount = mModeLocalPlayer.mPlayer.mInventory.GetCubeTypeCountValue(
            mPasteCubeType,
            mPasteCubeValue);
        string text =
            $"REPLACE TOOL\n<color=#72E879>{areaSize}x{areaSize}</color>  |  "
            + $"<color=#72E879>{mSelectedOption.Name}</color>\n"
            + $"PASTE: <color=#FFC857>{pasteCount}</color>\n"
            + $"LEFT: replace   WHEEL/PICK: area\n{pickerInstructions}\nF8: exit";
        if (text != mLastScannerText)
        {
            mScannerText.text = text;
            mLastScannerText = text;
        }
    }

    private bool EnsureScannerClone(WeaponSelectScript weaponSelect)
    {
        if (weaponSelect == null || weaponSelect.HandheldScanner == null)
        {
            LogMissingScannerOnce("Phoenix's HandheldScanner object is unavailable.");
            return false;
        }

        if (mOriginalScanner != weaponSelect.HandheldScanner)
        {
            if (mScannerClone != null)
            {
                Destroy(mScannerClone);
            }

            mOriginalScanner = weaponSelect.HandheldScanner;
            mScannerClone = null;
            mScannerText = null;
        }

        if (mScannerClone == null)
        {
            GameObject parent = mOriginalScanner.transform.parent != null
                ? mOriginalScanner.transform.parent.gameObject
                : null;
            mScannerClone = Instantiate(mOriginalScanner, parent != null ? parent.transform : null);
            mScannerClone.name = "MaddoScientisto.ReplaceTool.ScannerClone";
            Transform[] children = mScannerClone.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                Behaviour[] behaviours = children[i].GetComponents<Behaviour>();
                for (int behaviourIndex = 0; behaviourIndex < behaviours.Length; behaviourIndex++)
                {
                    behaviours[behaviourIndex].enabled = false;
                }

                Collider[] colliders = children[i].GetComponents<Collider>();
                for (int colliderIndex = 0; colliderIndex < colliders.Length; colliderIndex++)
                {
                    colliders[colliderIndex].enabled = false;
                }
            }

            mScannerClone.transform.localPosition = mOriginalScanner.transform.localPosition;
            mScannerClone.transform.localRotation = mOriginalScanner.transform.localRotation;
            mScannerClone.transform.localScale = mOriginalScanner.transform.localScale;
            mScannerClone.SetActive(true);
            if (!TryCreateScannerText())
            {
                Destroy(mScannerClone);
                mScannerClone = null;
                return false;
            }
        }

        if (mOriginalScanner.activeSelf)
        {
            mOriginalScanner.SetActive(false);
        }

        if (!mScannerClone.activeSelf)
        {
            mScannerClone.SetActive(true);
        }

        return true;
    }

    private bool TryCreateScannerText()
    {
        Transform[] children = mScannerClone.GetComponentsInChildren<Transform>(true);
        Transform candidate = null;
        for (int i = 0; i < children.Length; i++)
        {
            string childName = children[i].name;
            if (string.Equals(childName, "Scanner Text", StringComparison.OrdinalIgnoreCase)
                || childName.IndexOf("screen", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                candidate = children[i];
                break;
            }
        }

        if (candidate == null)
        {
            LogMissingScannerOnce("The scanner clone has no 'Scanner Text' child or screen-named child.");
            return false;
        }

        mScannerText = candidate.GetComponent<TextMesh>();
        if (mScannerText == null)
        {
            GameObject textObject = new GameObject("MaddoScientisto.ReplaceTool.ScannerText");
            textObject.transform.SetParent(candidate, false);
            textObject.transform.localPosition = Vector3.zero;
            textObject.transform.localRotation = Quaternion.identity;
            textObject.transform.localScale = Vector3.one;
            mScannerText = textObject.AddComponent<TextMesh>();
            mScannerText.anchor = TextAnchor.MiddleCenter;
            mScannerText.alignment = TextAlignment.Center;
            mScannerText.fontSize = 40;
            mScannerText.characterSize = 0.025f;
            Font font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (font == null)
            {
                Debug.LogError("[ReplaceTool] Unity's built-in Arial font is unavailable for the scanner display.");
                return false;
            }

            mScannerText.font = font;
            MeshRenderer textRenderer = textObject.GetComponent<MeshRenderer>();
            textRenderer.sharedMaterial = font.material;
        }

        mScannerText.richText = true;
        mLastScannerText = null;
        return true;
    }

    private void ActivateScannerClone()
    {
        if (!EnsureScannerClone(mModeWeaponSelect))
        {
            ExitToolMode(true);
        }
    }

    private void ExitToolMode(bool restoreNativeWeapon)
    {
        ClosePicker();
        HideReplacementPreview();

        bool scannerIsActive =
            WeaponSelectScript.meActiveWeapon == eWeaponType.eHandheldScanner;
        bool scannerSwitchWasPending = mWaitingForScanner
            && mModeWeaponSelect != null
            && WeaponSelectScript.meActiveWeapon == mPreviousWeapon;

        if (mScannerClone != null && mScannerClone.activeSelf)
        {
            mScannerClone.SetActive(false);
        }

        if (mOriginalScanner != null
            && mPreviousWeapon == eWeaponType.eHandheldScanner
            && scannerIsActive
            && !mOriginalScanner.activeSelf)
        {
            mOriginalScanner.SetActive(true);
        }

        if (restoreNativeWeapon
            && mModeWeaponSelect != null
            && (scannerIsActive || scannerSwitchWasPending)
            && mPreviousWeapon != eWeaponType.eHandheldScanner)
        {
            WeaponSelectScript.SetNextWeapon(mPreviousWeapon);
        }

        mModeActive = false;
        mWaitingForScanner = false;
        mModeLocalPlayer = null;
        mModeWeaponSelect = null;
        mOriginalScanner = null;
        mScannerText = null;
        mLastScannerText = null;
        Debug.Log("[ReplaceTool] Replace Tool mode ended.");
    }

    private void ReplaceArea(LocalPlayerScript localPlayer)
    {
        if (mSelectedOption == null)
        {
            Debug.LogError("[ReplaceTool] No replacement cosmetic is selected.");
            return;
        }

        PlayerBlockPicker picker = localPlayer.mPlayerBlockPicker;
        PlayerBuilder builder = localPlayer.mBuilder;
        Player player = localPlayer.mPlayer;
        BuildPermissionScript permissions = BuildPermissionScript.instance;
        if (picker == null
            || builder == null
            || player == null
            || player.mInventory == null
            || permissions == null)
        {
            Debug.LogError(
                "[ReplaceTool] The player's picker, builder, inventory, or build-permission service is unavailable.");
            return;
        }

        WorldScript world = WorldScript.instance;
        if (world == null)
        {
            Debug.LogError("[ReplaceTool] The loaded world is unavailable.");
            return;
        }

        long centerX = picker.selectBlockX;
        long centerY = picker.selectBlockY;
        long centerZ = picker.selectBlockZ;
        ushort sourceType = picker.selectBlockType;
        ushort sourceValue = picker.selectBlockValue;
        if (sourceType == 0)
        {
            LogSourceRejection("Aim at a terrain block, not empty space.");
            return;
        }

        if (picker.selectedEntity != null)
        {
            LogSourceRejection("The selected target is an entity, not terrain.");
            return;
        }

        if (!IsEligibleSource(sourceType))
        {
            LogSourceRejection(
                $"Block {sourceType}:{sourceValue} is entity-backed, a resource, or a machine.");
            return;
        }

        if (!permissions.CanIDelete(sourceType, sourceValue))
        {
            LogSourceRejection(
                $"Phoenix's Build Gun deletion rules reject block {sourceType}:{sourceValue}.");
            return;
        }

        mLastSourceRejection = null;
        if (sourceType == mSelectedOption.CubeType
            && sourceValue == mSelectedOption.CubeValue)
        {
            Debug.Log("[ReplaceTool] The selected block already matches the target.");
            return;
        }

        if (!permissions.CanIBuild(
                mSelectedOption.CubeType,
                mSelectedOption.CubeValue,
                false))
        {
            Debug.Log("[ReplaceTool] Phoenix does not permit building the selected cosmetic here.");
            return;
        }

        int areaSize = AreaSizes[mAreaSizeIndex];
        int normalAxis = -1;
        if (areaSize > 1 && !TryGetFaceNormalAxis(picker, out normalAxis))
        {
            Debug.Log("[ReplaceTool] The hit face is unavailable; aim at a block face before using an area mode.");
            return;
        }

        Segment centerSegment = world.GetSegment(centerX, centerY, centerZ)
            ?? picker.selectBlockSegment;
        if (centerSegment == null
            || !centerSegment.IsSegmentInAGoodState()
            || IsBuildActionProtected(builder, centerX, centerY, centerZ))
        {
            Debug.Log("[ReplaceTool] The center target is unavailable or base-protected.");
            return;
        }

        List<ReplacementTarget> targets = CollectTargets(
            world,
            builder,
            centerX,
            centerY,
            centerZ,
            sourceType,
            sourceValue,
            areaSize,
            normalAxis,
            centerSegment,
            mTargets);
        if (targets.Count == 0)
        {
            Debug.Log("[ReplaceTool] No matching eligible blocks were found in this area.");
            return;
        }

        if (!CanAffordBatch(mSelectedOption.Recipe, player.mInventory, targets.Count))
        {
            Debug.Log(
                $"[ReplaceTool] Need {mSelectedOption.PasteCost * targets.Count} Construction Paste "
                + $"to replace {targets.Count} block(s); no changes were made.");
            return;
        }

        int replaced = 0;
        int noLongerMatching = 0;
        foreach (ReplacementTarget target in targets)
        {
            if (target.Segment == null
                || !target.Segment.IsSegmentInAGoodState()
                || target.Segment.GetCube(target.X, target.Y, target.Z) != sourceType
                || target.Segment.GetCubeValue(target.X, target.Y, target.Z) != sourceValue
                || IsBuildActionProtected(builder, target.X, target.Y, target.Z))
            {
                noLongerMatching++;
                continue;
            }

            if (!TryDigExpectedBlock(
                    builder,
                    target.Segment,
                    target.X,
                    target.Y,
                    target.Z,
                    sourceType))
            {
                noLongerMatching++;
                continue;
            }

            if (!CraftingManager.AttemptToCraft(mSelectedOption.Recipe))
            {
                builder.BuildImmediate(
                    target.X,
                    target.Y,
                    target.Z,
                    sourceType,
                    sourceValue);
                Debug.LogError(
                    "[ReplaceTool] Paste charging failed after a target was dug; "
                    + "the original block restoration was queued.");
                break;
            }

            builder.BuildImmediate(
                target.X,
                target.Y,
                target.Z,
                mSelectedOption.CubeType,
                mSelectedOption.CubeValue);
            mPendingReplacements.Add(new PendingReplacement(
                target.Segment,
                target.X,
                target.Y,
                target.Z,
                sourceType,
                sourceValue,
                mSelectedOption.CubeType,
                mSelectedOption.CubeValue,
                player.mInventory,
                Time.unscaledTime + ReplacementTimeoutSeconds));
            replaced++;
        }

        if (replaced > 0)
        {
            Debug.Log(
                $"[ReplaceTool] Queued {replaced} replacement(s); skipped {noLongerMatching} changed or protected target(s).");
        }
        else if (noLongerMatching > 0)
        {
            Debug.Log("[ReplaceTool] All candidate blocks changed or became protected before replacement.");
        }
    }

    private void UpdateReplacementPreview(LocalPlayerScript localPlayer)
    {
        if (!mModeActive || mPicker != null)
        {
            HideReplacementPreview();
            return;
        }

        if (Time.unscaledTime < mNextPreviewUpdateTime)
        {
            return;
        }

        mNextPreviewUpdateTime = Time.unscaledTime + 0.1f;
        if (!TryCollectPreviewTargets(localPlayer, out WorldScript world))
        {
            mLastLoggedPreviewAreaSizeIndex = -1;
            mLastLoggedPreviewTargetCount = -1;
            HideReplacementPreview();
            return;
        }

        if (mLastLoggedPreviewAreaSizeIndex != mAreaSizeIndex
            || mLastLoggedPreviewTargetCount != mTargets.Count)
        {
            int areaSize = AreaSizes[mAreaSizeIndex];
            Debug.Log(
                $"[ReplaceTool] {areaSize}x{areaSize} preview contains "
                + $"{mTargets.Count} exact-match target(s).");
            mLastLoggedPreviewAreaSizeIndex = mAreaSizeIndex;
            mLastLoggedPreviewTargetCount = mTargets.Count;
        }

        if (!EnsureReplacementPreview())
        {
            HideReplacementPreview();
            return;
        }

        for (int i = 0; i < mPreviewRenderers.Count; i++)
        {
            MeshRenderer renderer = mPreviewRenderers[i];
            bool hasTarget = i < mTargets.Count;
            if (renderer.gameObject.activeSelf != hasTarget)
            {
                renderer.gameObject.SetActive(hasTarget);
            }

            if (hasTarget)
            {
                ReplacementTarget target = mTargets[i];
                renderer.transform.position =
                    world.mPlayerFrustrum.GetCoordsToUnity(target.X, target.Y, target.Z)
                    + Vector3.one * 0.5f;
            }
        }

        if (!mPreviewRoot.activeSelf)
        {
            mPreviewRoot.SetActive(true);
        }
    }

    private bool TryCollectPreviewTargets(
        LocalPlayerScript localPlayer,
        out WorldScript world)
    {
        world = null;
        if (localPlayer == null
            || mSelectedOption == null
            || localPlayer.mPlayerBlockPicker == null
            || localPlayer.mBuilder == null
            || localPlayer.mPlayer == null
            || localPlayer.mPlayer.mInventory == null)
        {
            return false;
        }

        BuildPermissionScript permissions = BuildPermissionScript.instance;
        world = WorldScript.instance;
        PlayerBlockPicker picker = localPlayer.mPlayerBlockPicker;
        PlayerBuilder builder = localPlayer.mBuilder;
        if (permissions == null
            || world == null
            || world.mPlayerFrustrum == null)
        {
            return false;
        }

        long centerX = picker.selectBlockX;
        long centerY = picker.selectBlockY;
        long centerZ = picker.selectBlockZ;
        ushort sourceType = picker.selectBlockType;
        ushort sourceValue = picker.selectBlockValue;
        if (sourceType == 0
            || picker.selectedEntity != null
            || !IsEligibleSource(sourceType)
            || !permissions.CanIDelete(sourceType, sourceValue)
            || (sourceType == mSelectedOption.CubeType
                && sourceValue == mSelectedOption.CubeValue)
            || !permissions.CanIBuild(
                mSelectedOption.CubeType,
                mSelectedOption.CubeValue,
                false))
        {
            return false;
        }

        int areaSize = AreaSizes[mAreaSizeIndex];
        int normalAxis = -1;
        if (areaSize > 1 && !TryGetFaceNormalAxis(picker, out normalAxis))
        {
            return false;
        }

        Segment centerSegment = world.GetSegment(centerX, centerY, centerZ)
            ?? picker.selectBlockSegment;
        if (centerSegment == null
            || !centerSegment.IsSegmentInAGoodState()
            || IsBuildActionProtected(builder, centerX, centerY, centerZ))
        {
            return false;
        }

        CollectTargets(
            world,
            builder,
            centerX,
            centerY,
            centerZ,
            sourceType,
            sourceValue,
            areaSize,
            normalAxis,
            centerSegment,
            mTargets);
        return mTargets.Count > 0;
    }

    private bool EnsureReplacementPreview()
    {
        if (mPreviewInitializationFailed)
        {
            return false;
        }

        if (mPreviewRoot != null)
        {
            return true;
        }

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            shader = Shader.Find("Unlit/Transparent");
        }

        if (shader == null)
        {
            mPreviewInitializationFailed = true;
            Debug.LogError(
                "[ReplaceTool] Neither the Sprites/Default nor Unlit/Transparent shader is available for the area preview.");
            return false;
        }

        mPreviewMesh = CreatePreviewCubeMesh();
        mPreviewMaterial = new Material(shader)
        {
            name = "MaddoScientisto.ReplaceTool.PreviewMaterial",
            mainTexture = Texture2D.whiteTexture,
            color = new Color(0.12f, 0.82f, 1f, 0.88f),
            renderQueue = 3000
        };
        mPreviewRoot = new GameObject("MaddoScientisto.ReplaceTool.AreaPreview");
        mPreviewRoot.transform.SetParent(transform, false);

        for (int i = 0; i < 25; i++)
        {
            var cell = new GameObject($"MaddoScientisto.ReplaceTool.PreviewCell{i}");
            cell.transform.SetParent(mPreviewRoot.transform, false);
            cell.AddComponent<MeshFilter>().sharedMesh = mPreviewMesh;
            MeshRenderer renderer = cell.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mPreviewMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.allowOcclusionWhenDynamic = false;
            mPreviewRenderers.Add(renderer);
            cell.SetActive(false);
        }

        mPreviewRoot.SetActive(false);
        return true;
    }

    private static Mesh CreatePreviewCubeMesh()
    {
        var vertices = new List<Vector3>(96);
        var triangles = new List<int>(432);
        const float edgeOffset = 0.51f;
        const float edgeThickness = 0.035f;
        for (int firstSign = -1; firstSign <= 1; firstSign += 2)
        {
            for (int secondSign = -1; secondSign <= 1; secondSign += 2)
            {
                AddPreviewBox(
                    vertices,
                    triangles,
                    new Vector3(0f, firstSign * edgeOffset, secondSign * edgeOffset),
                    new Vector3(1.02f, edgeThickness, edgeThickness));
                AddPreviewBox(
                    vertices,
                    triangles,
                    new Vector3(firstSign * edgeOffset, 0f, secondSign * edgeOffset),
                    new Vector3(edgeThickness, 1.02f, edgeThickness));
                AddPreviewBox(
                    vertices,
                    triangles,
                    new Vector3(firstSign * edgeOffset, secondSign * edgeOffset, 0f),
                    new Vector3(edgeThickness, edgeThickness, 1.02f));
            }
        }

        var mesh = new Mesh
        {
            name = "MaddoScientisto.ReplaceTool.PreviewCube",
            vertices = vertices.ToArray(),
            triangles = triangles.ToArray()
        };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void AddPreviewBox(
        List<Vector3> vertices,
        List<int> triangles,
        Vector3 center,
        Vector3 size)
    {
        Vector3 halfSize = size * 0.5f;
        int vertexOffset = vertices.Count;
        vertices.Add(center + new Vector3(-halfSize.x, -halfSize.y, -halfSize.z));
        vertices.Add(center + new Vector3(halfSize.x, -halfSize.y, -halfSize.z));
        vertices.Add(center + new Vector3(halfSize.x, halfSize.y, -halfSize.z));
        vertices.Add(center + new Vector3(-halfSize.x, halfSize.y, -halfSize.z));
        vertices.Add(center + new Vector3(-halfSize.x, -halfSize.y, halfSize.z));
        vertices.Add(center + new Vector3(halfSize.x, -halfSize.y, halfSize.z));
        vertices.Add(center + new Vector3(halfSize.x, halfSize.y, halfSize.z));
        vertices.Add(center + new Vector3(-halfSize.x, halfSize.y, halfSize.z));

        for (int i = 0; i < PreviewBoxTriangleIndices.Length; i++)
        {
            triangles.Add(vertexOffset + PreviewBoxTriangleIndices[i]);
        }
    }

    private void HideReplacementPreview()
    {
        if (mPreviewRoot != null && mPreviewRoot.activeSelf)
        {
            mPreviewRoot.SetActive(false);
        }
    }

    private static List<ReplacementTarget> CollectTargets(
        WorldScript world,
        PlayerBuilder builder,
        long centerX,
        long centerY,
        long centerZ,
        ushort sourceType,
        ushort sourceValue,
        int areaSize,
        int normalAxis,
        Segment centerSegment,
        List<ReplacementTarget> targets)
    {
        targets.Clear();
        int halfSize = areaSize / 2;
        for (int u = -halfSize; u <= halfSize; u++)
        {
            for (int v = -halfSize; v <= halfSize; v++)
            {
                long x = centerX;
                long y = centerY;
                long z = centerZ;
                if (areaSize > 1)
                {
                    if (normalAxis == 0)
                    {
                        y += u;
                        z += v;
                    }
                    else if (normalAxis == 1)
                    {
                        x += u;
                        z += v;
                    }
                    else
                    {
                        x += u;
                        y += v;
                    }
                }

                Segment segment = x == centerX && y == centerY && z == centerZ
                    ? centerSegment
                    : world.GetSegment(x, y, z);
                if (segment == null || !segment.IsSegmentInAGoodState())
                {
                    continue;
                }

                if (segment.GetCube(x, y, z) != sourceType
                    || segment.GetCubeValue(x, y, z) != sourceValue
                    || IsBuildActionProtected(builder, x, y, z))
                {
                    continue;
                }

                targets.Add(new ReplacementTarget(x, y, z, segment));
            }
        }

        bool centerIncluded = targets.Exists(
            target => target.X == centerX && target.Y == centerY && target.Z == centerZ);
        if (!centerIncluded)
        {
            targets.Clear();
        }

        return targets;
    }

    private static bool IsEligibleSource(ushort cubeType)
    {
        return !TerrainData.hasEntity(cubeType)
            && !BuildPermissionScript.IsResource(cubeType)
            && !CubeHelper.IsMultiBlockMachine(cubeType);
    }

    private static bool TryGetFaceNormalAxis(PlayerBlockPicker picker, out int axis)
    {
        long xDelta = picker.selectFaceX - picker.selectBlockX;
        long yDelta = picker.selectFaceY - picker.selectBlockY;
        long zDelta = picker.selectFaceZ - picker.selectBlockZ;
        if ((xDelta == 1 || xDelta == -1) && yDelta == 0 && zDelta == 0)
        {
            axis = 0;
            return true;
        }

        if (xDelta == 0 && (yDelta == 1 || yDelta == -1) && zDelta == 0)
        {
            axis = 1;
            return true;
        }

        if (xDelta == 0 && yDelta == 0 && (zDelta == 1 || zDelta == -1))
        {
            axis = 2;
            return true;
        }

        axis = -1;
        return false;
    }

    private void CompletePendingReplacements()
    {
        if (mPendingReplacements.Count == 0
            || Time.unscaledTime < mNextPendingUpdateTime)
        {
            return;
        }

        mNextPendingUpdateTime = Time.unscaledTime + 0.2f;
        for (int i = mPendingReplacements.Count - 1; i >= 0; i--)
        {
            PendingReplacement pending = mPendingReplacements[i];
            if (pending.Segment == null || !pending.Segment.IsSegmentInAGoodState())
            {
                if (Time.unscaledTime >= pending.Deadline)
                {
                    Debug.LogError(
                        $"[ReplaceTool] Replacement at {pending.X},{pending.Y},{pending.Z} "
                        + "could not be confirmed; its Phoenix break yield was not delivered.");
                    mPendingReplacements.RemoveAt(i);
                }

                continue;
            }

            ushort currentType = pending.Segment.GetCube(pending.X, pending.Y, pending.Z);
            ushort currentValue = pending.Segment.GetCubeValue(pending.X, pending.Y, pending.Z);
            if (currentType == pending.DestinationType
                && currentValue == pending.DestinationValue)
            {
                ReturnBreakYield(pending);
                mPendingReplacements.RemoveAt(i);
                continue;
            }

            if (Time.unscaledTime >= pending.Deadline)
            {
                Debug.LogError(
                    $"[ReplaceTool] Replacement at {pending.X},{pending.Y},{pending.Z} "
                    + $"was not confirmed (observed {currentType}:{currentValue}); "
                    + "its Phoenix break yield was not delivered.");
                mPendingReplacements.RemoveAt(i);
            }
        }
    }

    private static void ReturnBreakYield(PendingReplacement pending)
    {
        if (!BuildPermissionScript.ShouldDropBlock(pending.SourceType))
        {
            return;
        }

        ItemBase breakYield = TerrainData.GetCubeDropType(
            pending.SourceType,
            pending.SourceValue);
        int breakYieldAmount = breakYield == null
            ? 0
            : ItemBaseUtil.GetAmount(breakYield);
        if (breakYieldAmount <= 0)
        {
            TerrainDataEntry sourceEntry = FindTerrainEntry(pending.SourceType);
            if (sourceEntry != null
                && sourceEntry.Category == MaterialCategories.Decoration)
            {
                TerrainDataEntry pasteEntry =
                    FindTerrainEntry(ReplaceToolCatalog.ConstructionPasteKey);
                if (pasteEntry == null || pasteEntry.CubeType == 0)
                {
                    Debug.LogError(
                        "[ReplaceTool] Phoenix's decoration break rule requires Construction Paste, "
                        + "but its terrain entry could not be resolved.");
                    return;
                }

                breakYield = new ItemCubeStack(
                    pasteEntry.CubeType,
                    TerrainData.GetDefaultValue(pasteEntry.CubeType),
                    1);
            }
            else if (sourceEntry != null
                && string.Equals(
                    sourceEntry.Key,
                    GenericPipeKey,
                    StringComparison.Ordinal))
            {
                breakYield = new ItemCubeStack(
                    pending.SourceType,
                    (ushort)(pending.SourceValue % 4),
                    1);
            }
            else
            {
                return;
            }

            breakYieldAmount = ItemBaseUtil.GetAmount(breakYield);
        }

        if (breakYieldAmount <= 0)
        {
            Debug.LogError(
                $"[ReplaceTool] Phoenix returned an invalid break yield for "
                + $"terrain {pending.SourceType}:{pending.SourceValue}.");
            return;
        }

        PlayerInventory inventory = pending.Inventory;
        int receiveCapacity = inventory == null
            ? 0
            : inventory.GetReceiveCapacity(breakYield);
        if (inventory != null && receiveCapacity >= breakYieldAmount)
        {
            if (inventory.AddItem(breakYield))
            {
                Debug.Log(
                    $"[ReplaceTool] Returned Phoenix's break yield for "
                    + $"terrain {pending.SourceType}:{pending.SourceValue} to inventory.");
                return;
            }

            Debug.LogError(
                $"[ReplaceTool] Inventory rejected the full break yield for "
                + $"terrain {pending.SourceType}:{pending.SourceValue} after capacity preflight; "
                + "no world drop was spawned to avoid duplicating a partial insertion.");
            return;
        }

        ItemManager itemManager = ItemManager.instance;
        if (itemManager == null)
        {
            Debug.LogError(
                $"[ReplaceTool] Could not drop Phoenix's break yield for "
                + $"terrain {pending.SourceType}:{pending.SourceValue}; ItemManager is unavailable.");
            return;
        }

        DroppedItemData dropped = itemManager.DropItem(
            breakYield,
            pending.X,
            pending.Y,
            pending.Z,
            Vector3.zero);
        if (dropped == null)
        {
            Debug.LogError(
                $"[ReplaceTool] Could not drop Phoenix's break yield for "
                + $"terrain {pending.SourceType}:{pending.SourceValue}; "
                + "the full stack did not fit in inventory and the world drop failed.");
        }
        else
        {
            Debug.Log(
                $"[ReplaceTool] Dropped Phoenix's break yield for "
                + $"terrain {pending.SourceType}:{pending.SourceValue}; "
                + "the full stack did not fit in inventory.");
        }
    }

    private static TerrainDataEntry FindTerrainEntry(ushort cubeType)
    {
        if (TerrainData.mEntries == null)
        {
            return null;
        }

        foreach (TerrainDataEntry entry in TerrainData.mEntries)
        {
            if (entry != null && entry.CubeType == cubeType)
            {
                return entry;
            }
        }

        return null;
    }

    private static TerrainDataEntry FindTerrainEntry(string key)
    {
        if (TerrainData.mEntries == null || string.IsNullOrWhiteSpace(key))
        {
            return null;
        }

        foreach (TerrainDataEntry entry in TerrainData.mEntries)
        {
            if (entry != null
                && string.Equals(entry.Key, key, StringComparison.Ordinal))
            {
                return entry;
            }
        }

        return null;
    }

    private static bool IsBuildActionProtected(
        PlayerBuilder builder,
        long x,
        long y,
        long z)
    {
        return (bool)IsBuildActionProtectedByBaseMethod.Invoke(
            builder,
            new object[] { x, y, z });
    }

    private static bool TryDigExpectedBlock(
        PlayerBuilder builder,
        Segment segment,
        long x,
        long y,
        long z,
        ushort expectedType)
    {
        return (bool)TryDigExpectedBlockMethod.Invoke(
            builder,
            new object[] { segment, x, y, z, expectedType });
    }

    private static bool CanAffordBatch(
        CraftData recipe,
        PlayerInventory inventory,
        int batchCount)
    {
        return (bool)CheckInventoryResourcesMethod.Invoke(
            null,
            new object[] { recipe, inventory, batchCount });
    }

    private void LogMissingScannerOnce(string message)
    {
        if (mMissingScannerLogged)
        {
            return;
        }

        mMissingScannerLogged = true;
        Debug.LogError($"[ReplaceTool] {message}");
    }

    private readonly struct ReplacementTarget
    {
        internal readonly long X;
        internal readonly long Y;
        internal readonly long Z;
        internal readonly Segment Segment;

        internal ReplacementTarget(long x, long y, long z, Segment segment)
        {
            X = x;
            Y = y;
            Z = z;
            Segment = segment;
        }
    }

    private readonly struct PendingReplacement
    {
        internal readonly Segment Segment;
        internal readonly long X;
        internal readonly long Y;
        internal readonly long Z;
        internal readonly ushort SourceType;
        internal readonly ushort SourceValue;
        internal readonly ushort DestinationType;
        internal readonly ushort DestinationValue;
        internal readonly PlayerInventory Inventory;
        internal readonly float Deadline;

        internal PendingReplacement(
            Segment segment,
            long x,
            long y,
            long z,
            ushort sourceType,
            ushort sourceValue,
            ushort destinationType,
            ushort destinationValue,
            PlayerInventory inventory,
            float deadline)
        {
            Segment = segment;
            X = x;
            Y = y;
            Z = z;
            SourceType = sourceType;
            SourceValue = sourceValue;
            DestinationType = destinationType;
            DestinationValue = destinationValue;
            Inventory = inventory;
            Deadline = deadline;
        }
    }
}

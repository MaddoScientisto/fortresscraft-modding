using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

internal sealed class IconSignPickerToolkit : IDisposable
{
    private const string MissionStatusDocumentObjectName = "Mission Status (Toolkit)";
    private const string OverlayName = "maddoscientisto-icon-signs-picker";
    private const string TextInputRulesName = "MaddoScientisto.IconSigns.TextInput";
    private const float TileWidth = 164f;
    private const float TileHeight = 142f;
    private const float IconSize = 66f;

    private static readonly Color OverlayColor = new Color(0.015f, 0.025f, 0.04f, 0.78f);
    private static readonly Color PanelColor = new Color(0.055f, 0.085f, 0.11f, 0.98f);
    private static readonly Color AccentColor = new Color(0.13f, 0.68f, 0.88f, 1f);
    private static readonly Color TileColor = new Color(0.09f, 0.13f, 0.16f, 1f);
    private static readonly Color TileHoverColor = new Color(0.12f, 0.21f, 0.26f, 1f);
    private static readonly Color SecondaryTextColor = new Color(0.72f, 0.8f, 0.85f, 1f);

    private readonly IReadOnlyList<string> mIconNames;
    private readonly Texture2D mAtlasTexture;
    private readonly Func<string, bool> mSelectIcon;
    private readonly Action mClose;

    private VisualElement mDocumentRoot;
    private VisualElement mOverlay;
    private ScrollView mIconGrid;
    private TextField mSearchField;
    private Label mCurrentIconLabel;
    private Toggle mUprightToggle;
    private Toggle mHopperModeToggle;
    private Label mHopperModeHint;
    private Label mResultCountLabel;
    private Label mStatusLabel;
    private ModIconSign mSign;
    private bool mDisposed;
    private bool mEditingSearch;
    private float mNextModeRefreshTime;

    private IconSignPickerToolkit(
        ModIconSign sign,
        IReadOnlyList<string> iconNames,
        Texture2D atlasTexture,
        Func<string, bool> selectIcon,
        Action close)
    {
        mSign = sign;
        mIconNames = iconNames;
        mAtlasTexture = atlasTexture;
        mSelectIcon = selectIcon;
        mClose = close;
    }

    public bool IsAttached =>
        !mDisposed
        && mDocumentRoot != null
        && mOverlay != null
        && mOverlay.parent == mDocumentRoot
        && mOverlay.panel != null;

    public void Update()
    {
        if (mDisposed
            || mHopperModeToggle == null
            || Time.unscaledTime < mNextModeRefreshTime)
        {
            return;
        }

        mNextModeRefreshTime = Time.unscaledTime + 0.5f;
        RefreshModeControls();
    }

    public static bool TryCreate(
        ModIconSign sign,
        Func<string, bool> selectIcon,
        Action close,
        out IconSignPickerToolkit picker,
        out string error)
    {
        picker = null;
        if (sign == null)
        {
            error = "The target icon sign is unavailable.";
            return false;
        }

        if (!IconAtlasCatalog.TryGetIconNames(
                out IReadOnlyList<string> iconNames,
                out error))
        {
            return false;
        }

        Texture2D atlasTexture = IconAtlasCatalog.Texture;
        if (atlasTexture == null)
        {
            error = "The icon atlas texture is unavailable.";
            return false;
        }

        UIDocument document = FindMissionStatusDocument();
        if (document == null
            || document.rootVisualElement == null
            || document.rootVisualElement.panel == null)
        {
            error = $"The '{MissionStatusDocumentObjectName}' Toolkit document is unavailable.";
            return false;
        }

        picker = new IconSignPickerToolkit(
            sign,
            iconNames,
            atlasTexture,
            selectIcon,
            close);
        picker.Build(document.rootVisualElement);
        error = null;
        return true;
    }

    public void Dispose()
    {
        if (mDisposed)
        {
            return;
        }

        mDisposed = true;
        SetSearchEditing(false);
        mDocumentRoot?.UnregisterCallback<GeometryChangedEvent>(OnDocumentRootGeometryChanged);
        mOverlay?.RemoveFromHierarchy();
        mDocumentRoot = null;
        mOverlay = null;
        mIconGrid = null;
        mSearchField = null;
        mCurrentIconLabel = null;
        mUprightToggle = null;
        mHopperModeToggle = null;
        mHopperModeHint = null;
        mResultCountLabel = null;
        mStatusLabel = null;
        mSign = null;
    }

    private static UIDocument FindMissionStatusDocument()
    {
        UIDocument[] documents = UnityEngine.Object.FindObjectsByType<UIDocument>(
            FindObjectsSortMode.None);
        for (int i = 0; i < documents.Length; i++)
        {
            UIDocument document = documents[i];
            if (document == null
                || document.gameObject == null
                || document.gameObject.name != MissionStatusDocumentObjectName)
            {
                continue;
            }

            if (document.rootVisualElement != null)
            {
                return document;
            }
        }

        return null;
    }

    private void Build(VisualElement documentRoot)
    {
        mDocumentRoot = documentRoot;
        mOverlay = new VisualElement
        {
            name = OverlayName
        };
        mOverlay.style.position = Position.Absolute;
        mOverlay.style.left = 0f;
        mOverlay.style.right = 0f;
        mOverlay.style.top = 0f;
        mOverlay.style.bottom = 120f;
        mOverlay.style.alignItems = Align.Center;
        mOverlay.style.justifyContent = Justify.Center;
        mOverlay.style.backgroundColor = OverlayColor;
        documentRoot.Add(mOverlay);
        documentRoot.RegisterCallback<GeometryChangedEvent>(OnDocumentRootGeometryChanged);
        UpdateHotbarSafeArea(documentRoot.resolvedStyle.height);

        VisualElement panel = new VisualElement
        {
            name = OverlayName + "-panel"
        };
        panel.style.width = Length.Percent(82f);
        panel.style.maxWidth = 1120f;
        panel.style.height = Length.Percent(84f);
        panel.style.maxHeight = 940f;
        panel.style.minHeight = 420f;
        panel.style.flexDirection = FlexDirection.Column;
        panel.style.paddingLeft = 22f;
        panel.style.paddingRight = 22f;
        panel.style.paddingTop = 18f;
        panel.style.paddingBottom = 18f;
        panel.style.backgroundColor = PanelColor;
        panel.style.borderTopLeftRadius = 10f;
        panel.style.borderTopRightRadius = 10f;
        panel.style.borderBottomLeftRadius = 10f;
        panel.style.borderBottomRightRadius = 10f;
        panel.style.borderTopWidth = 2f;
        panel.style.borderRightWidth = 2f;
        panel.style.borderBottomWidth = 2f;
        panel.style.borderLeftWidth = 2f;
        panel.style.borderTopColor = AccentColor;
        panel.style.borderRightColor = AccentColor;
        panel.style.borderBottomColor = AccentColor;
        panel.style.borderLeftColor = AccentColor;
        mOverlay.Add(panel);

        VisualElement header = new VisualElement();
        header.style.flexDirection = FlexDirection.Row;
        header.style.alignItems = Align.Center;
        header.style.marginBottom = 12f;
        panel.Add(header);

        var title = new Label("Choose a sign icon");
        title.style.fontSize = 24f;
        title.style.unityFontStyleAndWeight = FontStyle.Bold;
        title.style.color = Color.white;
        title.style.flexGrow = 1f;
        header.Add(title);

        var closeButton = new Button
        {
            name = OverlayName + "-close",
            text = "Close"
        };
        StyleActionButton(closeButton, 92f);
        closeButton.clicked += () => mClose();
        header.Add(closeButton);

        mCurrentIconLabel = new Label();
        mCurrentIconLabel.style.fontSize = 13f;
        mCurrentIconLabel.style.color = SecondaryTextColor;
        mCurrentIconLabel.style.marginBottom = 10f;
        panel.Add(mCurrentIconLabel);
        UpdateCurrentIconLabel();

        VisualElement modeOptions = new VisualElement();
        modeOptions.style.flexDirection = FlexDirection.Column;
        modeOptions.style.marginBottom = 8f;
        panel.Add(modeOptions);

        mUprightToggle = new Toggle("Keep sign upright")
        {
            value = mSign.UprightMode
        };
        mUprightToggle.style.color = Color.white;
        mUprightToggle.style.fontSize = 13f;
        mUprightToggle.RegisterValueChangedCallback(evt =>
        {
            if (!mSign.TrySetUprightMode(evt.newValue))
            {
                mUprightToggle.SetValueWithoutNotify(mSign.UprightMode);
            }

            UpdateCurrentIconLabel();
        });
        modeOptions.Add(mUprightToggle);

        mHopperModeToggle = new Toggle("Show first item from adjacent hopper")
        {
            value = mSign.HopperMode
        };
        mHopperModeToggle.style.color = Color.white;
        mHopperModeToggle.style.fontSize = 13f;
        mHopperModeToggle.RegisterValueChangedCallback(evt =>
        {
            if (!mSign.TrySetHopperMode(evt.newValue))
            {
                mHopperModeToggle.SetValueWithoutNotify(mSign.HopperMode);
            }

            RefreshModeControls();
        });
        modeOptions.Add(mHopperModeToggle);

        mHopperModeHint = new Label();
        mHopperModeHint.style.marginLeft = 24f;
        mHopperModeHint.style.marginBottom = 4f;
        mHopperModeHint.style.fontSize = 11f;
        mHopperModeHint.style.color = SecondaryTextColor;
        modeOptions.Add(mHopperModeHint);
        RefreshModeControls();

        VisualElement searchRow = new VisualElement();
        searchRow.style.flexDirection = FlexDirection.Row;
        searchRow.style.alignItems = Align.Center;
        searchRow.style.marginBottom = 10f;
        panel.Add(searchRow);

        var searchLabel = new Label("Search");
        searchLabel.style.fontSize = 14f;
        searchLabel.style.color = Color.white;
        searchLabel.style.marginRight = 10f;
        searchRow.Add(searchLabel);

        mSearchField = new TextField
        {
            name = OverlayName + "-search"
        };
        mSearchField.style.flexGrow = 1f;
        mSearchField.style.maxWidth = 640f;
        mSearchField.style.fontSize = 14f;
        mSearchField.RegisterValueChangedCallback(evt => RebuildGrid(evt.newValue));
        mSearchField.RegisterCallback<FocusInEvent>(_ => SetSearchEditing(true));
        mSearchField.RegisterCallback<FocusOutEvent>(_ => SetSearchEditing(false));
        searchRow.Add(mSearchField);

        mResultCountLabel = new Label();
        mResultCountLabel.style.fontSize = 12f;
        mResultCountLabel.style.color = SecondaryTextColor;
        mResultCountLabel.style.marginLeft = 12f;
        searchRow.Add(mResultCountLabel);

        mIconGrid = new ScrollView(ScrollViewMode.Vertical)
        {
            name = OverlayName + "-scroll"
        };
        mIconGrid.verticalScrollerVisibility = ScrollerVisibility.Auto;
        mIconGrid.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
        mIconGrid.style.flexGrow = 1f;
        mIconGrid.style.flexShrink = 1f;
        mIconGrid.style.minHeight = 0f;
        mIconGrid.contentContainer.style.flexDirection = FlexDirection.Row;
        mIconGrid.contentContainer.style.flexWrap = Wrap.Wrap;
        mIconGrid.contentContainer.style.alignItems = Align.FlexStart;
        mIconGrid.contentContainer.style.alignContent = Align.FlexStart;
        mIconGrid.contentContainer.style.justifyContent = Justify.FlexStart;
        mIconGrid.contentContainer.style.paddingRight = 16f;
        panel.Add(mIconGrid);

        mStatusLabel = new Label();
        mStatusLabel.style.fontSize = 12f;
        mStatusLabel.style.color = SecondaryTextColor;
        mStatusLabel.style.marginTop = 8f;
        panel.Add(mStatusLabel);

        RebuildGrid(string.Empty);
    }

    private void RebuildGrid(string query)
    {
        mIconGrid.contentContainer.Clear();
        string normalizedQuery = (query ?? string.Empty).Trim();
        int visibleCount = 0;

        for (int i = 0; i < mIconNames.Count; i++)
        {
            string iconName = mIconNames[i];
            if (normalizedQuery.Length > 0
                && iconName.IndexOf(normalizedQuery, StringComparison.OrdinalIgnoreCase) < 0)
            {
                continue;
            }

            if (!IconAtlasCatalog.TryGetUV(iconName, out Rect uv, out string error))
            {
                Debug.LogError($"[Icon Signs] Cannot show icon '{iconName}': {error}");
                continue;
            }

            AddIconTile(iconName, uv);
            visibleCount++;
        }

        mResultCountLabel.text = visibleCount == 1
            ? "1 icon"
            : $"{visibleCount} icons";
        mStatusLabel.text = visibleCount == 0
            ? "No icons match this search."
            : "Select an icon to apply it to the sign.";
        mIconGrid.scrollOffset = Vector2.zero;
    }

    private void AddIconTile(string iconName, Rect uv)
    {
        var tile = new Button
        {
            name = OverlayName + "-icon-" + mIconGrid.contentContainer.childCount,
            text = string.Empty
        };
        tile.style.width = TileWidth;
        tile.style.height = TileHeight;
        tile.style.marginRight = 8f;
        tile.style.marginBottom = 8f;
        tile.style.paddingLeft = 8f;
        tile.style.paddingRight = 8f;
        tile.style.paddingTop = 8f;
        tile.style.paddingBottom = 8f;
        tile.style.flexDirection = FlexDirection.Column;
        tile.style.alignItems = Align.Center;
        tile.style.justifyContent = Justify.Center;
        tile.style.backgroundColor = TileColor;
        tile.style.borderTopWidth = 1f;
        tile.style.borderRightWidth = 1f;
        tile.style.borderBottomWidth = 1f;
        tile.style.borderLeftWidth = 1f;
        tile.style.borderTopColor = new Color(0.28f, 0.39f, 0.45f, 1f);
        tile.style.borderRightColor = new Color(0.28f, 0.39f, 0.45f, 1f);
        tile.style.borderBottomColor = new Color(0.28f, 0.39f, 0.45f, 1f);
        tile.style.borderLeftColor = new Color(0.28f, 0.39f, 0.45f, 1f);
        tile.RegisterCallback<MouseEnterEvent>(_ => tile.style.backgroundColor = TileHoverColor);
        tile.RegisterCallback<MouseLeaveEvent>(_ => tile.style.backgroundColor = TileColor);
        tile.clicked += () => SelectIcon(iconName);

        var image = new Image
        {
            pickingMode = PickingMode.Ignore,
            scaleMode = ScaleMode.ScaleToFit,
            image = mAtlasTexture,
            uv = uv
        };
        image.style.width = IconSize;
        image.style.height = IconSize;
        image.style.marginBottom = 8f;
        tile.Add(image);

        var label = new Label(iconName)
        {
            pickingMode = PickingMode.Ignore
        };
        label.style.fontSize = 11f;
        label.style.color = Color.white;
        label.style.whiteSpace = WhiteSpace.Normal;
        label.style.unityTextAlign = TextAnchor.MiddleCenter;
        label.style.flexGrow = 1f;
        label.style.width = Length.Percent(100f);
        tile.Add(label);

        mIconGrid.Add(tile);
    }

    private void SelectIcon(string iconName)
    {
        if (!mSelectIcon(iconName))
        {
            mStatusLabel.text = $"Could not select '{iconName}'. Check Player.log for the error.";
        }
    }

    private void SetSearchEditing(bool active)
    {
        if (mEditingSearch == active)
        {
            return;
        }

        mEditingSearch = active;
        if (active)
        {
            UIManager.AddUIRules(
                TextInputRulesName,
                UIRules.RestrictMovement
                    | UIRules.RestrictLooking
                    | UIRules.RestrictBuilding
                    | UIRules.RestrictInteracting
                    | UIRules.SetUIUpdateRate);
            UIManager.EditingTextField();
        }
        else
        {
            UIManager.RemoveUIRules(TextInputRulesName);
            UIManager.TextFieldSubmit();
        }
    }

    private void OnDocumentRootGeometryChanged(GeometryChangedEvent evt)
    {
        UpdateHotbarSafeArea(evt.newRect.height);
    }

    private void UpdateHotbarSafeArea(float documentHeight)
    {
        if (mOverlay != null && documentHeight > 0f)
        {
            mOverlay.style.bottom = Mathf.Max(120f, documentHeight * 0.18f);
        }
    }

    private void UpdateCurrentIconLabel()
    {
        if (mSign == null || mCurrentIconLabel == null)
        {
            return;
        }

        string selectedIcon = string.IsNullOrEmpty(mSign.SelectedIcon)
            ? "(none)"
            : mSign.SelectedIcon;
        mCurrentIconLabel.text = mSign.HopperMode
            ? $"Manual icon: {selectedIcon}; display follows the adjacent hopper."
            : $"Current icon: {selectedIcon}";
    }

    private void RefreshModeControls()
    {
        if (mSign == null || mHopperModeToggle == null)
        {
            return;
        }

        bool hasAdjacentHopper = mSign.HasAdjacentHopper();
        mUprightToggle?.SetValueWithoutNotify(mSign.UprightMode);
        mHopperModeToggle.SetValueWithoutNotify(mSign.HopperMode);
        mHopperModeToggle.SetEnabled(hasAdjacentHopper || mSign.HopperMode);
        mHopperModeHint.text = hasAdjacentHopper
            ? "Hopper mode is available while a hopper touches this sign."
            : mSign.HopperMode
                ? "No adjacent hopper detected. Turn this off to return to the manual icon."
                : "Place the sign directly beside a hopper to enable this option.";
        UpdateCurrentIconLabel();
    }

    private static void StyleActionButton(Button button, float width)
    {
        button.style.width = width;
        button.style.height = 34f;
        button.style.marginLeft = 4f;
        button.style.color = Color.white;
        button.style.backgroundColor = new Color(0.07f, 0.2f, 0.27f, 1f);
        button.style.borderTopWidth = 1f;
        button.style.borderRightWidth = 1f;
        button.style.borderBottomWidth = 1f;
        button.style.borderLeftWidth = 1f;
        button.style.borderTopColor = AccentColor;
        button.style.borderRightColor = AccentColor;
        button.style.borderBottomColor = AccentColor;
        button.style.borderLeftColor = AccentColor;
    }
}

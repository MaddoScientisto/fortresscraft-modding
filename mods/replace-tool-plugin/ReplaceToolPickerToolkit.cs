using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

internal sealed class ReplaceToolPickerToolkit : IDisposable
{
    private const string MissionStatusDocumentObjectName = "Mission Status (Toolkit)";
    private const string OverlayName = "maddoscientisto-replace-tool-picker";
    private const float TileWidth = 164f;
    private const float TileHeight = 142f;
    private const float IconSize = 66f;

    private static readonly Color OverlayColor = new Color(0.015f, 0.025f, 0.04f, 0.78f);
    private static readonly Color PanelColor = new Color(0.055f, 0.085f, 0.11f, 0.98f);
    private static readonly Color AccentColor = new Color(0.13f, 0.68f, 0.88f, 1f);
    private static readonly Color TileColor = new Color(0.09f, 0.13f, 0.16f, 1f);
    private static readonly Color TileHoverColor = new Color(0.12f, 0.21f, 0.26f, 1f);
    private static readonly Color SecondaryTextColor = new Color(0.72f, 0.8f, 0.85f, 1f);

    private readonly IReadOnlyList<ReplaceToolOption> mOptions;
    private readonly Action<ReplaceToolOption> mSelectOption;
    private readonly Action mClose;
    private readonly List<VisualElement> mTiles = new List<VisualElement>();
    private VisualElement mDocumentRoot;
    private VisualElement mOverlay;
    private ScrollView mOptionGrid;
    private Label mCurrentOptionLabel;
    private Label mStatusLabel;
    private int mSelectedIndex;
    private bool mDisposed;

    private ReplaceToolPickerToolkit(
        IReadOnlyList<ReplaceToolOption> options,
        int selectedIndex,
        Action<ReplaceToolOption> selectOption,
        Action close)
    {
        mOptions = options;
        mSelectedIndex = selectedIndex;
        mSelectOption = selectOption;
        mClose = close;
    }

    public bool IsAttached =>
        !mDisposed
        && mDocumentRoot != null
        && mOverlay != null
        && mOverlay.parent == mDocumentRoot
        && mOverlay.panel != null;

    public static bool TryCreate(
        IReadOnlyList<ReplaceToolOption> options,
        ReplaceToolOption selectedOption,
        Action<ReplaceToolOption> selectOption,
        Action close,
        out ReplaceToolPickerToolkit picker,
        out string error)
    {
        picker = null;
        if (options == null || options.Count == 0)
        {
            error = "There are no eligible cosmetic blocks to show.";
            return false;
        }

        if (selectOption == null)
        {
            throw new ArgumentNullException(nameof(selectOption));
        }

        if (close == null)
        {
            throw new ArgumentNullException(nameof(close));
        }

        UIDocument document = FindMissionStatusDocument();
        if (document == null
            || document.rootVisualElement == null
            || document.rootVisualElement.panel == null)
        {
            error = $"The '{MissionStatusDocumentObjectName}' Toolkit document is unavailable.";
            return false;
        }

        int selectedIndex = 0;
        if (selectedOption != null)
        {
            for (int i = 0; i < options.Count; i++)
            {
                if (options[i].CubeType == selectedOption.CubeType
                    && options[i].CubeValue == selectedOption.CubeValue)
                {
                    selectedIndex = i;
                    break;
                }
            }
        }

        picker = new ReplaceToolPickerToolkit(options, selectedIndex, selectOption, close);
        picker.Build(document.rootVisualElement);
        error = null;
        return true;
    }

    public void MoveSelection(int offset)
    {
        if (mDisposed || mOptions.Count == 0 || offset == 0)
        {
            return;
        }

        mSelectedIndex = (mSelectedIndex + offset) % mOptions.Count;
        if (mSelectedIndex < 0)
        {
            mSelectedIndex += mOptions.Count;
        }

        UpdateSelection(true);
    }

    public void SelectCurrent()
    {
        if (!mDisposed && mOptions.Count > 0)
        {
            mSelectOption(mOptions[mSelectedIndex]);
        }
    }

    public void Dispose()
    {
        if (mDisposed)
        {
            return;
        }

        mDisposed = true;
        mDocumentRoot?.UnregisterCallback<GeometryChangedEvent>(OnDocumentRootGeometryChanged);
        mOverlay?.UnregisterCallback<KeyDownEvent>(OnKeyDown);
        mOverlay?.RemoveFromHierarchy();
        mDocumentRoot = null;
        mOverlay = null;
        mOptionGrid = null;
        mCurrentOptionLabel = null;
        mStatusLabel = null;
        mTiles.Clear();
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
            name = OverlayName,
            focusable = true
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
        mOverlay.RegisterCallback<KeyDownEvent>(OnKeyDown);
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
        header.style.marginBottom = 8f;
        panel.Add(header);

        var title = new Label("Choose replacement cosmetic");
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
        closeButton.style.width = 92f;
        closeButton.style.height = 34f;
        closeButton.style.marginLeft = 4f;
        closeButton.style.color = Color.white;
        closeButton.style.backgroundColor = new Color(0.07f, 0.2f, 0.27f, 1f);
        closeButton.style.borderTopWidth = 1f;
        closeButton.style.borderRightWidth = 1f;
        closeButton.style.borderBottomWidth = 1f;
        closeButton.style.borderLeftWidth = 1f;
        closeButton.style.borderTopColor = AccentColor;
        closeButton.style.borderRightColor = AccentColor;
        closeButton.style.borderBottomColor = AccentColor;
        closeButton.style.borderLeftColor = AccentColor;
        closeButton.clicked += () => mClose();
        header.Add(closeButton);

        mCurrentOptionLabel = new Label();
        mCurrentOptionLabel.style.fontSize = 13f;
        mCurrentOptionLabel.style.color = SecondaryTextColor;
        mCurrentOptionLabel.style.marginBottom = 6f;
        panel.Add(mCurrentOptionLabel);

        var controls = new Label(
            "Click a cosmetic to select. Pick (middle / left stick) browses; Primary Tool selects the highlighted item. Secondary Tool, Esc, or Close exits.");
        controls.style.fontSize = 12f;
        controls.style.color = SecondaryTextColor;
        controls.style.marginBottom = 10f;
        panel.Add(controls);

        mOptionGrid = new ScrollView(ScrollViewMode.Vertical)
        {
            name = OverlayName + "-scroll"
        };
        mOptionGrid.verticalScrollerVisibility = ScrollerVisibility.Auto;
        mOptionGrid.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
        mOptionGrid.style.flexGrow = 1f;
        mOptionGrid.style.flexShrink = 1f;
        mOptionGrid.style.minHeight = 0f;
        mOptionGrid.contentContainer.style.flexDirection = FlexDirection.Row;
        mOptionGrid.contentContainer.style.flexWrap = Wrap.Wrap;
        mOptionGrid.contentContainer.style.alignItems = Align.FlexStart;
        mOptionGrid.contentContainer.style.alignContent = Align.FlexStart;
        mOptionGrid.contentContainer.style.justifyContent = Justify.FlexStart;
        mOptionGrid.contentContainer.style.paddingRight = 16f;
        panel.Add(mOptionGrid);

        mStatusLabel = new Label();
        mStatusLabel.style.fontSize = 12f;
        mStatusLabel.style.color = SecondaryTextColor;
        mStatusLabel.style.marginTop = 8f;
        panel.Add(mStatusLabel);

        for (int i = 0; i < mOptions.Count; i++)
        {
            AddOptionTile(i, mOptions[i]);
        }

        UpdateSelection(false);
        mOverlay.Focus();
    }

    private void AddOptionTile(int optionIndex, ReplaceToolOption option)
    {
        var tile = new Button
        {
            name = OverlayName + "-option-" + optionIndex,
            text = string.Empty,
            pickingMode = PickingMode.Position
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
        tile.RegisterCallback<MouseEnterEvent>(_ => SetSelectedIndex(optionIndex));
        tile.clicked += () =>
        {
            SetSelectedIndex(optionIndex);
            mSelectOption(option);
        };

        if (option.HasIcon && option.AtlasTexture != null)
        {
            var image = new Image
            {
                pickingMode = PickingMode.Ignore,
                scaleMode = ScaleMode.ScaleToFit,
                image = option.AtlasTexture,
                uv = option.IconUV
            };
            image.style.width = IconSize;
            image.style.height = IconSize;
            image.style.marginBottom = 8f;
            tile.Add(image);
        }

        var label = new Label(option.Name)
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

        var cost = new Label($"{option.PasteCost} paste / block")
        {
            pickingMode = PickingMode.Ignore
        };
        cost.style.fontSize = 10f;
        cost.style.color = SecondaryTextColor;
        cost.style.unityTextAlign = TextAnchor.MiddleCenter;
        tile.Add(cost);

        mOptionGrid.Add(tile);
        mTiles.Add(tile);
    }

    private void SetSelectedIndex(int index)
    {
        if (index < 0 || index >= mOptions.Count || index == mSelectedIndex)
        {
            return;
        }

        mSelectedIndex = index;
        UpdateSelection(false);
    }

    private void UpdateSelection(bool scrollToSelection)
    {
        for (int i = 0; i < mTiles.Count; i++)
        {
            VisualElement tile = mTiles[i];
            bool selected = i == mSelectedIndex;
            tile.style.backgroundColor = selected ? TileHoverColor : TileColor;
            Color borderColor = selected ? AccentColor : new Color(0.28f, 0.39f, 0.45f, 1f);
            tile.style.borderTopColor = borderColor;
            tile.style.borderRightColor = borderColor;
            tile.style.borderBottomColor = borderColor;
            tile.style.borderLeftColor = borderColor;
        }

        if (mOptions.Count == 0)
        {
            return;
        }

        ReplaceToolOption option = mOptions[mSelectedIndex];
        mCurrentOptionLabel.text = $"Selected: {option.Name} ({option.PasteCost} Construction Paste per block)";
        mStatusLabel.text = $"{mSelectedIndex + 1} of {mOptions.Count} eligible cosmetics";

        if (scrollToSelection && mOptionGrid != null)
        {
            float viewportWidth = mOptionGrid.contentViewport.resolvedStyle.width;
            int columns = Math.Max(1, Mathf.FloorToInt(viewportWidth / (TileWidth + 8f)));
            int row = mSelectedIndex / columns;
            mOptionGrid.scrollOffset = new Vector2(0f, row * (TileHeight + 8f));
        }
    }

    private void OnKeyDown(KeyDownEvent evt)
    {
        if (evt.keyCode != KeyCode.Escape)
        {
            return;
        }

        evt.StopPropagation();
        mClose();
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
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class PinnedRecipesPlugin : FortressCraftMod
{
    private const float HudScanIntervalSeconds = 0.5f;
    private const float OutputCollectionConfirmationTimeoutSeconds = 20f;
    private const int PinnedRecipeStateSchemaVersion = 1;
    private const string PinnedRecipeStateDirectoryName = "MaddoScientisto.PinnedRecipes";
    private const string PinnedRecipeStateFileName = "pinned-recipes.json";
    private const ushort ManufacturingPlantBlockType = 520;
    private const ushort ManufacturingPlantModuleBlockType = 521;
    private const string MissionStatusDocumentObjectName = "Mission Status (Toolkit)";
    private const string MissionStackName = "mission-stack";
    private const string PanelName = "maddoscientisto-pinned-recipes-panel";
    private const string HandbookButtonName = "handbook-action";
    private const string PinButtonName = "maddoscientisto-pinned-recipes-action";
    private const string UnpinButtonName = "maddoscientisto-unpin-recipe-action";
    private const string UnpinAllButtonName = "maddoscientisto-unpin-all-recipes-action";
    private const string HandbookArticleContentName = "article-content";
    private const string HandbookActionsNamePrefix = "maddoscientisto-pinned-recipes-handbook-actions";
    private const string HandbookDocumentHeadingClass = "hb-document-heading";
    private const string HandbookManufacturerHeading = "Manufacturer";
    private const int HandbookRecipeSectionOffset = 1;
    private const float PinButtonGap = 6f;
    private const float HandbookActionButtonWidth = 98f;
    private const float HandbookActionButtonHeight = 32f;
    private const float PanelMaximumWidth = 380f;
    private const float PanelGap = 6f;
    private static readonly Color PinButtonBackground = new Color(0.06f, 0.19f, 0.25f, 1f);
    private static readonly Color PinButtonBorder = new Color(0.68f, 0.72f, 0.76f, 1f);
    private static readonly Color PinButtonText = new Color(0.91f, 0.95f, 0.97f, 1f);

    private static readonly FieldInfo ManufacturingSurfaceField =
        typeof(CraftingPanelLabel).GetField(
            "manufacturingSurface",
            BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo ManufacturingSourcesField =
        typeof(CraftingPanelLabel).GetField(
            "manufacturingSources",
            BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo ManufacturingHandbookButtonField =
        typeof(ManufacturingPlantView).GetField(
            "handbook",
            BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo HandbookPanelInstanceField =
        typeof(HandbookPanelScript).GetField(
            "instance",
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
    private static readonly FieldInfo HandbookToolkitOpenField =
        typeof(HandbookPanelScript).GetField(
            "toolkitOpen",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    private static readonly FieldInfo HandbookToolkitCanvasField =
        typeof(HandbookPanelScript).GetField(
            "toolkitCanvas",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    private static readonly FieldInfo HandbookToolkitRendererField =
        typeof(HandbookPanelScript).GetField(
            "toolkitRenderer",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    private static readonly FieldInfo HandbookArticleRendererSectionsField =
        typeof(HandbookArticleRenderer).GetField(
            "sections",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    private static readonly FieldInfo HandbookToolkitSelectedField =
        typeof(HandbookPanelScript).GetField(
            "toolkitSelected",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    private static readonly FieldInfo HandbookToolkitSelectedKeyField =
        GetToolkitSelectedField("Key");
    private static readonly PropertyInfo ToolkitPointerRootProperty =
        typeof(CraftingPanelLabel).GetProperty(
            "ToolkitPointerRoot",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

    private static FieldInfo GetToolkitSelectedField(string fieldName)
    {
        return HandbookToolkitSelectedField == null
            ? null
            : HandbookToolkitSelectedField.FieldType.GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    }

    private VisualElement attachedRoot;
    private VisualElement attachedMissionStack;
    private VisualElement panel;
    private ResearchIconAtlas panelIconAtlas;
    private readonly List<PinnedRecipeEntry> pinnedRecipes = new List<PinnedRecipeEntry>();
    private readonly List<IngredientProgressRow> ingredientProgressRows =
        new List<IngredientProgressRow>();
    private readonly List<ManufacturingOutputCollection> pendingManufacturingCollections =
        new List<ManufacturingOutputCollection>();
    private CraftingPanelLabel attachedManufacturingCollectPanel;
    private ManufacturingPlantView attachedManufacturingCollectView;
    private Action originalManufacturingCollectAction;
    private Action wrappedManufacturingCollectAction;
    private ManufacturingOutputCollection previousQuickCollectSnapshot;
    private VisualElement attachedCraftingRoot;
    private VisualElement attachedCraftingButtonParent;
    private Button attachedHandbookButton;
    private Button pinButton;
    private Button unpinButton;
    private Button unpinAllButton;
    private bool craftingUnpinVisible;
    private bool craftingUnpinAllVisible;
    private object attachedHandbookPanel;
    private VisualElement attachedHandbookContent;
    private readonly List<HandbookRecipeActionRow> handbookActionRows =
        new List<HandbookRecipeActionRow>();
    private readonly List<string> attachedHandbookRecipeKeys = new List<string>();
    private ResearchIconAtlas iconAtlas;
    private float scanCountdown;
    private int pinListVersion;
    private int panelPinListVersion = -1;
    private bool waitingForMissionListLogged;
    private bool waitingForMissionRowsLogged;
    private bool waitingForIconAtlasLogged;
    private bool waitingForInventoryLogged;
    private bool waitingForHandbookButtonLogged;
    private bool waitingForCraftingOverlayHostLogged;
    private bool waitingForSelectedRecipeLogged;
    private bool waitingForHandbookRecipesLogged;
    private bool waitingForHandbookRecipeSectionsLogged;
    private bool missingHandbookAccessLogged;
    private bool missingSelectionAccessLogged;
    private bool missingToolkitPointerRootLogged;
    private bool persistenceLoadAttempted;
    private bool persistenceReady;
    private bool persistenceWarningLogged;

    public override ModRegistrationData Register()
    {
        ModRegistrationData registration = base.Register();
        LoadPinnedRecipes();
        Debug.Log("[Pinned Recipes] Plugin registered; waiting for the chapter mission list.");
        return registration;
    }

    private void Update()
    {
        UpdatePendingManufacturingCollections(Time.unscaledDeltaTime);
        scanCountdown -= Time.unscaledDeltaTime;
        if (scanCountdown <= 0f)
        {
            scanCountdown = HudScanIntervalSeconds;
            if (ResolvePinnedRecipes())
            {
                pinListVersion++;
            }

            AttachToCraftingInterface();
            AttachToMissionList();
            AttachToHandbookActions();
        }

        UpdateQuickManufacturingOutputPickup();
    }

    private void LoadPinnedRecipes()
    {
        if (persistenceLoadAttempted)
        {
            return;
        }

        persistenceLoadAttempted = true;
        persistenceReady = false;
        string path = null;
        string json;
        try
        {
            path = GetPinnedRecipeStatePath();
            json = File.ReadAllText(path);
        }
        catch (FileNotFoundException)
        {
            persistenceReady = true;
            return;
        }
        catch (DirectoryNotFoundException)
        {
            persistenceReady = true;
            return;
        }
        catch (IOException exception)
        {
            LogPersistenceLoadFailure(path, exception);
            return;
        }
        catch (UnauthorizedAccessException exception)
        {
            LogPersistenceLoadFailure(path, exception);
            return;
        }
        catch (ArgumentException exception)
        {
            LogPersistenceLoadFailure(path, exception);
            return;
        }
        catch (NotSupportedException exception)
        {
            LogPersistenceLoadFailure(path, exception);
            return;
        }
        catch (InvalidOperationException exception)
        {
            LogPersistenceLoadFailure(path, exception);
            return;
        }

        PinnedRecipeState state;
        try
        {
            state = JsonConvert.DeserializeObject<PinnedRecipeState>(json);
        }
        catch (JsonException exception)
        {
            LogPersistenceLoadFailure(path, exception);
            return;
        }

        if (state == null ||
            state.schemaVersion != PinnedRecipeStateSchemaVersion)
        {
            Debug.LogWarning(
                "[Pinned Recipes] The saved pin state is malformed or uses an unsupported schema; " +
                "the file was left unchanged and persistence is disabled for this session: " + path);
            return;
        }

        if (state.entries == null)
        {
            Debug.LogWarning(
                "[Pinned Recipes] The saved file contains no entry list; treating it as empty. " +
                "This can occur with the earlier serializer, which omitted recipe entries.");
            state.entries = new List<PersistedPinnedRecipe>();
        }

        bool invalidEntriesFound = false;
        for (int i = 0; i < state.entries.Count; i++)
        {
            PersistedPinnedRecipe persistedEntry = state.entries[i];
            if (persistedEntry == null ||
                string.IsNullOrEmpty(persistedEntry.recipeKey) ||
                persistedEntry.count <= 0)
            {
                invalidEntriesFound = true;
                continue;
            }

            int existingIndex = FindPinnedRecipeIndex(persistedEntry.recipeKey);
            if (existingIndex < 0)
            {
                pinnedRecipes.Add(new PinnedRecipeEntry(
                    persistedEntry.recipeKey,
                    null,
                    persistedEntry.count));
                continue;
            }

            PinnedRecipeEntry existingEntry = pinnedRecipes[existingIndex];
            long mergedCount = (long)existingEntry.Count + persistedEntry.count;
            if (mergedCount > int.MaxValue)
            {
                Debug.LogWarning(
                    "[Pinned Recipes] Duplicate saved counts for " +
                    persistedEntry.recipeKey + " exceeded Int32.MaxValue and were capped.");
            }

            existingEntry.Count = (int)Math.Min(int.MaxValue, mergedCount);
        }

        persistenceReady = !invalidEntriesFound;
        if (invalidEntriesFound)
        {
            Debug.LogWarning(
                "[Pinned Recipes] Invalid entries were skipped in the saved pin state; " +
                "the original file was left unchanged and persistence is disabled for this session: " +
                path);
            return;
        }

        Debug.Log(
            "[Pinned Recipes] Loaded " + pinnedRecipes.Count +
            " pinned recipe(s) from client-local storage.");
    }

    private bool ResolvePinnedRecipes()
    {
        List<CraftData> recipes = CraftData.maCraftData;
        bool changed = false;
        for (int i = 0; i < pinnedRecipes.Count; i++)
        {
            PinnedRecipeEntry entry = pinnedRecipes[i];
            if (entry == null)
            {
                continue;
            }

            CraftData resolvedRecipe = null;
            if (recipes != null)
            {
                for (int recipeIndex = 0; recipeIndex < recipes.Count; recipeIndex++)
                {
                    CraftData recipe = recipes[recipeIndex];
                    if (recipe != null && recipe.Key == entry.RecipeKey)
                    {
                        resolvedRecipe = recipe;
                        break;
                    }
                }
            }

            if (entry.Recipe != resolvedRecipe)
            {
                entry.Recipe = resolvedRecipe;
                changed = true;
            }
        }

        return changed;
    }

    private static string GetPinnedRecipeStatePath()
    {
        if (string.IsNullOrWhiteSpace(Application.persistentDataPath))
        {
            throw new InvalidOperationException(
                "Unity did not provide a persistent data directory.");
        }

        return Path.Combine(
            Application.persistentDataPath,
            PinnedRecipeStateDirectoryName,
            PinnedRecipeStateFileName);
    }

    private void SavePinnedRecipes()
    {
        if (!persistenceReady)
        {
            if (!persistenceWarningLogged)
            {
                Debug.LogError(
                    "[Pinned Recipes] Pin changes are only in memory because the existing saved state " +
                    "could not be read safely.");
                persistenceWarningLogged = true;
            }

            return;
        }

        string path = null;
        try
        {
            path = GetPinnedRecipeStatePath();
            string directory = Path.GetDirectoryName(path);
            Directory.CreateDirectory(directory);

            var state = new PinnedRecipeState
            {
                schemaVersion = PinnedRecipeStateSchemaVersion,
                entries = new List<PersistedPinnedRecipe>(pinnedRecipes.Count)
            };
            for (int i = 0; i < pinnedRecipes.Count; i++)
            {
                PinnedRecipeEntry entry = pinnedRecipes[i];
                if (entry == null ||
                    string.IsNullOrEmpty(entry.RecipeKey) ||
                    entry.Count <= 0)
                {
                    Debug.LogError(
                        "[Pinned Recipes] Refusing to save invalid in-memory pin state.");
                    return;
                }

                state.entries.Add(new PersistedPinnedRecipe
                {
                    recipeKey = entry.RecipeKey,
                    count = entry.Count
                });
            }

            string json = JsonConvert.SerializeObject(state, Formatting.Indented);
            string temporaryPath = path + ".tmp";
            File.WriteAllText(temporaryPath, json);
            if (File.Exists(path))
            {
                File.Replace(temporaryPath, path, null);
            }
            else
            {
                File.Move(temporaryPath, path);
            }

            persistenceWarningLogged = false;
        }
        catch (IOException exception)
        {
            LogPersistenceSaveFailure(path, exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            LogPersistenceSaveFailure(path, exception);
        }
        catch (ArgumentException exception)
        {
            LogPersistenceSaveFailure(path, exception);
        }
        catch (NotSupportedException exception)
        {
            LogPersistenceSaveFailure(path, exception);
        }
        catch (InvalidOperationException exception)
        {
            LogPersistenceSaveFailure(path, exception);
        }
    }

    private void LogPersistenceLoadFailure(string path, Exception exception)
    {
        persistenceReady = false;
        Debug.LogError(
            "[Pinned Recipes] Could not read the saved pin state at " +
            (path ?? "<unknown path>") +
            ". The existing file will not be overwritten. " + exception);
    }

    private static void LogPersistenceSaveFailure(string path, Exception exception)
    {
        Debug.LogError(
            "[Pinned Recipes] Could not save the pin state at " +
            (path ?? "<unknown path>") + ". " + exception);
    }

    private void AttachToMissionList()
    {
        UIDocument document = FindMissionStatusDocument();
        VisualElement root = document == null ? null : document.rootVisualElement;
        VisualElement missionStack = root == null
            ? null
            : root.Q<VisualElement>(MissionStackName);
        if (root == null || missionStack == null)
        {
            if (!waitingForMissionListLogged)
            {
                Debug.Log("[Pinned Recipes] Waiting for the chapter mission list.");
                waitingForMissionListLogged = true;
            }

            DetachPanel();
            return;
        }

        waitingForMissionListLogged = false;
        waitingForMissionRowsLogged = false;
        if (attachedRoot != root || attachedMissionStack != missionStack)
        {
            DetachPanel();
            attachedRoot = root;
            attachedMissionStack = missionStack;
        }

        LoadIconAtlas();

        if (!TryGetVisibleMissionBounds(missionStack, out Rect missionBounds))
        {
            if (!waitingForMissionRowsLogged)
            {
                Debug.Log("[Pinned Recipes] Waiting for visible chapter mission rows.");
                waitingForMissionRowsLogged = true;
            }

            if (panel != null)
            {
                panel.style.display = DisplayStyle.None;
            }

            return;
        }

        waitingForMissionRowsLogged = false;
        if (panel == null)
        {
            panel = root.Q<VisualElement>(PanelName);
        }

        if (panel == null ||
            panelIconAtlas != iconAtlas ||
            panelPinListVersion != pinListVersion)
        {
            if (panel != null)
            {
                panel.RemoveFromHierarchy();
            }

            panel = CreatePanel(iconAtlas);
            panelIconAtlas = iconAtlas;
            panelPinListVersion = pinListVersion;
        }

        if (panel.parent != root)
        {
            panel.RemoveFromHierarchy();
            root.Add(panel);
        }

        panel.style.display = DisplayStyle.Flex;
        PositionPanel(root, panel, missionBounds);
        RefreshIngredientProgress();
    }

    private void LoadIconAtlas()
    {
        if (iconAtlas == null)
        {
            iconAtlas = Resources.Load<ResearchIconAtlas>("ResearchIconAtlas");
        }

        if (iconAtlas == null && !waitingForIconAtlasLogged)
        {
            Debug.LogWarning("[Pinned Recipes] Handbook icon atlas is unavailable; showing recipe names without icons.");
            waitingForIconAtlasLogged = true;
        }
        else if (iconAtlas != null)
        {
            waitingForIconAtlasLogged = false;
        }
    }

    private void AttachToCraftingInterface()
    {
        CraftingPanelLabel craftingPanel = CraftingPanelLabel.instance;
        if (craftingPanel == null)
        {
            DetachManufacturingCollectAction();
            DetachCraftingButton();
            waitingForHandbookButtonLogged = false;
            waitingForSelectedRecipeLogged = false;
            return;
        }

        if (ToolkitPointerRootProperty == null)
        {
            if (!missingToolkitPointerRootLogged)
            {
                Debug.LogWarning("[Pinned Recipes] CraftingPanelLabel.ToolkitPointerRoot is unavailable.");
                missingToolkitPointerRootLogged = true;
            }

            DetachManufacturingCollectAction();
            DetachCraftingButton();
            return;
        }

        VisualElement root =
            ToolkitPointerRootProperty.GetValue(craftingPanel, null) as VisualElement;
        if (root == null)
        {
            DetachManufacturingCollectAction();
            DetachCraftingButton();
            waitingForHandbookButtonLogged = false;
            waitingForSelectedRecipeLogged = false;
            return;
        }

        missingToolkitPointerRootLogged = false;
        ManufacturingPlantView view = GetManufacturingView(craftingPanel);
        AttachToManufacturingCollectAction(craftingPanel, view);
        Button handbookButton = view == null || ManufacturingHandbookButtonField == null
            ? null
            : ManufacturingHandbookButtonField.GetValue(view) as Button;
        if (handbookButton == null)
        {
            handbookButton = root.Q<Button>(HandbookButtonName);
        }

        if (handbookButton == null || handbookButton.parent == null)
        {
            if (!waitingForHandbookButtonLogged)
            {
                Debug.LogWarning("[Pinned Recipes] The active crafting Toolkit Handbook button was not found.");
                waitingForHandbookButtonLogged = true;
            }

            DetachCraftingButton();
            return;
        }

        waitingForHandbookButtonLogged = false;
        VisualElement buttonHost = GetCraftingOverlayHost(root, view);
        if (buttonHost == null)
        {
            if (!waitingForCraftingOverlayHostLogged)
            {
                Debug.LogWarning("[Pinned Recipes] No safe overlay host exists outside the crafting view.");
                waitingForCraftingOverlayHostLogged = true;
            }

            DetachCraftingButton();
            return;
        }

        waitingForCraftingOverlayHostLogged = false;
        if (pinButton != null &&
            unpinButton != null &&
            unpinAllButton != null &&
            attachedCraftingRoot == root &&
            attachedHandbookButton == handbookButton &&
            attachedCraftingButtonParent == buttonHost &&
            pinButton.parent == buttonHost &&
            unpinButton.parent == buttonHost &&
            unpinAllButton.parent == buttonHost)
        {
            UpdatePinButton(craftingPanel);
            PositionPinButton();
            return;
        }

        DetachCraftingButton();
        IResolvedStyle handbookStyle = handbookButton.resolvedStyle;
        float actionHeight = handbookStyle.height > 0f ? handbookStyle.height : 36f;
        float actionFontSize = handbookStyle.fontSize > 0f ? handbookStyle.fontSize : 13f;
        float pinWidth = handbookStyle.width > 0f
            ? Mathf.Min(handbookStyle.width, 112f)
            : 106f;
        float unpinWidth = handbookStyle.width > 0f
            ? Mathf.Min(handbookStyle.width, 92f)
            : 84f;

        pinButton = new Button
        {
            name = PinButtonName,
            text = "Pin +1"
        };
        StyleActionButton(pinButton, pinWidth, actionHeight, actionFontSize);
        pinButton.clicked += OnPinButtonClicked;
        pinButton.style.position = Position.Absolute;
        pinButton.style.marginLeft = 0f;
        pinButton.style.marginRight = 0f;
        pinButton.style.marginTop = 0f;
        pinButton.style.marginBottom = 0f;
        buttonHost.Add(pinButton);

        unpinButton = new Button
        {
            name = UnpinButtonName,
            text = "Unpin"
        };
        StyleActionButton(unpinButton, unpinWidth, actionHeight, actionFontSize);
        unpinButton.clicked += OnUnpinButtonClicked;
        unpinButton.style.position = Position.Absolute;
        unpinButton.style.marginLeft = 0f;
        unpinButton.style.marginRight = 0f;
        unpinButton.style.marginTop = 0f;
        unpinButton.style.marginBottom = 0f;
        unpinButton.style.display = DisplayStyle.None;
        buttonHost.Add(unpinButton);

        unpinAllButton = new Button
        {
            name = UnpinAllButtonName,
            text = "Unpin All"
        };
        StyleActionButton(unpinAllButton, 112f, actionHeight, actionFontSize);
        unpinAllButton.clicked += OnUnpinAllButtonClicked;
        unpinAllButton.style.position = Position.Absolute;
        unpinAllButton.style.marginLeft = 0f;
        unpinAllButton.style.marginRight = 0f;
        unpinAllButton.style.marginTop = 0f;
        unpinAllButton.style.marginBottom = 0f;
        unpinAllButton.style.display = DisplayStyle.None;
        buttonHost.Add(unpinAllButton);

        attachedCraftingRoot = root;
        attachedCraftingButtonParent = buttonHost;
        attachedHandbookButton = handbookButton;
        UpdatePinButton(craftingPanel);
        PositionPinButton();
        Debug.Log("[Pinned Recipes] Added styled Pin +1 and Unpin buttons beside Handbook in the overlay.");
    }

    private static void StyleActionButton(
        Button target,
        float width,
        float height,
        float fontSize)
    {
        target.style.width = width;
        target.style.minWidth = width;
        target.style.height = height;
        target.style.minHeight = height;
        target.style.backgroundColor = PinButtonBackground;
        target.style.borderTopColor = PinButtonBorder;
        target.style.borderRightColor = PinButtonBorder;
        target.style.borderBottomColor = PinButtonBorder;
        target.style.borderLeftColor = PinButtonBorder;
        target.style.borderTopWidth = 2f;
        target.style.borderRightWidth = 2f;
        target.style.borderBottomWidth = 2f;
        target.style.borderLeftWidth = 2f;
        target.style.borderTopLeftRadius = 5f;
        target.style.borderTopRightRadius = 5f;
        target.style.borderBottomLeftRadius = 5f;
        target.style.borderBottomRightRadius = 5f;
        target.style.color = PinButtonText;
        target.style.fontSize = fontSize;
        target.style.paddingLeft = 10f;
        target.style.paddingRight = 10f;
        target.style.paddingTop = 5f;
        target.style.paddingBottom = 5f;
        target.style.unityFontStyleAndWeight = FontStyle.Bold;
        target.style.unityTextAlign = TextAnchor.MiddleCenter;
        target.style.flexShrink = 0f;
    }

    private static VisualElement GetCraftingOverlayHost(
        VisualElement toolkitRoot,
        ManufacturingPlantView view)
    {
        VisualElement manufacturingRoot = view == null ? null : view.Root;
        if (manufacturingRoot == null)
        {
            return null;
        }

        VisualElement host = manufacturingRoot.parent;
        if (host == null &&
            toolkitRoot != null &&
            !IsInVisualTree(toolkitRoot, manufacturingRoot))
        {
            host = toolkitRoot;
        }

        return host == null || IsInVisualTree(host, manufacturingRoot)
            ? null
            : host;
    }

    private static bool IsInVisualTree(VisualElement element, VisualElement root)
    {
        for (VisualElement current = element; current != null; current = current.parent)
        {
            if (current == root)
            {
                return true;
            }
        }

        return false;
    }

    private void PositionPinButton()
    {
        if (pinButton == null ||
            unpinButton == null ||
            unpinAllButton == null ||
            attachedCraftingButtonParent == null ||
            attachedHandbookButton == null ||
            pinButton.parent != attachedCraftingButtonParent ||
            unpinButton.parent != attachedCraftingButtonParent ||
            unpinAllButton.parent != attachedCraftingButtonParent)
        {
            return;
        }

        Rect handbookBounds = attachedHandbookButton.worldBound;
        if (handbookBounds.width <= 0f || handbookBounds.height <= 0f)
        {
            pinButton.style.display = DisplayStyle.None;
            unpinButton.style.display = DisplayStyle.None;
            unpinAllButton.style.display = DisplayStyle.None;
            return;
        }

        Vector2 handbookPosition =
            attachedCraftingButtonParent.WorldToLocal(handbookBounds.position);
        float pinButtonWidth = pinButton.resolvedStyle.width;
        if (pinButtonWidth <= 0f)
        {
            pinButtonWidth = handbookBounds.width;
            pinButton.style.width = pinButtonWidth;
            pinButton.style.minWidth = pinButtonWidth;
        }

        float pinButtonHeight = pinButton.resolvedStyle.height;
        if (pinButtonHeight <= 0f)
        {
            pinButton.style.height = handbookBounds.height;
            pinButton.style.minHeight = handbookBounds.height;
        }

        float pinButtonLeft = handbookPosition.x - pinButtonWidth - PinButtonGap;
        pinButton.style.left = pinButtonLeft;
        pinButton.style.top = handbookPosition.y;
        pinButton.style.display = DisplayStyle.Flex;

        float buttonLeft = pinButtonLeft;
        if (craftingUnpinVisible)
        {
            float unpinButtonWidth = unpinButton.resolvedStyle.width;
            if (unpinButtonWidth <= 0f)
            {
                unpinButtonWidth = 84f;
            }

            float unpinButtonLeft = buttonLeft - unpinButtonWidth - PinButtonGap;
            unpinButton.style.left = unpinButtonLeft;
            unpinButton.style.top = handbookPosition.y;
            unpinButton.style.display = DisplayStyle.Flex;
            buttonLeft = unpinButtonLeft;
        }
        else
        {
            unpinButton.style.display = DisplayStyle.None;
        }

        if (craftingUnpinAllVisible)
        {
            float unpinAllButtonWidth = unpinAllButton.resolvedStyle.width;
            if (unpinAllButtonWidth <= 0f)
            {
                unpinAllButtonWidth = 112f;
            }

            unpinAllButton.style.left = buttonLeft - unpinAllButtonWidth - PinButtonGap;
            unpinAllButton.style.top = handbookPosition.y;
            unpinAllButton.style.display = DisplayStyle.Flex;
        }
        else
        {
            unpinAllButton.style.display = DisplayStyle.None;
        }
    }

    private void UpdatePinButton(CraftingPanelLabel craftingPanel)
    {
        if (pinButton == null)
        {
            return;
        }

        CraftData selectedRecipe = GetSelectedRecipe(craftingPanel);
        bool hasSelectedRecipe = selectedRecipe != null &&
            !string.IsNullOrEmpty(selectedRecipe.Key);
        int pinnedCount = hasSelectedRecipe ? GetPinnedCount(selectedRecipe.Key) : 0;
        craftingUnpinVisible = hasSelectedRecipe && pinnedCount > 0;
        craftingUnpinAllVisible = pinnedRecipes.Count > 0;
        pinButton.text = "Pin +1";
        pinButton.SetEnabled(hasSelectedRecipe && pinnedCount < int.MaxValue);
        if (unpinButton != null)
        {
            unpinButton.text = "Unpin";
            unpinButton.SetEnabled(craftingUnpinVisible);
            unpinButton.style.display = craftingUnpinVisible
                ? DisplayStyle.Flex
                : DisplayStyle.None;
        }

        if (unpinAllButton != null)
        {
            unpinAllButton.text = "Unpin All";
            unpinAllButton.SetEnabled(craftingUnpinAllVisible);
            unpinAllButton.style.display = craftingUnpinAllVisible
                ? DisplayStyle.Flex
                : DisplayStyle.None;
        }

        if (hasSelectedRecipe)
        {
            waitingForSelectedRecipeLogged = false;
        }
        else if (!waitingForSelectedRecipeLogged)
        {
            Debug.Log("[Pinned Recipes] Waiting for a selected crafting recipe.");
            waitingForSelectedRecipeLogged = true;
        }
    }

    private CraftData GetSelectedRecipe(CraftingPanelLabel craftingPanel)
    {
        if (craftingPanel == null ||
            ManufacturingSurfaceField == null ||
            ManufacturingSourcesField == null)
        {
            LogMissingSelectionAccess();
            return null;
        }

        ManufacturingPlantView view = GetManufacturingView(craftingPanel);
        ManufacturingRecipeDisplay selected = view == null ? null : view.Selected;
        if (selected == null || string.IsNullOrEmpty(selected.Key))
        {
            return null;
        }

        Dictionary<string, CraftData> sources =
            ManufacturingSourcesField.GetValue(craftingPanel) as Dictionary<string, CraftData>;
        if (sources == null || !sources.TryGetValue(selected.Key, out CraftData recipe) || recipe == null)
        {
            LogMissingSelectionAccess();
            return null;
        }

        missingSelectionAccessLogged = false;
        return recipe;
    }

    private ManufacturingPlantView GetManufacturingView(CraftingPanelLabel craftingPanel)
    {
        if (craftingPanel == null || ManufacturingSurfaceField == null)
        {
            return null;
        }

        ManufacturingToolkitSurface surface =
            ManufacturingSurfaceField.GetValue(craftingPanel) as ManufacturingToolkitSurface;
        return surface == null ? null : surface.View;
    }

    private void AttachToManufacturingCollectAction(
        CraftingPanelLabel craftingPanel,
        ManufacturingPlantView view)
    {
        Action collectAction = view == null ? null : view.Collect;
        if (view == null || collectAction == null)
        {
            DetachManufacturingCollectAction();
            return;
        }

        if (attachedManufacturingCollectPanel == craftingPanel &&
            attachedManufacturingCollectView == view &&
            ContainsAction(collectAction, wrappedManufacturingCollectAction))
        {
            return;
        }

        DetachManufacturingCollectAction();
        Action wrappedAction = () =>
        {
            ManufacturingOutputCollection collection =
                CaptureManufacturingOutputCollection(craftingPanel);
            collectAction();
            HandleManufacturingCollectAction(collection);
        };
        view.Collect = wrappedAction;
        attachedManufacturingCollectPanel = craftingPanel;
        attachedManufacturingCollectView = view;
        originalManufacturingCollectAction = collectAction;
        wrappedManufacturingCollectAction = wrappedAction;
        Debug.Log("[Pinned Recipes] Attached to the Manufacturing Toolkit collect action.");
    }

    private void DetachManufacturingCollectAction()
    {
        if (attachedManufacturingCollectView != null &&
            wrappedManufacturingCollectAction != null)
        {
            Action currentAction = attachedManufacturingCollectView.Collect;
            if (ContainsAction(currentAction, wrappedManufacturingCollectAction))
            {
                Action remainingActions = (Action)Delegate.Remove(
                    currentAction,
                    wrappedManufacturingCollectAction);
                attachedManufacturingCollectView.Collect = (Action)Delegate.Combine(
                    originalManufacturingCollectAction,
                    remainingActions);
            }
        }

        attachedManufacturingCollectPanel = null;
        attachedManufacturingCollectView = null;
        originalManufacturingCollectAction = null;
        wrappedManufacturingCollectAction = null;
    }

    private static bool ContainsAction(Action actions, Action target)
    {
        if (actions == null || target == null)
        {
            return false;
        }

        Delegate[] invocationList = actions.GetInvocationList();
        for (int i = 0; i < invocationList.Length; i++)
        {
            if (invocationList[i].Equals(target))
            {
                return true;
            }
        }

        return false;
    }

    private ManufacturingOutputCollection CaptureManufacturingOutputCollection(
        CraftingPanelLabel craftingPanel)
    {
        return CaptureManufacturingOutputCollection(
            craftingPanel == null ? null : craftingPanel.mSelectedPlant,
            logWarnings: true);
    }

    private ManufacturingOutputCollection CaptureManufacturingOutputCollection(
        ManufacturingPlant plant,
        bool logWarnings)
    {
        ItemBase output = plant == null ? null : plant.mOutputHopper;
        if (output == null)
        {
            return null;
        }

        int outputQuantity = ItemManager.GetCurrentStackSize(output);
        if (outputQuantity <= 0)
        {
            return null;
        }

        CraftData recipe = ResolveManufacturingOutputRecipe(plant, output, logWarnings);
        if (recipe == null || GetPinnedCount(recipe.Key) <= 0)
        {
            return null;
        }

        if (recipe.CraftedAmount <= 0)
        {
            if (logWarnings)
            {
                Debug.LogWarning(
                    "[Pinned Recipes] Cannot auto-unpin " + recipe.Key +
                    " because its output yield is not positive.");
            }

            return null;
        }

        int craftBatches = outputQuantity / recipe.CraftedAmount;
        if (craftBatches <= 0)
        {
            if (logWarnings)
            {
                Debug.LogWarning(
                    "[Pinned Recipes] The collected output for " + recipe.Key +
                    " is smaller than one recipe yield; its pin was retained.");
            }

            return null;
        }

        if (outputQuantity % recipe.CraftedAmount != 0)
        {
            if (logWarnings)
            {
                Debug.LogWarning(
                    "[Pinned Recipes] The collected output quantity for " + recipe.Key +
                    " is not a whole number of recipe yields; only complete yields will unpin.");
            }
        }

        PlayerInventory inventory = WorldScript.mLocalPlayer == null
            ? null
            : WorldScript.mLocalPlayer.mInventory;
        if (inventory == null)
        {
            if (logWarnings)
            {
                Debug.LogWarning(
                    "[Pinned Recipes] Cannot confirm output collection because the local inventory is unavailable.");
            }

            return null;
        }

        int inventoryQuantityBefore = GetOutputInventoryCount(inventory, recipe);
        if (inventoryQuantityBefore < 0)
        {
            if (logWarnings)
            {
                Debug.LogWarning(
                    "[Pinned Recipes] Cannot confirm output collection for " + recipe.Key +
                    " because its output inventory type is unavailable.");
            }

            return null;
        }

        return new ManufacturingOutputCollection(
            plant,
            output,
            outputQuantity,
            recipe,
            craftBatches,
            inventoryQuantityBefore);
    }

    private CraftData ResolveManufacturingOutputRecipe(
        ManufacturingPlant plant,
        ItemBase output,
        bool logWarnings)
    {
        CraftData currentRecipe = plant.mCurrentRecipe;
        if (currentRecipe != null && RecipeProducesOutput(currentRecipe, output))
        {
            return ResolvePinnedMachineRecipe(currentRecipe, output, logWarnings);
        }

        CraftData selectedRecipe = plant.mSelectedRecipe;
        if (selectedRecipe != null && RecipeProducesOutput(selectedRecipe, output))
        {
            return ResolvePinnedMachineRecipe(selectedRecipe, output, logWarnings);
        }

        CraftData pinnedRecipe = FindPinnedRecipeForOutput(output, out bool ambiguous);
        if (ambiguous && logWarnings)
        {
            Debug.LogWarning(
                "[Pinned Recipes] Multiple pinned recipes match the collected output; " +
                "no recipe was auto-unpinned.");
        }

        return pinnedRecipe;
    }

    private CraftData ResolvePinnedMachineRecipe(
        CraftData machineRecipe,
        ItemBase output,
        bool logWarnings)
    {
        if (FindPinnedRecipeIndex(machineRecipe.Key) >= 0)
        {
            return machineRecipe;
        }

        CraftData pinnedRecipe = FindPinnedRecipeForOutput(output, out bool ambiguous);
        if ((pinnedRecipe != null || ambiguous) && logWarnings)
        {
            Debug.LogWarning(
                "[Pinned Recipes] The machine's active recipe " + machineRecipe.Key +
                " is not pinned, so matching pins for the same output were left unchanged.");
        }

        return null;
    }

    private CraftData FindPinnedRecipeForOutput(ItemBase output, out bool ambiguous)
    {
        CraftData match = null;
        ambiguous = false;
        for (int i = 0; i < pinnedRecipes.Count; i++)
        {
            CraftData recipe = pinnedRecipes[i] == null ? null : pinnedRecipes[i].Recipe;
            if (recipe == null || !RecipeProducesOutput(recipe, output))
            {
                continue;
            }

            if (match != null && match.Key != recipe.Key)
            {
                ambiguous = true;
                return null;
            }

            match = recipe;
        }

        return match;
    }

    private static bool RecipeProducesOutput(CraftData recipe, ItemBase output)
    {
        if (recipe == null || output == null)
        {
            return false;
        }

        if (recipe.CraftableItemType >= 0)
        {
            return !(output is ItemCubeStack) &&
                output.mnItemID == recipe.CraftableItemType;
        }

        return recipe.CraftableCubeType > 0 &&
            output is ItemCubeStack cubeOutput &&
            cubeOutput.mCubeType == recipe.CraftableCubeType &&
            cubeOutput.mCubeValue == recipe.CraftableCubeValue;
    }

    private static int GetOutputInventoryCount(PlayerInventory inventory, CraftData recipe)
    {
        if (inventory == null || recipe == null)
        {
            return -1;
        }

        if (recipe.CraftableItemType >= 0)
        {
            return inventory.GetItemCount(recipe.CraftableItemType);
        }

        if (recipe.CraftableCubeType > 0)
        {
            return inventory.GetCubeTypeCountValue(
                recipe.CraftableCubeType,
                recipe.CraftableCubeValue);
        }

        return -1;
    }

    private void HandleManufacturingCollectAction(ManufacturingOutputCollection collection)
    {
        if (collection == null)
        {
            return;
        }

        if (IsManufacturingOutputCollectionConfirmed(collection))
        {
            UnpinCollectedRecipeBatches(collection.Recipe, collection.CraftBatches);
            return;
        }

        if (CanAwaitManufacturingOutputCollection(collection))
        {
            QueuePendingManufacturingCollection(collection);
        }
    }

    private void UpdateQuickManufacturingOutputPickup()
    {
        ManufacturingPlant plant = GetSelectedManufacturingPlant();
        bool canUseQuickPickup = plant != null &&
            plant.mValue != 2 &&
            (CraftingPanelLabel.instance == null || !CraftingPanelLabel.instance.IsOpen);
        ManufacturingOutputCollection currentSnapshot = canUseQuickPickup
            ? CaptureManufacturingOutputCollection(plant, logWarnings: false)
            : null;

        if (canUseQuickPickup &&
            UIManager.AllowInteracting &&
            UIManager.HudShown &&
            !UIManager.GamePaused &&
            !UIManager.mbEditingTextField &&
            !Console.IsOpen &&
            PhoenixInput.GetButtonDown("Extract"))
        {
            ManufacturingOutputCollection collection = currentSnapshot;
            if (previousQuickCollectSnapshot != null &&
                previousQuickCollectSnapshot.Plant == plant)
            {
                if (currentSnapshot == null)
                {
                    collection = previousQuickCollectSnapshot;
                }
                else if (!ReferenceEquals(
                             currentSnapshot.Output,
                             previousQuickCollectSnapshot.Output) &&
                         IsManufacturingOutputCollectionConfirmed(previousQuickCollectSnapshot))
                {
                    collection = previousQuickCollectSnapshot;
                }
            }

            if (collection != null && GetPinnedCount(collection.Recipe.Key) > 0)
            {
                HandleQuickManufacturingCollect(collection);
            }
            else if (currentSnapshot == null && plant.mOutputHopper != null)
            {
                CaptureManufacturingOutputCollection(plant, logWarnings: true);
            }
        }

        previousQuickCollectSnapshot = currentSnapshot;
    }

    private static ManufacturingPlant GetSelectedManufacturingPlant()
    {
        LocalPlayerScript localPlayer = WorldScript.instance == null
            ? null
            : WorldScript.instance.localPlayerInstance;
        PlayerBlockPicker blockPicker = localPlayer == null
            ? null
            : localPlayer.mPlayerBlockPicker;
        if (blockPicker == null)
        {
            return null;
        }

        if (blockPicker.selectBlockType == ManufacturingPlantBlockType)
        {
            return blockPicker.selectedEntity as ManufacturingPlant;
        }

        if (blockPicker.selectBlockType == ManufacturingPlantModuleBlockType &&
            blockPicker.selectedEntity is ManufacturingPlantModule plantModule)
        {
            return plantModule.mPlant;
        }

        return null;
    }

    private void HandleQuickManufacturingCollect(ManufacturingOutputCollection collection)
    {
        if (IsManufacturingOutputCollectionConfirmed(collection))
        {
            UnpinCollectedRecipeBatches(collection.Recipe, collection.CraftBatches);
        }
        else if (WorldScript.mbIsServer || CanAwaitManufacturingOutputCollection(collection))
        {
            QueuePendingManufacturingCollection(collection);
        }
    }

    private void QueuePendingManufacturingCollection(ManufacturingOutputCollection collection)
    {
        for (int i = 0; i < pendingManufacturingCollections.Count; i++)
        {
            ManufacturingOutputCollection pending = pendingManufacturingCollections[i];
            if (pending.Plant == collection.Plant &&
                ReferenceEquals(pending.Output, collection.Output))
            {
                return;
            }
        }

        pendingManufacturingCollections.Add(collection);
    }

    private bool CanAwaitManufacturingOutputCollection(
        ManufacturingOutputCollection collection)
    {
        if (collection.Plant == null ||
            WorldScript.mbIsServer ||
            collection.Plant.mbDelete ||
            NetworkManager.instance == null ||
            NetworkManager.instance.mClientThread == null)
        {
            return false;
        }

        return WorldScript.mLocalPlayer != null &&
            WorldScript.mLocalPlayer.mInventory != null;
    }

    private bool IsManufacturingOutputCollectionConfirmed(
        ManufacturingOutputCollection collection)
    {
        if (collection.Plant == null || collection.Plant.mbDelete)
        {
            return false;
        }

        ItemBase currentOutput = collection.Plant.mOutputHopper;
        bool outputChanged = !ReferenceEquals(currentOutput, collection.Output);
        if (!outputChanged && currentOutput != null)
        {
            outputChanged = ItemManager.GetCurrentStackSize(currentOutput) <
                collection.OutputQuantity;
        }

        if (!outputChanged)
        {
            return false;
        }

        PlayerInventory inventory = WorldScript.mLocalPlayer == null
            ? null
            : WorldScript.mLocalPlayer.mInventory;
        int inventoryQuantityAfter = GetOutputInventoryCount(inventory, collection.Recipe);
        return inventoryQuantityAfter >= collection.InventoryQuantityBefore &&
            inventoryQuantityAfter - collection.InventoryQuantityBefore >=
                collection.OutputQuantity;
    }

    private void UpdatePendingManufacturingCollections(float elapsedSeconds)
    {
        for (int i = pendingManufacturingCollections.Count - 1; i >= 0; i--)
        {
            ManufacturingOutputCollection collection = pendingManufacturingCollections[i];
            collection.TimeWaiting += elapsedSeconds;
            if (IsManufacturingOutputCollectionConfirmed(collection))
            {
                pendingManufacturingCollections.RemoveAt(i);
                UnpinCollectedRecipeBatches(collection.Recipe, collection.CraftBatches);
            }
            else if (collection.TimeWaiting >= OutputCollectionConfirmationTimeoutSeconds)
            {
                pendingManufacturingCollections.RemoveAt(i);
                Debug.LogWarning(
                    "[Pinned Recipes] The game did not confirm collection of " +
                    collection.Recipe.Key + "; its pins were retained.");
            }
        }
    }

    private void UnpinCollectedRecipeBatches(CraftData recipe, int craftBatches)
    {
        int pinnedIndex = recipe == null ? -1 : FindPinnedRecipeIndex(recipe.Key);
        if (pinnedIndex < 0 || craftBatches <= 0)
        {
            return;
        }

        PinnedRecipeEntry entry = pinnedRecipes[pinnedIndex];
        int removedBatches = Math.Min(entry.Count, craftBatches);
        int remainingBatches = entry.Count - removedBatches;
        if (remainingBatches == 0)
        {
            pinnedRecipes.RemoveAt(pinnedIndex);
        }
        else
        {
            entry.Count = remainingBatches;
        }

        Debug.Log(
            "[Pinned Recipes] Collected output for " + recipe.Key +
            "; unpinned " + removedBatches + " recipe batch(es), leaving x" +
            remainingBatches + ".");
        OnPinnedRecipesChanged();
    }

    private void OnPinnedRecipesChanged()
    {
        SavePinnedRecipes();
        RefreshPinnedRecipeViews();
    }

    private void RefreshPinnedRecipeViews()
    {
        pinListVersion++;
        UpdatePinButton(CraftingPanelLabel.instance);
        PositionPinButton();
        UpdateHandbookActionButtons();
        AttachToMissionList();
    }

    private void LogMissingSelectionAccess()
    {
        if (!missingSelectionAccessLogged)
        {
            Debug.LogWarning(
                "[Pinned Recipes] The selected recipe could not be resolved from the active crafting Toolkit view.");
            missingSelectionAccessLogged = true;
        }
    }

    private void OnPinButtonClicked()
    {
        CraftingPanelLabel craftingPanel = CraftingPanelLabel.instance;
        CraftData selectedRecipe = GetSelectedRecipe(craftingPanel);
        if (selectedRecipe == null || string.IsNullOrEmpty(selectedRecipe.Key))
        {
            UpdatePinButton(craftingPanel);
            PositionPinButton();
            return;
        }

        AdjustPinnedRecipeCount(selectedRecipe, 1);
    }

    private void OnUnpinButtonClicked()
    {
        CraftingPanelLabel craftingPanel = CraftingPanelLabel.instance;
        CraftData selectedRecipe = GetSelectedRecipe(craftingPanel);
        if (selectedRecipe == null || string.IsNullOrEmpty(selectedRecipe.Key))
        {
            UpdatePinButton(craftingPanel);
            PositionPinButton();
            return;
        }

        AdjustPinnedRecipeCount(selectedRecipe, -1);
    }

    private void OnUnpinAllButtonClicked()
    {
        if (pinnedRecipes.Count == 0)
        {
            UpdatePinButton(CraftingPanelLabel.instance);
            PositionPinButton();
            return;
        }

        pinnedRecipes.Clear();
        Debug.Log("[Pinned Recipes] Unpinned all recipes.");
        OnPinnedRecipesChanged();
    }

    private void OnHandbookPinButtonClicked(CraftData recipe)
    {
        AdjustPinnedRecipeCount(recipe, 1);
    }

    private void OnHandbookUnpinButtonClicked(CraftData recipe)
    {
        AdjustPinnedRecipeCount(recipe, -1);
    }

    private bool AdjustPinnedRecipeCount(CraftData recipe, int delta)
    {
        if (recipe == null || string.IsNullOrEmpty(recipe.Key))
        {
            Debug.LogWarning("[Pinned Recipes] Cannot change the count for an invalid recipe.");
            return false;
        }

        return AdjustPinnedRecipeCount(recipe.Key, recipe, delta);
    }

    private bool AdjustPinnedRecipeCount(
        string recipeKey,
        CraftData recipe,
        int delta)
    {
        if (string.IsNullOrEmpty(recipeKey))
        {
            Debug.LogWarning("[Pinned Recipes] Cannot change the count for an invalid recipe key.");
            return false;
        }

        int pinnedIndex = FindPinnedRecipeIndex(recipeKey);
        if (delta > 0)
        {
            if (pinnedIndex < 0)
            {
                pinnedRecipes.Add(new PinnedRecipeEntry(recipeKey, recipe, 1));
                Debug.Log("[Pinned Recipes] Pinned recipe " + recipeKey + " (x1).");
            }
            else
            {
                PinnedRecipeEntry entry = pinnedRecipes[pinnedIndex];
                if (entry.Count == int.MaxValue)
                {
                    Debug.LogWarning(
                        "[Pinned Recipes] The pin count limit was reached for " +
                        recipeKey + ".");
                    return false;
                }

                entry.Count++;
                Debug.Log(
                    "[Pinned Recipes] Pinned recipe " + recipeKey +
                    " (x" + entry.Count + ").");
            }
        }
        else if (delta < 0)
        {
            if (pinnedIndex < 0)
            {
                return false;
            }

            PinnedRecipeEntry entry = pinnedRecipes[pinnedIndex];
            if (entry.Count <= 1)
            {
                pinnedRecipes.RemoveAt(pinnedIndex);
                Debug.Log("[Pinned Recipes] Unpinned recipe " + recipeKey + ".");
            }
            else
            {
                entry.Count--;
                Debug.Log(
                    "[Pinned Recipes] Reduced recipe " + recipeKey +
                    " to x" + entry.Count + ".");
            }
        }
        else
        {
            Debug.LogWarning("[Pinned Recipes] A recipe count change must be positive or negative.");
            return false;
        }

        OnPinnedRecipesChanged();
        return true;
    }

    private void OnUnavailableRecipeUnpinClicked(string recipeKey)
    {
        int pinnedIndex = FindPinnedRecipeIndex(recipeKey);
        if (pinnedIndex < 0)
        {
            return;
        }

        PinnedRecipeEntry entry = pinnedRecipes[pinnedIndex];
        AdjustPinnedRecipeCount(recipeKey, entry.Recipe, -1);
    }

    private int FindPinnedRecipeIndex(string recipeKey)
    {
        if (string.IsNullOrEmpty(recipeKey))
        {
            return -1;
        }

        for (int i = 0; i < pinnedRecipes.Count; i++)
        {
            if (pinnedRecipes[i] != null &&
                pinnedRecipes[i].RecipeKey == recipeKey)
            {
                return i;
            }
        }

        return -1;
    }

    private int GetPinnedCount(string recipeKey)
    {
        int index = FindPinnedRecipeIndex(recipeKey);
        return index < 0 ? 0 : pinnedRecipes[index].Count;
    }

    private void AttachToHandbookActions()
    {
        if (HandbookPanelInstanceField == null ||
            HandbookToolkitOpenField == null ||
            HandbookToolkitCanvasField == null ||
            HandbookToolkitRendererField == null ||
            HandbookArticleRendererSectionsField == null ||
            HandbookToolkitSelectedField == null ||
            HandbookToolkitSelectedKeyField == null)
        {
            if (!missingHandbookAccessLogged)
            {
                Debug.LogWarning(
                    "[Pinned Recipes] The Handbook Toolkit selection fields are unavailable.");
                missingHandbookAccessLogged = true;
            }

            DetachHandbookActions();
            return;
        }

        object handbookPanel = HandbookPanelInstanceField.GetValue(null);
        if (handbookPanel == null)
        {
            DetachHandbookActions();
            return;
        }

        object toolkitOpenValue = HandbookToolkitOpenField.GetValue(handbookPanel);
        if (!(toolkitOpenValue is bool) || !(bool)toolkitOpenValue)
        {
            DetachHandbookActions();
            return;
        }

        VisualElement toolkitCanvas =
            HandbookToolkitCanvasField.GetValue(handbookPanel) as VisualElement;
        object selectedTopic = HandbookToolkitSelectedField.GetValue(handbookPanel);
        string itemKey = selectedTopic == null
            ? null
            : HandbookToolkitSelectedKeyField.GetValue(selectedTopic) as string;
        VisualElement articleContent = toolkitCanvas == null
            ? null
            : toolkitCanvas.Q<VisualElement>(HandbookArticleContentName);
        if (articleContent == null || string.IsNullOrEmpty(itemKey))
        {
            DetachHandbookActions();
            return;
        }

        List<CraftData> allRecipes = CraftData.maCraftData;
        if (allRecipes == null)
        {
            if (!waitingForHandbookRecipesLogged)
            {
                Debug.LogWarning("[Pinned Recipes] Handbook recipe data is not loaded yet.");
                waitingForHandbookRecipesLogged = true;
            }

            DetachHandbookActions();
            return;
        }

        waitingForHandbookRecipesLogged = false;
        missingHandbookAccessLogged = false;
        var renderer = HandbookToolkitRendererField.GetValue(handbookPanel)
            as HandbookArticleRenderer;
        var renderedSections = renderer == null
            ? null
            : HandbookArticleRendererSectionsField.GetValue(renderer)
                as Dictionary<int, VisualElement>;
        if (renderedSections == null)
        {
            if (!waitingForHandbookRecipeSectionsLogged)
            {
                Debug.LogWarning(
                    "[Pinned Recipes] The Handbook renderer's page-indexed sections are unavailable.");
                waitingForHandbookRecipeSectionsLogged = true;
            }

            DetachHandbookActions();
            return;
        }

        List<CraftData> recipes = GetHandbookRecipes(
            itemKey,
            allRecipes,
            out int machineRecipeStartIndex,
            out int machineRecipePageOffset);
        if (recipes.Count == 0)
        {
            DetachHandbookActions();
            return;
        }

        List<HandbookRecipePageTarget> recipeTargets =
            GetHandbookRecipeTargets(
                renderedSections,
                recipes,
                machineRecipeStartIndex,
                machineRecipePageOffset,
                out string targetFailure);
        if (recipeTargets == null)
        {
            if (!waitingForHandbookRecipeSectionsLogged)
            {
                Debug.LogWarning("[Pinned Recipes] " + targetFailure);
                waitingForHandbookRecipeSectionsLogged = true;
            }

            DetachHandbookActions();
            return;
        }

        if (IsSameHandbookRecipeList(
                handbookPanel,
                articleContent,
                recipes,
                recipeTargets))
        {
            UpdateHandbookActionButtons();
            return;
        }

        DetachHandbookActions();

        for (int i = 0; i < recipes.Count; i++)
        {
            CraftData recipe = recipes[i];
            HandbookRecipePageTarget target = recipeTargets[i];

            var actionRow = new VisualElement
            {
                name = HandbookActionsNamePrefix + "-row-" + i
            };
            actionRow.style.flexDirection = FlexDirection.Row;
            actionRow.style.alignItems = Align.Center;
            actionRow.style.marginTop = 4f;
            actionRow.style.marginBottom = 4f;

            var pinAction = new Button
            {
                name = HandbookActionsNamePrefix + "-pin-" + i,
                text = "Pin +1"
            };
            StyleActionButton(
                pinAction,
                HandbookActionButtonWidth,
                HandbookActionButtonHeight,
                12f);
            pinAction.clicked += () => OnHandbookPinButtonClicked(recipe);
            actionRow.Add(pinAction);

            var unpinAction = new Button
            {
                name = HandbookActionsNamePrefix + "-unpin-" + i,
                text = "Unpin"
            };
            StyleActionButton(
                unpinAction,
                HandbookActionButtonWidth,
                HandbookActionButtonHeight,
                12f);
            unpinAction.style.marginLeft = 4f;
            unpinAction.clicked += () => OnHandbookUnpinButtonClicked(recipe);
            actionRow.Add(unpinAction);

            if (target.Heading == null)
            {
                target.Section.Add(actionRow);
            }
            else
            {
                VisualElement headingParent = target.Heading.parent;
                int headingIndex = headingParent.IndexOf(target.Heading);
                if (headingIndex < 0)
                {
                    DetachHandbookActions();
                    return;
                }

                headingParent.Insert(headingIndex + 1, actionRow);
            }

            handbookActionRows.Add(new HandbookRecipeActionRow(
                recipe,
                target.Section,
                target.Heading,
                actionRow,
                pinAction,
                unpinAction));
            attachedHandbookRecipeKeys.Add(recipe.Key);
        }

        attachedHandbookPanel = handbookPanel;
        attachedHandbookContent = articleContent;
        waitingForHandbookRecipeSectionsLogged = false;
        UpdateHandbookActionButtons();
        Debug.Log(
            "[Pinned Recipes] Added Handbook pin controls beside " +
            recipes.Count + " recipe(s) on material " + itemKey + ".");
    }

    private static List<HandbookRecipePageTarget> GetHandbookRecipeTargets(
        Dictionary<int, VisualElement> renderedSections,
        List<CraftData> recipes,
        int machineRecipeStartIndex,
        int machineRecipePageOffset,
        out string failure)
    {
        failure = null;
        var recipeTargets = new List<HandbookRecipePageTarget>(recipes.Count);
        var usedSections = new HashSet<VisualElement>();
        var sectionIndices = new List<int>(renderedSections.Keys);
        sectionIndices.Sort();

        for (int i = 0; i < recipes.Count; i++)
        {
            CraftData recipe = recipes[i];
            int expectedSectionIndex = i + HandbookRecipeSectionOffset;
            if (i >= machineRecipeStartIndex)
            {
                expectedSectionIndex += machineRecipePageOffset;
            }

            renderedSections.TryGetValue(
                expectedSectionIndex,
                out VisualElement expectedSection);
            HandbookRecipePageTarget target = FindOutputNameTarget(
                expectedSection,
                recipe,
                usedSections);

            if (target == null)
            {
                for (int j = 0; j < sectionIndices.Count; j++)
                {
                    int sectionIndex = sectionIndices[j];
                    if (sectionIndex == 0 ||
                        !renderedSections.TryGetValue(sectionIndex, out VisualElement section) ||
                        section == null ||
                        usedSections.Contains(section))
                    {
                        continue;
                    }

                    target = FindOutputNameTarget(section, recipe, usedSections);
                    if (target != null)
                    {
                        break;
                    }
                }
            }

            if (target == null)
            {
                string recipeSetName = string.IsNullOrEmpty(recipe.RecipeSet)
                    ? null
                    : HandbookManager.GetRecipeSetName(recipe.RecipeSet);
                for (int j = 0; j < sectionIndices.Count; j++)
                {
                    int sectionIndex = sectionIndices[j];
                    if (sectionIndex == 0 ||
                        !renderedSections.TryGetValue(sectionIndex, out VisualElement section) ||
                        section == null ||
                        usedSections.Contains(section))
                    {
                        continue;
                    }

                    target = FindRecipeSetTarget(
                        section,
                        recipe,
                        recipeSetName);
                    if (target != null)
                    {
                        break;
                    }
                }
            }

            if (target == null &&
                expectedSection != null &&
                !usedSections.Contains(expectedSection))
            {
                List<Label> headings = expectedSection
                    .Query<Label>(className: HandbookDocumentHeadingClass)
                    .ToList();
                target = new HandbookRecipePageTarget(
                    expectedSection,
                    headings.Count > 0 ? headings[0] : null);
            }

            if (target == null)
            {
                failure =
                    "No rendered Handbook section matched recipe " + recipe.Key +
                    " (output " + MaterialData.GetNameByKey(recipe.CraftedKey) +
                    ", recipe set " + recipe.RecipeSet +
                    ", expected page " + expectedSectionIndex +
                    ", visible pages " + string.Join(",", sectionIndices) + ").";
                return null;
            }

            usedSections.Add(target.Section);
            recipeTargets.Add(target);
        }

        return recipeTargets;
    }

    private static HandbookRecipePageTarget FindOutputNameTarget(
        VisualElement section,
        CraftData recipe,
        HashSet<VisualElement> usedSections)
    {
        if (section == null || usedSections.Contains(section))
        {
            return null;
        }

        string outputName = string.IsNullOrEmpty(recipe.CraftedName)
            ? MaterialData.GetNameByKey(recipe.CraftedKey)
            : recipe.CraftedName;
        if (string.IsNullOrEmpty(outputName))
        {
            return null;
        }

        List<Label> labels = section.Query<Label>().ToList();
        for (int i = 0; i < labels.Count; i++)
        {
            if (!string.IsNullOrEmpty(labels[i].text) &&
                labels[i].text.IndexOf(
                    outputName,
                    StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return new HandbookRecipePageTarget(section, labels[i]);
            }
        }

        return null;
    }

    private static HandbookRecipePageTarget FindRecipeSetTarget(
        VisualElement section,
        CraftData recipe,
        string recipeSetName)
    {
        if (section == null)
        {
            return null;
        }

        List<Label> headings =
            section.Query<Label>(className: HandbookDocumentHeadingClass).ToList();
        for (int i = 0; i < headings.Count; i++)
        {
            string headingText = headings[i].text;
            if (!string.IsNullOrEmpty(headingText) &&
                ((!string.IsNullOrEmpty(recipeSetName) &&
                  headingText.IndexOf(
                      recipeSetName,
                      StringComparison.OrdinalIgnoreCase) >= 0) ||
                 (recipe.RecipeSet == "Manufacturer" &&
                  headingText.IndexOf(
                      HandbookManufacturerHeading,
                      StringComparison.OrdinalIgnoreCase) >= 0)))
            {
                return new HandbookRecipePageTarget(section, headings[i]);
            }
        }

        return null;
    }

    private static List<CraftData> GetHandbookRecipes(
        string itemKey,
        List<CraftData> allRecipes,
        out int machineRecipeStartIndex,
        out int machineRecipePageOffset)
    {
        var recipes = new List<CraftData>();
        var seenRecipeKeys = new HashSet<string>();

        Dictionary<string, List<CraftData>> recipesBySet = CraftData.mRecipesForSet;
        if (recipesBySet != null)
        {
            foreach (List<CraftData> recipeSet in recipesBySet.Values)
            {
                if (recipeSet == null)
                {
                    continue;
                }

                for (int i = 0; i < recipeSet.Count; i++)
                {
                    AddHandbookRecipe(
                        itemKey,
                        recipeSet[i],
                        recipes,
                        seenRecipeKeys);
                }
            }
        }

        for (int i = 0; i < allRecipes.Count; i++)
        {
            AddHandbookRecipe(itemKey, allRecipes[i], recipes, seenRecipeKeys);
        }

        machineRecipeStartIndex = recipes.Count;
        List<CraftData> machineRecipes =
            CraftingManager.GetMatchingMachineRecipes(WorldScript.mLocalPlayer, itemKey);
        List<CraftData> ingredientRecipes = machineRecipes == null || machineRecipes.Count == 0
            ? null
            : CraftingManager.GetMatchingIngredientRecipes(WorldScript.mLocalPlayer, itemKey);
        machineRecipePageOffset = ingredientRecipes == null ? 0 : ingredientRecipes.Count;
        if (machineRecipes != null)
        {
            for (int i = 0; i < machineRecipes.Count; i++)
            {
                AddUniqueHandbookRecipe(
                    machineRecipes[i],
                    recipes,
                    seenRecipeKeys);
            }
        }

        return recipes;
    }

    private static void AddUniqueHandbookRecipe(
        CraftData recipe,
        List<CraftData> recipes,
        HashSet<string> seenRecipeKeys)
    {
        if (recipe == null ||
            string.IsNullOrEmpty(recipe.Key) ||
            !seenRecipeKeys.Add(recipe.Key))
        {
            return;
        }

        recipes.Add(recipe);
    }

    private static void AddHandbookRecipe(
        string itemKey,
        CraftData recipe,
        List<CraftData> recipes,
        HashSet<string> seenRecipeKeys)
    {
        if (recipe == null ||
            recipe.CraftedKey != itemKey)
        {
            return;
        }

        AddUniqueHandbookRecipe(recipe, recipes, seenRecipeKeys);
    }

    private bool IsSameHandbookRecipeList(
        object handbookPanel,
        VisualElement articleContent,
        List<CraftData> recipes,
        List<HandbookRecipePageTarget> recipeTargets)
    {
        if (attachedHandbookPanel != handbookPanel ||
            attachedHandbookContent != articleContent ||
            attachedHandbookRecipeKeys.Count != recipes.Count ||
            handbookActionRows.Count != recipes.Count)
        {
            return false;
        }

        for (int i = 0; i < recipes.Count; i++)
        {
            HandbookRecipeActionRow row = handbookActionRows[i];
            HandbookRecipePageTarget target = recipeTargets[i];
            VisualElement expectedParent = target.Heading == null
                ? target.Section
                : target.Heading.parent;
            if (attachedHandbookRecipeKeys[i] != recipes[i].Key ||
                row.Section != target.Section ||
                row.Heading != target.Heading ||
                row.ActionRow.parent != expectedParent)
            {
                return false;
            }
        }

        return true;
    }

    private void UpdateHandbookActionButtons()
    {
        for (int i = 0; i < handbookActionRows.Count; i++)
        {
            HandbookRecipeActionRow row = handbookActionRows[i];
            int pinnedCount = GetPinnedCount(row.Recipe.Key);
            row.PinButton.SetEnabled(pinnedCount < int.MaxValue);
            row.UnpinButton.SetEnabled(pinnedCount > 0);
        }
    }

    private void DetachHandbookActions()
    {
        for (int i = 0; i < handbookActionRows.Count; i++)
        {
            handbookActionRows[i].ActionRow.RemoveFromHierarchy();
        }

        attachedHandbookPanel = null;
        attachedHandbookContent = null;
        handbookActionRows.Clear();
        attachedHandbookRecipeKeys.Clear();
    }

    private void DetachCraftingButton()
    {
        if (pinButton != null)
        {
            pinButton.clicked -= OnPinButtonClicked;
            pinButton.RemoveFromHierarchy();
        }

        if (unpinButton != null)
        {
            unpinButton.clicked -= OnUnpinButtonClicked;
            unpinButton.RemoveFromHierarchy();
        }

        if (unpinAllButton != null)
        {
            unpinAllButton.clicked -= OnUnpinAllButtonClicked;
            unpinAllButton.RemoveFromHierarchy();
        }

        pinButton = null;
        unpinButton = null;
        unpinAllButton = null;
        craftingUnpinVisible = false;
        craftingUnpinAllVisible = false;
        attachedCraftingRoot = null;
        attachedCraftingButtonParent = null;
        attachedHandbookButton = null;
    }

    private static bool TryGetVisibleMissionBounds(VisualElement missionStack, out Rect bounds)
    {
        bounds = default(Rect);
        bool foundBounds = false;
        for (int i = 0; i < missionStack.childCount; i++)
        {
            VisualElement row = missionStack.ElementAt(i);
            if (row == null ||
                row.resolvedStyle.display == DisplayStyle.None ||
                row.resolvedStyle.visibility == Visibility.Hidden)
            {
                continue;
            }

            Rect rowBounds = row.worldBound;
            if (rowBounds.width <= 0f || rowBounds.height <= 0f)
            {
                continue;
            }

            if (!foundBounds)
            {
                bounds = rowBounds;
                foundBounds = true;
                continue;
            }

            float left = Mathf.Min(bounds.xMin, rowBounds.xMin);
            float top = Mathf.Min(bounds.yMin, rowBounds.yMin);
            float right = Mathf.Max(bounds.xMax, rowBounds.xMax);
            float bottom = Mathf.Max(bounds.yMax, rowBounds.yMax);
            bounds = Rect.MinMaxRect(left, top, right, bottom);
        }

        return foundBounds;
    }

    private static void PositionPanel(VisualElement root, VisualElement panel, Rect missionBounds)
    {
        Vector2 bottomLeft = root.WorldToLocal(new Vector2(missionBounds.xMin, missionBounds.yMax));
        Vector2 bottomRight = root.WorldToLocal(new Vector2(missionBounds.xMax, missionBounds.yMax));
        float rowWidth = Mathf.Abs(bottomRight.x - bottomLeft.x);
        float width = Mathf.Min(rowWidth, PanelMaximumWidth);
        float rootWidth = root.resolvedStyle.width;
        float left = bottomRight.x - width;
        if (rootWidth > 0f)
        {
            left = Mathf.Clamp(left, 0f, Mathf.Max(0f, rootWidth - width));
        }

        float top = Mathf.Max(bottomLeft.y, bottomRight.y) + PanelGap;
        float rootHeight = root.resolvedStyle.height;
        panel.style.position = Position.Absolute;
        panel.style.left = left;
        panel.style.top = top;
        panel.style.bottom = StyleKeyword.Auto;
        panel.style.width = width;
        panel.style.maxHeight = Mathf.Max(0f, rootHeight - top);
    }

    private static UIDocument FindMissionStatusDocument()
    {
        UIDocument[] documents =
            UnityEngine.Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None);
        for (int i = 0; i < documents.Length; i++)
        {
            UIDocument document = documents[i];
            if (document == null ||
                document.gameObject == null ||
                document.gameObject.name != MissionStatusDocumentObjectName)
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

    private VisualElement CreatePanel(ResearchIconAtlas atlas)
    {
        ingredientProgressRows.Clear();
        var panel = new VisualElement
        {
            name = PanelName,
            pickingMode = PickingMode.Ignore
        };
        panel.style.position = Position.Absolute;
        panel.style.flexDirection = FlexDirection.Column;
        panel.style.paddingLeft = 8f;
        panel.style.paddingRight = 8f;
        panel.style.paddingTop = 6f;
        panel.style.paddingBottom = 6f;
        panel.style.backgroundColor = new Color(0.04f, 0.07f, 0.1f, 0.94f);

        var recipeList = new ScrollView(ScrollViewMode.Vertical)
        {
            name = PanelName + "-recipe-list"
        };
        recipeList.verticalScrollerVisibility = ScrollerVisibility.Auto;
        recipeList.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
        recipeList.contentContainer.style.paddingRight = 16f;
        recipeList.style.flexGrow = 1f;
        recipeList.style.flexShrink = 1f;
        recipeList.style.minHeight = 0f;
        panel.Add(recipeList);

        if (pinnedRecipes.Count == 0)
        {
            var emptyMessage = new Label("No recipes pinned.")
            {
                pickingMode = PickingMode.Ignore
            };
            emptyMessage.style.fontSize = 12f;
            emptyMessage.style.color = new Color(0.72f, 0.78f, 0.83f, 1f);
            recipeList.Add(emptyMessage);
            return panel;
        }

        for (int i = 0; i < pinnedRecipes.Count; i++)
        {
            PinnedRecipeEntry pinnedRecipe = pinnedRecipes[i];
            if (pinnedRecipe == null)
            {
                Debug.LogWarning("[Pinned Recipes] A pinned recipe is unavailable.");
                continue;
            }

            if (i > 0)
            {
                var separator = new VisualElement
                {
                    pickingMode = PickingMode.Ignore
                };
                separator.style.height = 1f;
                separator.style.marginTop = 5f;
                separator.style.marginBottom = 5f;
                separator.style.backgroundColor = new Color(0.46f, 0.56f, 0.64f, 0.7f);
                recipeList.Add(separator);
            }

            if (pinnedRecipe.Recipe == null)
            {
                AddUnavailablePinnedRecipeCard(recipeList, pinnedRecipe);
            }
            else
            {
                AddPinnedRecipeCard(recipeList, pinnedRecipe, atlas);
            }
        }

        return panel;
    }

    private void AddUnavailablePinnedRecipeCard(
        VisualElement recipeList,
        PinnedRecipeEntry pinnedRecipe)
    {
        var row = new VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        row.style.alignItems = Align.Center;
        row.style.marginTop = 3f;
        row.style.marginBottom = 3f;

        var label = new Label("Unavailable recipe: " + pinnedRecipe.RecipeKey)
        {
            pickingMode = PickingMode.Ignore
        };
        label.style.fontSize = 12f;
        label.style.color = new Color(0.72f, 0.78f, 0.83f, 1f);
        label.style.flexGrow = 1f;
        label.style.flexShrink = 1f;
        label.style.minWidth = 0f;
        label.style.whiteSpace = WhiteSpace.Normal;
        row.Add(label);

        if (pinnedRecipe.Count > 1)
        {
            var countLabel = new Label("x" + pinnedRecipe.Count)
            {
                pickingMode = PickingMode.Ignore
            };
            countLabel.style.fontSize = 12f;
            countLabel.style.color = new Color(0.76f, 0.84f, 0.9f, 1f);
            countLabel.style.marginLeft = 4f;
            countLabel.style.flexShrink = 0f;
            row.Add(countLabel);
        }

        var unpinButton = new Button
        {
            text = "Unpin"
        };
        unpinButton.clicked += () =>
            OnUnavailableRecipeUnpinClicked(pinnedRecipe.RecipeKey);
        unpinButton.style.marginLeft = 6f;
        unpinButton.style.flexShrink = 0f;
        row.Add(unpinButton);
        recipeList.Add(row);
    }

    private void AddPinnedRecipeCard(
        VisualElement recipeList,
        PinnedRecipeEntry pinnedRecipe,
        ResearchIconAtlas atlas)
    {
        CraftData recipe = pinnedRecipe.Recipe;
        var outputRow = new VisualElement
        {
            pickingMode = PickingMode.Ignore
        };
        outputRow.style.flexDirection = FlexDirection.Row;
        outputRow.style.alignItems = Align.Center;
        outputRow.style.marginBottom = 4f;

        string machineIconName = string.IsNullOrEmpty(recipe.RecipeSet)
            ? null
            : HandbookManager.GetRecipeSetIcon(recipe.RecipeSet);
        if (!string.IsNullOrEmpty(machineIconName))
        {
            Image machineIcon = CreateItemIcon(
                atlas,
                machineIconName,
                Color.white,
                28f);
            machineIcon.style.marginRight = 4f;
            outputRow.Add(machineIcon);
        }

        outputRow.Add(CreateItemIcon(
            atlas,
            CraftData.GetIconName(recipe),
            CraftData.GetIconColor(recipe),
            38f));

        var outputName = new Label(CraftData.GetName(recipe))
        {
            pickingMode = PickingMode.Ignore
        };
        outputName.style.fontSize = 16f;
        outputName.style.color = Color.white;
        outputName.style.marginLeft = 9f;
        outputName.style.flexGrow = 1f;
        outputName.style.flexShrink = 1f;
        outputName.style.minWidth = 0f;
        outputName.style.whiteSpace = WhiteSpace.NoWrap;
        outputName.style.overflow = Overflow.Hidden;
        outputName.style.textOverflow = TextOverflow.Ellipsis;
        outputRow.Add(outputName);

        string pinCountText = pinnedRecipe.Count > 1
            ? "x" + pinnedRecipe.Count
            : string.Empty;
        if (pinnedRecipe.Count > 0 && recipe.CraftedAmount > 1)
        {
            long totalOutput = (long)recipe.CraftedAmount * pinnedRecipe.Count;
            pinCountText =
                "x" + pinnedRecipe.Count + " (" + totalOutput + " total)";
        }

        var pinCountLabel = new Label(pinCountText)
        {
            pickingMode = PickingMode.Ignore
        };
        pinCountLabel.style.display = pinCountText.Length > 0
            ? DisplayStyle.Flex
            : DisplayStyle.None;
        pinCountLabel.style.fontSize = 12f;
        pinCountLabel.style.color = new Color(0.76f, 0.84f, 0.9f, 1f);
        pinCountLabel.style.marginLeft = 4f;
        pinCountLabel.style.flexShrink = 0f;
        pinCountLabel.style.alignSelf = Align.FlexEnd;
        outputRow.Add(pinCountLabel);
        recipeList.Add(outputRow);

        var divider = new VisualElement
        {
            pickingMode = PickingMode.Ignore
        };
        divider.style.height = 1f;
        divider.style.marginBottom = 3f;
        divider.style.backgroundColor = new Color(0.46f, 0.56f, 0.64f, 0.7f);
        recipeList.Add(divider);

        if (recipe.Costs == null || recipe.Costs.Count == 0)
        {
            Debug.LogWarning("[Pinned Recipes] Recipe " + recipe.Key + " has no handbook components.");
            recipeList.Add(new Label("No components listed."));
            return;
        }

        List<IngredientProgressRow> recipeIngredients =
            BuildIngredientProgressRows(recipe, pinnedRecipe.Count);
        if (recipeIngredients.Count == 0)
        {
            recipeList.Add(new Label("No components listed."));
            return;
        }

        for (int i = 0; i < recipeIngredients.Count; i++)
        {
            IngredientProgressRow ingredient = recipeIngredients[i];
            var componentRow = new VisualElement
            {
                pickingMode = PickingMode.Ignore
            };
            componentRow.style.flexDirection = FlexDirection.Column;
            componentRow.style.marginTop = 2f;

            var componentDetails = new VisualElement
            {
                pickingMode = PickingMode.Ignore
            };
            componentDetails.style.flexDirection = FlexDirection.Row;
            componentDetails.style.alignItems = Align.Center;
            componentDetails.Add(CreateItemIcon(
                atlas,
                CraftData.GetIconName(ingredient.Cost),
                CraftData.GetIconColor(ingredient.Cost),
                28f));

            var componentName = new Label(CraftData.GetName(ingredient.Cost))
            {
                pickingMode = PickingMode.Ignore
            };
            componentName.style.fontSize = 12f;
            componentName.style.color = new Color(0.9f, 0.92f, 0.94f, 1f);
            componentName.style.marginLeft = 8f;
            componentName.style.flexGrow = 1f;
            componentName.style.flexShrink = 1f;
            componentDetails.Add(componentName);

            var countLabel = new Label("N/A/" + ingredient.Required)
            {
                pickingMode = PickingMode.Ignore
            };
            countLabel.style.fontSize = 12f;
            countLabel.style.minWidth = 58f;
            countLabel.style.flexShrink = 0f;
            countLabel.style.color = new Color(0.76f, 0.84f, 0.9f, 1f);
            countLabel.style.unityTextAlign = TextAnchor.MiddleRight;
            componentDetails.Add(countLabel);
            componentRow.Add(componentDetails);

            var progressTrack = new VisualElement
            {
                pickingMode = PickingMode.Ignore
            };
            progressTrack.style.marginLeft = 36f;
            progressTrack.style.marginTop = 1f;
            progressTrack.style.height = 4f;
            progressTrack.style.flexShrink = 0f;
            progressTrack.style.backgroundColor = new Color(0.24f, 0.29f, 0.34f, 1f);

            var progressFill = new VisualElement
            {
                pickingMode = PickingMode.Ignore
            };
            progressFill.style.width = new Length(0f, LengthUnit.Percent);
            progressFill.style.height = new Length(100f, LengthUnit.Percent);
            progressFill.style.backgroundColor = new Color(0.32f, 0.76f, 0.43f, 1f);
            progressTrack.Add(progressFill);
            componentRow.Add(progressTrack);

            recipeList.Add(componentRow);

            ingredient.CountLabel = countLabel;
            ingredient.ProgressTrack = progressTrack;
            ingredient.ProgressFill = progressFill;
            ingredientProgressRows.Add(ingredient);
        }
    }

    private static List<IngredientProgressRow> BuildIngredientProgressRows(
        CraftData recipe,
        int pinCount)
    {
        var rows = new List<IngredientProgressRow>();
        if (recipe.Costs == null)
        {
            return rows;
        }

        for (int i = 0; i < recipe.Costs.Count; i++)
        {
            CraftCost cost = recipe.Costs[i];
            if (cost == null)
            {
                Debug.LogWarning("[Pinned Recipes] The recipe contains a null component; it was omitted.");
                continue;
            }

            if (cost.Amount == 0)
            {
                continue;
            }

            bool hasInventoryType = cost.CubeType > 0 || cost.ItemType != -1;
            IngredientProgressRow row = null;
            if (hasInventoryType)
            {
                for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
                {
                    if (MatchesIngredient(rows[rowIndex], cost))
                    {
                        row = rows[rowIndex];
                        break;
                    }
                }
            }

            if (row == null)
            {
                row = new IngredientProgressRow(cost);
                rows.Add(row);
            }

            ulong scaledAmount = ScaleRequiredAmount((ulong)cost.Amount, pinCount);
            row.Required = AddRequiredAmount(row.Required, scaledAmount);
            if (!row.HasInventoryType)
            {
                Debug.LogWarning(
                    "[Pinned Recipes] Recipe " + recipe.Key +
                    " contains a component without an item or cube type; its count is unavailable.");
            }
        }

        return rows;
    }

    private static ulong ScaleRequiredAmount(ulong amount, int pinCount)
    {
        if (amount == 0 || pinCount <= 0)
        {
            return 0;
        }

        ulong multiplier = (ulong)pinCount;
        return amount > ulong.MaxValue / multiplier
            ? ulong.MaxValue
            : amount * multiplier;
    }

    private static ulong AddRequiredAmount(ulong current, ulong amount)
    {
        return current > ulong.MaxValue - amount
            ? ulong.MaxValue
            : current + amount;
    }

    private static bool MatchesIngredient(IngredientProgressRow row, CraftCost cost)
    {
        bool isCube = cost.CubeType > 0;
        if (row.IsCube != isCube)
        {
            return false;
        }

        return isCube
            ? row.CubeType == cost.CubeType && row.CubeValue == cost.CubeValue
            : row.ItemType == cost.ItemType;
    }

    private void RefreshIngredientProgress()
    {
        Player localPlayer = WorldScript.mLocalPlayer;
        PlayerInventory inventory = localPlayer == null ? null : localPlayer.mInventory;
        if (inventory == null || inventory.maItemInventory == null)
        {
            if (!waitingForInventoryLogged)
            {
                Debug.LogWarning(
                    "[Pinned Recipes] The local player's inventory is unavailable; ingredient counts are not shown.");
                waitingForInventoryLogged = true;
            }

            for (int i = 0; i < ingredientProgressRows.Count; i++)
            {
                SetIngredientUnavailable(ingredientProgressRows[i]);
            }

            return;
        }

        waitingForInventoryLogged = false;
        var inventoryAllocations = new List<IngredientInventoryAllocation>();
        for (int i = 0; i < ingredientProgressRows.Count; i++)
        {
            IngredientProgressRow ingredient = ingredientProgressRows[i];
            if (!ingredient.HasInventoryType)
            {
                SetIngredientUnavailable(ingredient);
                continue;
            }

            IngredientInventoryAllocation allocation = null;
            for (int allocationIndex = 0; allocationIndex < inventoryAllocations.Count; allocationIndex++)
            {
                if (inventoryAllocations[allocationIndex].Matches(ingredient))
                {
                    allocation = inventoryAllocations[allocationIndex];
                    break;
                }
            }

            if (allocation == null)
            {
                int owned = ingredient.IsCube
                    ? inventory.GetCubeTypeCountValue(ingredient.CubeType, ingredient.CubeValue)
                    : inventory.GetItemCount(ingredient.ItemType);
                if (owned < 0)
                {
                    Debug.LogWarning(
                        "[Pinned Recipes] The player inventory returned a negative count for " +
                        CraftData.GetName(ingredient.Cost) + ".");
                    SetIngredientUnavailable(ingredient);
                    continue;
                }

                allocation = new IngredientInventoryAllocation(ingredient, owned);
                inventoryAllocations.Add(allocation);
            }

            ulong fulfilled = Math.Min((ulong)allocation.Remaining, ingredient.Required);
            allocation.Remaining -= (int)fulfilled;
            ingredient.CountLabel.text = fulfilled + "/" + ingredient.Required;
            ingredient.ProgressTrack.style.display = DisplayStyle.Flex;

            float progress = ingredient.Required == 0
                ? 0f
                : Mathf.Clamp01((float)fulfilled / (float)ingredient.Required);
            ingredient.ProgressFill.style.width =
                new Length(progress * 100f, LengthUnit.Percent);
        }
    }

    private static void SetIngredientUnavailable(IngredientProgressRow ingredient)
    {
        ingredient.CountLabel.text = "N/A/" + ingredient.Required;
        ingredient.ProgressTrack.style.display = DisplayStyle.None;
        ingredient.ProgressFill.style.width = new Length(0f, LengthUnit.Percent);
    }

    private static Image CreateItemIcon(
        ResearchIconAtlas atlas,
        string iconName,
        Color tint,
        float size)
    {
        var image = new Image
        {
            pickingMode = PickingMode.Ignore
        };
        image.style.width = size;
        image.style.height = size;
        image.style.flexShrink = 0f;

        if (atlas == null)
        {
            return image;
        }

        if (string.IsNullOrEmpty(iconName))
        {
            Debug.LogWarning("[Pinned Recipes] A recipe item has no handbook icon key.");
            return image;
        }

        atlas.Resolve(iconName, out Texture2D texture, out Rect uv);
        if (texture == null)
        {
            Debug.LogWarning("[Pinned Recipes] The handbook icon atlas returned no texture for " + iconName + ".");
            return image;
        }

        image.image = texture;
        image.uv = uv;
        image.tintColor = tint;
        return image;
    }

    private void OnDestroy()
    {
        DetachManufacturingCollectAction();
        if (pendingManufacturingCollections.Count > 0)
        {
            Debug.LogWarning(
                "[Pinned Recipes] " + pendingManufacturingCollections.Count +
                " output collection(s) were not confirmed before shutdown; pins were not decremented.");
            pendingManufacturingCollections.Clear();
        }

        DetachCraftingButton();
        DetachHandbookActions();
        DetachPanel();
    }

    private void DetachPanel()
    {
        if (panel != null)
        {
            panel.RemoveFromHierarchy();
        }

        panel = null;
        panelIconAtlas = null;
        attachedRoot = null;
        attachedMissionStack = null;
        ingredientProgressRows.Clear();
        waitingForInventoryLogged = false;
    }

    private sealed class IngredientProgressRow
    {
        public readonly CraftCost Cost;
        public readonly bool IsCube;
        public readonly bool HasInventoryType;
        public readonly int ItemType;
        public readonly ushort CubeType;
        public readonly ushort CubeValue;
        public ulong Required;
        public Label CountLabel;
        public VisualElement ProgressTrack;
        public VisualElement ProgressFill;

        public IngredientProgressRow(CraftCost cost)
        {
            Cost = cost;
            IsCube = cost.CubeType > 0;
            HasInventoryType = IsCube || cost.ItemType != -1;
            ItemType = cost.ItemType;
            CubeType = cost.CubeType;
            CubeValue = cost.CubeValue;
        }
    }

    private sealed class IngredientInventoryAllocation
    {
        private readonly bool isCube;
        private readonly int itemType;
        private readonly ushort cubeType;
        private readonly ushort cubeValue;

        public int Remaining;

        public IngredientInventoryAllocation(IngredientProgressRow ingredient, int available)
        {
            isCube = ingredient.IsCube;
            itemType = ingredient.ItemType;
            cubeType = ingredient.CubeType;
            cubeValue = ingredient.CubeValue;
            Remaining = available;
        }

        public bool Matches(IngredientProgressRow ingredient)
        {
            if (isCube != ingredient.IsCube)
            {
                return false;
            }

            return isCube
                ? cubeType == ingredient.CubeType && cubeValue == ingredient.CubeValue
                : itemType == ingredient.ItemType;
        }
    }

    [Serializable]
    private sealed class PinnedRecipeState
    {
        public int schemaVersion;
        public List<PersistedPinnedRecipe> entries;
    }

    [Serializable]
    private sealed class PersistedPinnedRecipe
    {
        public string recipeKey;
        public int count;
    }

    private sealed class PinnedRecipeEntry
    {
        public readonly string RecipeKey;
        public CraftData Recipe;
        public int Count;

        public PinnedRecipeEntry(string recipeKey, CraftData recipe, int count)
        {
            RecipeKey = recipeKey;
            Recipe = recipe;
            Count = count;
        }
    }

    private sealed class ManufacturingOutputCollection
    {
        public readonly ManufacturingPlant Plant;
        public readonly ItemBase Output;
        public readonly int OutputQuantity;
        public readonly CraftData Recipe;
        public readonly int CraftBatches;
        public readonly int InventoryQuantityBefore;
        public float TimeWaiting;

        public ManufacturingOutputCollection(
            ManufacturingPlant plant,
            ItemBase output,
            int outputQuantity,
            CraftData recipe,
            int craftBatches,
            int inventoryQuantityBefore)
        {
            Plant = plant;
            Output = output;
            OutputQuantity = outputQuantity;
            Recipe = recipe;
            CraftBatches = craftBatches;
            InventoryQuantityBefore = inventoryQuantityBefore;
        }
    }

    private sealed class HandbookRecipePageTarget
    {
        public readonly VisualElement Section;
        public readonly Label Heading;

        public HandbookRecipePageTarget(VisualElement section, Label heading)
        {
            Section = section;
            Heading = heading;
        }
    }

    private sealed class HandbookRecipeActionRow
    {
        public readonly CraftData Recipe;
        public readonly VisualElement Section;
        public readonly Label Heading;
        public readonly VisualElement ActionRow;
        public readonly Button PinButton;
        public readonly Button UnpinButton;

        public HandbookRecipeActionRow(
            CraftData recipe,
            VisualElement section,
            Label heading,
            VisualElement actionRow,
            Button pinButton,
            Button unpinButton)
        {
            Recipe = recipe;
            Section = section;
            Heading = heading;
            ActionRow = actionRow;
            PinButton = pinButton;
            UnpinButton = unpinButton;
        }
    }
}

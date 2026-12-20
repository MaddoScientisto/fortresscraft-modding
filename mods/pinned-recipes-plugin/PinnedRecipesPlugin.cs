using UnityEngine;
using UnityEngine.UIElements;

public sealed class PinnedRecipesPlugin : FortressCraftMod
{
    private const float HudScanIntervalSeconds = 0.5f;
    private const string MissionStatusDocumentObjectName = "Mission Status (Toolkit)";
    private const string MissionStackName = "mission-stack";
    private const string PanelName = "maddoscientisto-pinned-recipes-panel";
    private const string PreviewRecipeSetId = "Manufacturer";
    private const string PreviewRecipeKey = "hopperlog";
    private const float PanelMaximumWidth = 380f;
    private const float PanelGap = 6f;

    private VisualElement attachedRoot;
    private VisualElement attachedMissionStack;
    private VisualElement panel;
    private CraftData panelRecipe;
    private ResearchIconAtlas panelIconAtlas;
    private CraftData previewRecipe;
    private ResearchIconAtlas iconAtlas;
    private float scanCountdown;
    private bool waitingForMissionListLogged;
    private bool waitingForMissionRowsLogged;
    private bool waitingForPreviewRecipeLogged;
    private bool waitingForIconAtlasLogged;

    public override ModRegistrationData Register()
    {
        ModRegistrationData registration = base.Register();
        Debug.Log("[Pinned Recipes] Plugin registered; waiting for the chapter mission list.");
        return registration;
    }

    private void Update()
    {
        scanCountdown -= Time.unscaledDeltaTime;
        if (scanCountdown > 0f)
        {
            return;
        }

        scanCountdown = HudScanIntervalSeconds;
        AttachToMissionList();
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

        if (!TryLoadPreviewData())
        {
            if (panel != null)
            {
                panel.style.display = DisplayStyle.None;
            }

            return;
        }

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

        if (panel == null || panelRecipe != previewRecipe || panelIconAtlas != iconAtlas)
        {
            if (panel != null)
            {
                panel.RemoveFromHierarchy();
            }

            panel = CreatePanel(previewRecipe, iconAtlas);
            panelRecipe = previewRecipe;
            panelIconAtlas = iconAtlas;
        }

        if (panel.parent != root)
        {
            panel.RemoveFromHierarchy();
            root.Add(panel);
        }

        panel.style.display = DisplayStyle.Flex;
        PositionPanel(root, panel, missionBounds);
    }

    private bool TryLoadPreviewData()
    {
        if (previewRecipe == null)
        {
            var recipes = CraftData.GetRecipesForSet(PreviewRecipeSetId);
            if (recipes != null)
            {
                for (int i = 0; i < recipes.Count; i++)
                {
                    if (recipes[i] != null && recipes[i].Key == PreviewRecipeKey)
                    {
                        previewRecipe = recipes[i];
                        Debug.Log("[Pinned Recipes] Resolved recipe " + previewRecipe.Key + ".");
                        break;
                    }
                }
            }
        }

        if (iconAtlas == null)
        {
            iconAtlas = Resources.Load<ResearchIconAtlas>("ResearchIconAtlas");
        }

        if (previewRecipe == null)
        {
            if (!waitingForPreviewRecipeLogged)
            {
                Debug.LogWarning(
                    "[Pinned Recipes] Waiting for recipe key " + PreviewRecipeKey +
                    " in recipe set ID " + PreviewRecipeSetId + ".");
                waitingForPreviewRecipeLogged = true;
            }

            return false;
        }

        waitingForPreviewRecipeLogged = false;
        if (iconAtlas == null && !waitingForIconAtlasLogged)
        {
            Debug.LogWarning("[Pinned Recipes] Handbook icon atlas is unavailable; showing recipe names without icons.");
            waitingForIconAtlasLogged = true;
        }
        else if (iconAtlas != null)
        {
            waitingForIconAtlasLogged = false;
        }

        return true;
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

        panel.style.position = Position.Absolute;
        panel.style.left = left;
        panel.style.top = Mathf.Max(bottomLeft.y, bottomRight.y) + PanelGap;
        panel.style.width = width;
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

    private static VisualElement CreatePanel(CraftData recipe, ResearchIconAtlas atlas)
    {
        var panel = new VisualElement
        {
            name = PanelName,
            pickingMode = PickingMode.Ignore
        };
        panel.style.position = Position.Absolute;
        panel.style.flexDirection = FlexDirection.Column;
        panel.style.paddingLeft = 10f;
        panel.style.paddingRight = 10f;
        panel.style.paddingTop = 8f;
        panel.style.paddingBottom = 8f;
        panel.style.backgroundColor = new Color(0.04f, 0.07f, 0.1f, 0.94f);

        var heading = new Label("Pinned Recipes")
        {
            pickingMode = PickingMode.Ignore
        };
        heading.style.fontSize = 13f;
        heading.style.color = new Color(0.76f, 0.84f, 0.9f, 1f);
        heading.style.marginBottom = 6f;
        panel.Add(heading);

        var outputRow = new VisualElement
        {
            pickingMode = PickingMode.Ignore,
            name = PanelName + "-output"
        };
        outputRow.style.flexDirection = FlexDirection.Row;
        outputRow.style.alignItems = Align.Center;
        outputRow.style.marginBottom = 6f;
        outputRow.Add(CreateItemIcon(
            atlas,
            CraftData.GetIconName(recipe),
            CraftData.GetIconColor(recipe),
            42f));

        var outputName = new Label(CraftData.GetName(recipe))
        {
            pickingMode = PickingMode.Ignore
        };
        outputName.style.fontSize = 17f;
        outputName.style.color = Color.white;
        outputName.style.marginLeft = 9f;
        outputRow.Add(outputName);
        panel.Add(outputRow);

        var divider = new VisualElement
        {
            pickingMode = PickingMode.Ignore
        };
        divider.style.height = 1f;
        divider.style.marginBottom = 5f;
        divider.style.backgroundColor = new Color(0.46f, 0.56f, 0.64f, 0.7f);
        panel.Add(divider);

        var componentsHeading = new Label("Components")
        {
            pickingMode = PickingMode.Ignore
        };
        componentsHeading.style.fontSize = 12f;
        componentsHeading.style.color = new Color(0.86f, 0.89f, 0.92f, 1f);
        componentsHeading.style.marginBottom = 2f;
        panel.Add(componentsHeading);

        if (recipe.Costs == null || recipe.Costs.Count == 0)
        {
            Debug.LogWarning("[Pinned Recipes] The Logistics Hopper recipe has no handbook components.");
            panel.Add(new Label("No components listed."));
            return panel;
        }

        for (int i = 0; i < recipe.Costs.Count; i++)
        {
            CraftCost cost = recipe.Costs[i];
            var componentRow = new VisualElement
            {
                pickingMode = PickingMode.Ignore
            };
            componentRow.style.flexDirection = FlexDirection.Row;
            componentRow.style.alignItems = Align.Center;
            componentRow.style.marginTop = 3f;
            componentRow.Add(CreateItemIcon(
                atlas,
                CraftData.GetIconName(cost),
                CraftData.GetIconColor(cost),
                28f));

            var componentName = new Label(
                cost.Amount + " x " + CraftData.GetName(cost))
            {
                pickingMode = PickingMode.Ignore
            };
            componentName.style.fontSize = 13f;
            componentName.style.color = new Color(0.9f, 0.92f, 0.94f, 1f);
            componentName.style.marginLeft = 8f;
            componentRow.Add(componentName);
            panel.Add(componentRow);
        }

        return panel;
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
        DetachPanel();
    }

    private void DetachPanel()
    {
        if (panel != null)
        {
            panel.RemoveFromHierarchy();
        }

        panel = null;
        panelRecipe = null;
        panelIconAtlas = null;
        attachedRoot = null;
        attachedMissionStack = null;
    }
}

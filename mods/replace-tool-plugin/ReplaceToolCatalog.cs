using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

internal sealed class ReplaceToolOption
{
    internal readonly ushort CubeType;
    internal readonly ushort CubeValue;
    internal readonly string TerrainKey;
    internal readonly string Name;
    internal readonly CraftData Recipe;
    internal readonly long PasteCost;
    internal readonly Texture2D AtlasTexture;
    internal readonly Rect IconUV;
    internal readonly bool HasIcon;

    internal ReplaceToolOption(
        ushort cubeType,
        ushort cubeValue,
        string terrainKey,
        string name,
        CraftData recipe,
        long pasteCost,
        Texture2D atlasTexture,
        Rect iconUV,
        bool hasIcon)
    {
        CubeType = cubeType;
        CubeValue = cubeValue;
        TerrainKey = terrainKey;
        Name = name;
        Recipe = recipe;
        PasteCost = pasteCost;
        AtlasTexture = atlasTexture;
        IconUV = iconUV;
        HasIcon = hasIcon;
    }
}

internal static class ReplaceToolCatalog
{
    internal const string ConstructionPasteKey = "ConstructionPaste";
    private const string ResearchIconAtlasResourceName = "ResearchIconAtlas";
    private static readonly BindingFlags EntryFieldFlags = BindingFlags.Instance | BindingFlags.Public;

    internal static bool TryBuild(
        Player player,
        out List<ReplaceToolOption> options,
        out string warning,
        out string error)
    {
        options = new List<ReplaceToolOption>();
        warning = null;
        error = null;

        if (player == null)
        {
            error = "The local player is unavailable.";
            return false;
        }

        if (TerrainData.mEntries == null
            || CraftingManager.instance == null
            || BuildPermissionScript.instance == null)
        {
            error = "Phoenix terrain, recipe, or build-permission data is unavailable.";
            return false;
        }

        List<string> warnings = new List<string>();
        if (!TryLoadIconAtlas(
                out Texture2D atlasTexture,
                out Dictionary<string, Rect> iconUVs,
                out string atlasError))
        {
            atlasTexture = null;
            iconUVs = new Dictionary<string, Rect>(StringComparer.Ordinal);
            warnings.Add($"Cosmetic icons are unavailable; the picker will show names only. {atlasError}");
        }

        Dictionary<long, List<ReplaceToolOption>> optionsByCube =
            new Dictionary<long, List<ReplaceToolOption>>();
        foreach (TerrainDataEntry entry in TerrainData.mEntries)
        {
            if (!IsEligibleTerrainEntry(entry))
            {
                continue;
            }

            List<CraftData> recipes = CraftingManager.GetMatchingResultRecipes(player, entry.Key);
            if (recipes == null)
            {
                continue;
            }

            foreach (CraftData recipe in recipes)
            {
                if (recipe == null
                    || recipe.CraftableCubeType != entry.CubeType
                    || !recipe.CanCraftAnywhere
                    || !TryGetPasteCost(recipe, out long pasteCost))
                {
                    continue;
                }

                ushort cubeValue = recipe.CraftableCubeValue;
                BuildPermissionScript permissions = BuildPermissionScript.instance;
                if (!permissions.CanIDelete(entry.CubeType, cubeValue)
                    || !permissions.CanIBuild(entry.CubeType, cubeValue, false))
                {
                    continue;
                }

                string name = TerrainData.GetNameForValue(entry.CubeType, cubeValue);
                if (string.IsNullOrWhiteSpace(name))
                {
                    name = string.IsNullOrWhiteSpace(entry.Name) ? entry.Key : entry.Name;
                }

                string iconName = TerrainData.GetIconNameForValue(entry.CubeType, cubeValue);
                if (string.IsNullOrWhiteSpace(iconName))
                {
                    iconName = entry.IconName;
                }

                Rect iconUV = default(Rect);
                bool hasIcon = !string.IsNullOrWhiteSpace(iconName)
                    && iconUVs.TryGetValue(iconName, out iconUV);
                if (!hasIcon)
                {
                    iconUV = default(Rect);
                }

                var option = new ReplaceToolOption(
                    entry.CubeType,
                    cubeValue,
                    entry.Key,
                    name,
                    recipe,
                    pasteCost,
                    atlasTexture,
                    iconUV,
                    hasIcon);

                long cubeKey = GetCubeKey(entry.CubeType, cubeValue);
                if (!optionsByCube.TryGetValue(cubeKey, out List<ReplaceToolOption> matchingOptions))
                {
                    matchingOptions = new List<ReplaceToolOption>();
                    optionsByCube.Add(cubeKey, matchingOptions);
                }

                matchingOptions.Add(option);
            }
        }

        foreach (KeyValuePair<long, List<ReplaceToolOption>> pair in optionsByCube)
        {
            List<ReplaceToolOption> matchingOptions = pair.Value;
            long[] costs = matchingOptions
                .Select(option => option.PasteCost)
                .Distinct()
                .Take(2)
                .ToArray();
            if (costs.Length > 1)
            {
                warnings.Add(
                    $"Skipped terrain cube {matchingOptions[0].CubeType}:{matchingOptions[0].CubeValue} "
                    + "because its paste-only placement recipes have conflicting costs.");
                continue;
            }

            ReplaceToolOption selectedRecipe = matchingOptions
                .OrderBy(option => option.Recipe.Key, StringComparer.OrdinalIgnoreCase)
                .First();
            options.Add(selectedRecipe);
        }

        options.Sort(CompareOptions);
        if (options.Count == 0)
        {
            error = "No eligible Decoration blocks with a field-craftable Construction Paste-only recipe were found.";
            warning = JoinWarnings(warnings);
            return false;
        }

        warning = JoinWarnings(warnings);
        return true;
    }

    private static bool IsEligibleTerrainEntry(TerrainDataEntry entry)
    {
        return entry != null
            && entry.CubeType != 0
            && !string.IsNullOrWhiteSpace(entry.Key)
            && !entry.Hidden
            && entry.Category == MaterialCategories.Decoration
            && !entry.hasEntity
            && !entry.isMultiBlockMachine
            && !TerrainData.hasEntity(entry.CubeType)
            && !BuildPermissionScript.IsResource(entry.CubeType)
            && !CubeHelper.IsMultiBlockMachine(entry.CubeType);
    }

    private static bool TryGetPasteCost(CraftData recipe, out long pasteCost)
    {
        pasteCost = 0;
        if (recipe.Costs == null || recipe.Costs.Count == 0)
        {
            return false;
        }

        foreach (CraftCost cost in recipe.Costs)
        {
            if (cost == null || cost.Key != ConstructionPasteKey || cost.Amount <= 0)
            {
                return false;
            }

            pasteCost += cost.Amount;
        }

        return pasteCost > 0;
    }

    private static bool TryLoadIconAtlas(
        out Texture2D texture,
        out Dictionary<string, Rect> iconUVs,
        out string error)
    {
        texture = null;
        iconUVs = new Dictionary<string, Rect>(StringComparer.Ordinal);

        ResearchIconAtlas atlas = Resources.Load<ResearchIconAtlas>(ResearchIconAtlasResourceName);
        if (atlas == null)
        {
            error = "The ResearchIconAtlas resource could not be loaded.";
            return false;
        }

        if (atlas.Texture == null)
        {
            error = "The ResearchIconAtlas has no texture.";
            return false;
        }

        Array entries = atlas.Entries;
        if (entries == null || entries.Length == 0)
        {
            error = "The ResearchIconAtlas has no entries.";
            return false;
        }

        Type entryType = entries.GetType().GetElementType();
        FieldInfo nameField = entryType?.GetField("Name", EntryFieldFlags);
        FieldInfo uvField = entryType?.GetField("UV", EntryFieldFlags);
        if (nameField == null || uvField == null)
        {
            error = "ResearchIconAtlas.Entry.Name or Entry.UV is unavailable.";
            return false;
        }

        for (int i = 0; i < entries.Length; i++)
        {
            object entry = entries.GetValue(i);
            if (entry == null)
            {
                continue;
            }

            string name = nameField.GetValue(entry) as string;
            if (string.IsNullOrWhiteSpace(name) || iconUVs.ContainsKey(name))
            {
                continue;
            }

            if (uvField.GetValue(entry) is Rect uv && IsUsableUV(uv))
            {
                iconUVs.Add(name, uv);
            }
        }

        if (iconUVs.Count == 0)
        {
            error = "The ResearchIconAtlas contains no usable named icon entries.";
            return false;
        }

        texture = atlas.Texture;
        error = null;
        return true;
    }

    private static bool IsUsableUV(Rect uv)
    {
        return uv.width > 0f
            && uv.height > 0f
            && IsFinite(uv.xMin)
            && IsFinite(uv.yMin)
            && IsFinite(uv.xMax)
            && IsFinite(uv.yMax)
            && uv.xMin >= 0f
            && uv.yMin >= 0f
            && uv.xMax <= 1f
            && uv.yMax <= 1f;
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }

    private static long GetCubeKey(ushort cubeType, ushort cubeValue)
    {
        return ((long)cubeType << 16) | cubeValue;
    }

    private static int CompareOptions(ReplaceToolOption left, ReplaceToolOption right)
    {
        int comparison = StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name);
        if (comparison != 0)
        {
            return comparison;
        }

        comparison = left.CubeType.CompareTo(right.CubeType);
        return comparison != 0 ? comparison : left.CubeValue.CompareTo(right.CubeValue);
    }

    private static string JoinWarnings(List<string> warnings)
    {
        return warnings.Count == 0 ? null : string.Join(" ", warnings);
    }
}

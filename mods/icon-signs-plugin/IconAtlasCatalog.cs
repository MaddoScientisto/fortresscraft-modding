using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

internal static class IconAtlasCatalog
{
    private const string ResourceName = "ResearchIconAtlas";
    private static readonly BindingFlags EntryFieldFlags = BindingFlags.Instance | BindingFlags.Public;

    private static ResearchIconAtlas mAtlas;
    private static IReadOnlyList<string> mIconNames;
    private static Dictionary<string, Rect> mUvByName;
    private static float mNextLoadAttempt;
    private static string mLastLoadError;

    public static Texture2D Texture => mAtlas == null ? null : mAtlas.Texture;

    public static bool TryGetIconNames(out IReadOnlyList<string> names, out string error)
    {
        if (!EnsureLoaded(out error))
        {
            names = Array.Empty<string>();
            return false;
        }

        names = mIconNames;
        return true;
    }

    public static bool TryGetUV(string name, out Rect uv, out string error)
    {
        uv = default(Rect);
        if (string.IsNullOrEmpty(name))
        {
            error = "The icon key is empty.";
            return false;
        }

        if (!EnsureLoaded(out error))
        {
            return false;
        }

        if (mUvByName.TryGetValue(name, out uv))
        {
            error = null;
            return true;
        }

        error = $"Icon key '{name}' is not present in the loaded atlas.";
        return false;
    }

    private static bool EnsureLoaded(out string error)
    {
        if (mAtlas != null && mAtlas.Texture != null && mIconNames != null && mUvByName != null)
        {
            error = null;
            return true;
        }

        if (Time.time < mNextLoadAttempt)
        {
            error = mLastLoadError ?? "The icon atlas is not ready yet.";
            return false;
        }

        mNextLoadAttempt = Time.time + 2f;
        ResearchIconAtlas atlas = Resources.Load<ResearchIconAtlas>(ResourceName);
        if (atlas == null)
        {
            return Fail("The ResearchIconAtlas resource could not be loaded.", out error);
        }

        if (atlas.Texture == null)
        {
            return Fail("The ResearchIconAtlas has no texture.", out error);
        }

        Array entries = atlas.Entries;
        if (entries == null || entries.Length == 0)
        {
            return Fail("The ResearchIconAtlas has no entries.", out error);
        }

        Type entryType = entries.GetType().GetElementType();
        FieldInfo nameField = entryType?.GetField("Name", EntryFieldFlags);
        FieldInfo uvField = entryType?.GetField("UV", EntryFieldFlags);
        if (nameField == null || uvField == null)
        {
            return Fail("ResearchIconAtlas.Entry.Name or Entry.UV is unavailable.", out error);
        }

        List<string> names = new List<string>();
        Dictionary<string, Rect> uvByName = new Dictionary<string, Rect>(StringComparer.Ordinal);
        for (int i = 0; i < entries.Length; i++)
        {
            object entry = entries.GetValue(i);
            if (entry == null)
            {
                continue;
            }

            string name = nameField.GetValue(entry) as string;
            if (string.IsNullOrWhiteSpace(name) || uvByName.ContainsKey(name))
            {
                continue;
            }

            object uvValue = uvField.GetValue(entry);
            if (!(uvValue is Rect uv) || !IsUsableUV(uv))
            {
                continue;
            }

            uvByName.Add(name, uv);
            names.Add(name);
        }

        if (names.Count == 0)
        {
            return Fail("The ResearchIconAtlas contains no usable named icon entries.", out error);
        }

        names.Sort(CompareNames);
        mAtlas = atlas;
        mIconNames = names.AsReadOnly();
        mUvByName = uvByName;
        mLastLoadError = null;
        mNextLoadAttempt = 0f;
        error = null;
        return true;
    }

    private static bool Fail(string message, out string error)
    {
        mLastLoadError = message;
        error = message;
        return false;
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

    private static int CompareNames(string left, string right)
    {
        int comparison = StringComparer.OrdinalIgnoreCase.Compare(left, right);
        return comparison != 0 ? comparison : StringComparer.Ordinal.Compare(left, right);
    }
}

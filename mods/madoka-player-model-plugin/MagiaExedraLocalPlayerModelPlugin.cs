using System;
using System.IO;
using System.Reflection;
using UnityEngine;

public sealed class MagiaExedraLocalPlayerModelPlugin : FortressCraftMod
{
    private const string BundleRelativePath = "AssetBundles/exedra_local_avatar";
    private const string PrefabAssetName = "Space_01";
    private const float ScanIntervalSeconds = 0.5f;
    private const float FailedInstallRetrySeconds = 5f;

    private AssetBundle _assetBundle;
    private GameObject _replacementPrefab;
    private Type _localPlayerType;
    private FieldInfo _shoulderAvatarField;
    private FieldInfo _shoulderMotionField;
    private FieldInfo _avatarHolderField;
    private MethodInfo _createMotionMethod;
    private MethodInfo _disposeMotionMethod;
    private Component _installedPlayer;
    private Component _installedAvatar;
    private GameObject _replacementInstance;
    private object _originalMotion;
    private object _installedMotion;
    private RendererState[] _originalRendererStates;
    private bool _ready;
    private float _nextScanTime;

    private void Start()
    {
        InitializeReflectionBridge();
        LoadCharacterBundle();
        _ready = true;
        Debug.Log("[Magia Exedra Player Model] Loaded the local character bundle.");
    }

    private void Update()
    {
        if (!_ready || Time.unscaledTime < _nextScanTime)
        {
            return;
        }

        _nextScanTime = Time.unscaledTime + ScanIntervalSeconds;
        var player = UnityEngine.Object.FindFirstObjectByType(_localPlayerType) as Component;
        if (player == null)
        {
            CleanupInstalled(true, null);
            return;
        }

        var avatar = _shoulderAvatarField.GetValue(player) as Component;
        var motion = _shoulderMotionField.GetValue(player);
        if (avatar == null || motion == null)
        {
            if (_installedMotion != null)
            {
                CleanupInstalled(true, motion);
            }

            return;
        }

        if (ReferenceEquals(player, _installedPlayer)
            && ReferenceEquals(avatar, _installedAvatar)
            && ReferenceEquals(motion, _installedMotion))
        {
            return;
        }

        if (ReferenceEquals(player, _installedPlayer)
            && ReferenceEquals(motion, _installedMotion))
        {
            return;
        }

        CleanupInstalled(false, motion);
        InstallReplacement(player, avatar, motion);
    }

    private void OnDestroy()
    {
        CleanupInstalled(true, null);
        if (_assetBundle != null)
        {
            _assetBundle.Unload(false);
            _assetBundle = null;
        }
    }

    private void InitializeReflectionBridge()
    {
        var gameAssembly = typeof(FortressCraftMod).Assembly;
        _localPlayerType = gameAssembly.GetType("LocalPlayerScript", true);
        var networkPlayerType = gameAssembly.GetType("NetworkPlayerScript", true);
        var motionType = gameAssembly.GetType("ShoulderAvatarMotion", true);

        _shoulderAvatarField = RequireField(_localPlayerType, "shoulderAvatar");
        _shoulderMotionField = RequireField(_localPlayerType, "shoulderMotion");
        _avatarHolderField = RequireField(networkPlayerType, "AvatarHolder");
        _createMotionMethod = motionType.GetMethod(
            "Create",
            BindingFlags.Static | BindingFlags.NonPublic,
            null,
            new[] { typeof(Animation) },
            null);
        _disposeMotionMethod = motionType.GetMethod(
            "Dispose",
            BindingFlags.Instance | BindingFlags.Public,
            null,
            Type.EmptyTypes,
            null);

        if (_createMotionMethod == null)
        {
            throw new MissingMethodException(motionType.FullName, "Create(Animation)");
        }

        if (_disposeMotionMethod == null)
        {
            throw new MissingMethodException(motionType.FullName, "Dispose()");
        }
    }

    private static FieldInfo RequireField(Type declaringType, string fieldName)
    {
        var field = declaringType.GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (field == null)
        {
            throw new MissingFieldException(declaringType.FullName, fieldName);
        }

        return field;
    }

    private void LoadCharacterBundle()
    {
        var pluginPath = Assembly.GetExecutingAssembly().Location;
        var packageDirectory = Path.GetDirectoryName(pluginPath);
        if (string.IsNullOrEmpty(packageDirectory))
        {
            throw new InvalidOperationException("Could not determine the mod package directory from the plugin path.");
        }

        var bundlePath = Path.Combine(packageDirectory, BundleRelativePath);
        _assetBundle = AssetBundle.LoadFromFile(bundlePath);
        if (_assetBundle == null)
        {
            throw new InvalidOperationException($"Could not load the character AssetBundle at {bundlePath}.");
        }

        _replacementPrefab = _assetBundle.LoadAsset<GameObject>(PrefabAssetName);
        if (_replacementPrefab == null || _replacementPrefab.GetComponent<Animation>() == null)
        {
            throw new InvalidOperationException(
                $"The character AssetBundle does not contain the expected {PrefabAssetName} prefab.");
        }
    }

    private void InstallReplacement(Component player, Component avatar, object originalMotion)
    {
        var originalSpace = _avatarHolderField.GetValue(avatar) as Transform;
        if (originalSpace == null)
        {
            throw new InvalidOperationException("The local shoulder avatar has no AvatarHolder transform.");
        }

        var instance = UnityEngine.Object.Instantiate(_replacementPrefab);
        instance.name = "Magia Exedra Local Avatar";
        instance.transform.SetParent(originalSpace.parent, false);
        instance.transform.localPosition = originalSpace.localPosition;
        instance.transform.localRotation = originalSpace.localRotation;
        instance.transform.localScale = originalSpace.localScale;

        var animation = instance.GetComponent<Animation>();
        if (animation == null)
        {
            UnityEngine.Object.Destroy(instance);
            throw new InvalidOperationException("The loaded Space_01 prefab has no Animation component.");
        }

        object newMotion;
        try
        {
            newMotion = _createMotionMethod.Invoke(null, new object[] { animation });
        }
        catch (TargetInvocationException exception)
        {
            UnityEngine.Object.Destroy(instance);
            Debug.LogException(exception.InnerException ?? exception);
            _nextScanTime = Time.unscaledTime + FailedInstallRetrySeconds;
            return;
        }

        if (newMotion == null)
        {
            UnityEngine.Object.Destroy(instance);
            Debug.LogError(
                "[Magia Exedra Player Model] Phoenix returned no shoulder motion graph; " +
                "check the Player.log for the missing rig path or baked clip.");
            _nextScanTime = Time.unscaledTime + FailedInstallRetrySeconds;
            return;
        }

        var originalRenderers = originalSpace.GetComponentsInChildren<Renderer>(true);
        var rendererStates = new RendererState[originalRenderers.Length];
        for (var index = 0; index < originalRenderers.Length; index++)
        {
            rendererStates[index] = new RendererState(originalRenderers[index], originalRenderers[index].enabled);
            originalRenderers[index].enabled = false;
        }

        _shoulderMotionField.SetValue(player, newMotion);
        _installedPlayer = player;
        _installedAvatar = avatar;
        _replacementInstance = instance;
        _originalMotion = originalMotion;
        _installedMotion = newMotion;
        _originalRendererStates = rendererStates;
        Debug.Log("[Magia Exedra Player Model] Replaced the local shoulder avatar.");
    }

    private void CleanupInstalled(bool restoreOriginalMotion, object activeMotion)
    {
        if (_installedMotion == null)
        {
            return;
        }

        if (_installedPlayer != null
            && ReferenceEquals(_shoulderMotionField.GetValue(_installedPlayer), _installedMotion))
        {
            _shoulderMotionField.SetValue(_installedPlayer, _originalMotion);
        }

        if (_originalRendererStates != null)
        {
            foreach (var state in _originalRendererStates)
            {
                if (state.Renderer != null)
                {
                    state.Renderer.enabled = state.Enabled;
                }
            }
        }

        _disposeMotionMethod.Invoke(_installedMotion, null);
        if (!restoreOriginalMotion
            && _originalMotion != null
            && !ReferenceEquals(_originalMotion, activeMotion))
        {
            _disposeMotionMethod.Invoke(_originalMotion, null);
        }

        if (_replacementInstance != null)
        {
            UnityEngine.Object.Destroy(_replacementInstance);
        }

        _installedPlayer = null;
        _installedAvatar = null;
        _replacementInstance = null;
        _originalMotion = null;
        _installedMotion = null;
        _originalRendererStates = null;
    }

    private readonly struct RendererState
    {
        public RendererState(Renderer renderer, bool enabled)
        {
            Renderer = renderer;
            Enabled = enabled;
        }

        public Renderer Renderer { get; }
        public bool Enabled { get; }
    }
}

using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

public sealed class GliderPlugin : FortressCraftMod
{
    private const string GliderKey = "MaddoScientisto.Glider";

    public override ModRegistrationData Register()
    {
        ModRegistrationData registration = base.Register();
        int gliderItemId = ItemEntry.GetIDFromKey(GliderKey, true);
        if (gliderItemId < 0)
        {
            throw new InvalidOperationException(
                $"Item key '{GliderKey}' was not loaded; the glider plugin cannot be registered.");
        }

        GliderPatches.Install(gliderItemId);
        registration.OnVerifySuitUpgrades += parameters => VerifySuitUpgrades(parameters, gliderItemId);
        Debug.Log($"[Glider] Registered suit, movement, and fall-damage patches for item ID {gliderItemId}.");
        return registration;
    }

    private static void VerifySuitUpgrades(
        ModVerifySuitUpgradeParameters parameters,
        int gliderItemId)
    {
        if (parameters == null)
        {
            throw new ArgumentNullException(nameof(parameters));
        }

        Player player = parameters.Player;
        if (player == null)
        {
            throw new InvalidOperationException("Phoenix verified suit upgrades without a player.");
        }

        if (!player.mbIsLocalPlayer)
        {
            return;
        }

        PlayerInventory inventory = player.mInventory;
        if (inventory == null)
        {
            GliderPatches.SetGliderEquipped(false);
            Debug.LogError("[Glider] The local player's inventory is unavailable during suit verification.");
            return;
        }

        GliderPatches.SetGliderEquipped(inventory.GetSuitItemCount(gliderItemId) > 0);
    }
}

internal static class GliderPatches
{
    private const string HarmonyId = "MaddoScientisto.Glider";
    private const float MaximumFallSpeed = 1.0f;
    private const float GlideFallSpeedReductionRate = 6.0f;
    private const float MinimumInitialGlideMomentumSpeed = 0.1f;
    private const float MinimumGlideMomentumSpeedRatio = 0.5f;
    private const float MaximumGlideTurnRateDegreesPerSecond = 70f;

    private static int sGliderItemId = -1;
    private static bool sGliderEquipped;
    private static bool sPatchesInstalled;
    private static bool sGlideRequiresJumpRelease;
    private static LocalPlayerScript sGlideSessionPlayer;
    private static bool sGlideSessionActive;
    private static bool sGlideHasHorizontalMomentum;
    private static Vector2 sGlideDirection;
    private static float sGlideMinimumHorizontalSpeed;
    private static bool sGlideFallSpeedLimitActive;
    private static float sGlideFallSpeedLimit;

    internal static void Install(int gliderItemId)
    {
        if (gliderItemId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(gliderItemId));
        }

        if (sPatchesInstalled)
        {
            if (sGliderItemId != gliderItemId)
            {
                throw new InvalidOperationException(
                    $"The glider patches are already bound to item ID {sGliderItemId}.");
            }

            return;
        }

        MethodInfo applyMovement = AccessTools.Method(typeof(LocalPlayerScript), "ApplyMovement");
        MethodInfo updateMovement = AccessTools.Method(
            typeof(LocalPlayerScript),
            "UpdateMovement",
            Type.EmptyTypes);
        MethodInfo updateMovementInput = AccessTools.Method(
            typeof(LocalPlayerScript),
            "UpdateMovementInput",
            new[] { typeof(LocalPlayerScript.MovementResolutionData), typeof(float) });
        MethodInfo canStoreInSuit = AccessTools.Method(
            typeof(SuitPanelScript),
            "CanStoreInSuit",
            new[] { typeof(ItemBase) });
        MethodInfo prefersSuitInventory = AccessTools.Method(
            typeof(PlayerInventory),
            "PrefersSuitInventory",
            new[] { typeof(ItemBase) });

        if (applyMovement == null)
        {
            throw new MissingMethodException(typeof(LocalPlayerScript).FullName, "ApplyMovement");
        }

        if (updateMovement == null)
        {
            throw new MissingMethodException(typeof(LocalPlayerScript).FullName, "UpdateMovement");
        }

        if (updateMovementInput == null)
        {
            throw new MissingMethodException(typeof(LocalPlayerScript).FullName, "UpdateMovementInput");
        }

        if (canStoreInSuit == null)
        {
            throw new MissingMethodException(typeof(SuitPanelScript).FullName, "CanStoreInSuit");
        }

        if (prefersSuitInventory == null)
        {
            throw new MissingMethodException(typeof(PlayerInventory).FullName, "PrefersSuitInventory");
        }

        sGliderItemId = gliderItemId;
        Harmony harmony = new Harmony(HarmonyId);
        harmony.Patch(
            applyMovement,
            postfix: new HarmonyMethod(typeof(GliderPatches), nameof(ApplyMovementPostfix)));
        harmony.Patch(
            updateMovement,
            prefix: new HarmonyMethod(typeof(GliderPatches), nameof(UpdateMovementPrefix)),
            finalizer: new HarmonyMethod(typeof(GliderPatches), nameof(UpdateMovementFinalizer)));
        harmony.Patch(
            updateMovementInput,
            postfix: new HarmonyMethod(typeof(GliderPatches), nameof(UpdateMovementInputPostfix)));
        harmony.Patch(
            canStoreInSuit,
            prefix: new HarmonyMethod(typeof(GliderPatches), nameof(CanStoreInSuitPrefix)));
        harmony.Patch(
            prefersSuitInventory,
            prefix: new HarmonyMethod(typeof(GliderPatches), nameof(PrefersSuitInventoryPrefix)));
        sPatchesInstalled = true;
    }

    internal static void SetGliderEquipped(bool equipped)
    {
        sGliderEquipped = equipped;
    }

    private static bool CanStoreInSuitPrefix(ItemBase __0, ref bool __result)
    {
        if (__0 == null || __0.mnItemID != sGliderItemId)
        {
            return true;
        }

        __result = true;
        return false;
    }

    private static bool PrefersSuitInventoryPrefix(ItemBase __0, ref bool __result)
    {
        if (__0 == null || __0.mnItemID != sGliderItemId)
        {
            return true;
        }

        __result = true;
        return false;
    }

    private static void ApplyMovementPostfix(LocalPlayerScript __instance)
    {
        if (!IsGliding(__instance))
        {
            return;
        }

        float deltaTime = Time.deltaTime;
        if (deltaTime <= 0f)
        {
            return;
        }

        Vector3 velocity = __instance.mVelocity;
        float currentFallSpeed = -velocity.y / deltaTime;
        float maximumFallSpeed = sGlideFallSpeedLimitActive
            && sGlideSessionPlayer == __instance
                ? sGlideFallSpeedLimit
                : Mathf.Max(MaximumFallSpeed, currentFallSpeed);
        float maximumFallDelta = maximumFallSpeed * deltaTime;
        if (velocity.y < -maximumFallDelta)
        {
            velocity.y = -maximumFallDelta;
            __instance.mVelocity = velocity;
        }
    }

    private static void UpdateMovementPrefix(LocalPlayerScript __instance, out bool __state)
    {
        if (__instance == null)
        {
            __state = false;
            ResetGlideSession();
            return;
        }

        bool jumpHeld = PhoenixInput.GetButton("Jump", null);
        if (sGlideRequiresJumpRelease && !jumpHeld)
        {
            sGlideRequiresJumpRelease = false;
        }

        __state = __instance.mbDisableFallDamage;

        bool grappleActive = __instance.mbGrapple || __instance.mbWinching;
        bool grappleInterruptedGlide = grappleActive
            && sGlideSessionActive
            && sGlideSessionPlayer == __instance;
        if (grappleInterruptedGlide)
        {
            ResetGlideSession();
            sGlideRequiresJumpRelease = jumpHeld;
        }

        bool glideInput = CanUseGliderInput(__instance);
        bool grappleCancelled = glideInput && grappleActive;
        if (grappleCancelled)
        {
            __instance.mbGrapple = false;
            __instance.mbWinching = false;
        }

        bool gliding = IsGliding(__instance);
        bool maintainGlideSession = glideInput
            && (gliding
                || grappleCancelled
                || (sGlideSessionActive && sGlideSessionPlayer == __instance));
        UpdateGlideSession(__instance, maintainGlideSession, Time.deltaTime);
        UpdateGlideFallSpeedLimit(__instance, gliding, Time.deltaTime);

        if (gliding)
        {
            __instance.mbDisableFallDamage = true;
        }
    }

    private static Exception UpdateMovementFinalizer(
        LocalPlayerScript __instance,
        bool __state,
        Exception __exception)
    {
        if (__instance != null)
        {
            __instance.mbDisableFallDamage = __state;
        }

        return __exception;
    }

    private static void UpdateMovementInputPostfix(
        LocalPlayerScript __instance,
        LocalPlayerScript.MovementResolutionData __0,
        float __1)
    {
        if (__instance == null
            || __0 == null
            || __1 <= 0f
            || !sGlideSessionActive
            || sGlideSessionPlayer != __instance
            || !sGlideHasHorizontalMomentum
            || !CanUseGliderInput(__instance))
        {
            return;
        }

        Vector2 desiredVelocity = new Vector2(__0.mVelocity.x, __0.mVelocity.z);
        float desiredSpeed = desiredVelocity.magnitude / __1;
        if (desiredSpeed > MinimumInitialGlideMomentumSpeed)
        {
            float maximumTurnRadians = MaximumGlideTurnRateDegreesPerSecond
                * Mathf.Deg2Rad
                * __1;
            sGlideDirection = TurnDirectionToward(
                sGlideDirection,
                desiredVelocity.normalized,
                maximumTurnRadians);
        }

        float horizontalSpeed = Mathf.Max(desiredSpeed, sGlideMinimumHorizontalSpeed);
        Vector2 glideVelocity = sGlideDirection * (horizontalSpeed * __1);
        __0.mVelocity.x = glideVelocity.x;
        __0.mVelocity.z = glideVelocity.y;
    }

    private static void UpdateGlideSession(
        LocalPlayerScript player,
        bool maintainSession,
        float deltaTime)
    {
        if (!maintainSession)
        {
            ResetGlideSession();
            return;
        }

        if (sGlideSessionActive && sGlideSessionPlayer == player)
        {
            return;
        }

        if (deltaTime <= 0f)
        {
            ResetGlideSession();
            return;
        }

        Vector2 initialVelocity = new Vector2(player.mVelocity.x, player.mVelocity.z);
        float initialSpeed = initialVelocity.magnitude / deltaTime;

        sGlideSessionPlayer = player;
        sGlideSessionActive = true;
        sGlideHasHorizontalMomentum = initialSpeed > MinimumInitialGlideMomentumSpeed;
        sGlideDirection = sGlideHasHorizontalMomentum
            ? initialVelocity.normalized
            : Vector2.zero;
        sGlideMinimumHorizontalSpeed = sGlideHasHorizontalMomentum
            ? initialSpeed * MinimumGlideMomentumSpeedRatio
            : 0f;
    }

    private static void UpdateGlideFallSpeedLimit(
        LocalPlayerScript player,
        bool gliding,
        float deltaTime)
    {
        if (!gliding
            || deltaTime <= 0f
            || !sGlideSessionActive
            || sGlideSessionPlayer != player)
        {
            sGlideFallSpeedLimitActive = false;
            sGlideFallSpeedLimit = 0f;
            return;
        }

        if (!sGlideFallSpeedLimitActive)
        {
            float currentFallSpeed = -player.mVelocity.y / deltaTime;
            sGlideFallSpeedLimit = Mathf.Max(MaximumFallSpeed, currentFallSpeed);
            sGlideFallSpeedLimitActive = true;
            return;
        }

        sGlideFallSpeedLimit = Mathf.MoveTowards(
            sGlideFallSpeedLimit,
            MaximumFallSpeed,
            GlideFallSpeedReductionRate * deltaTime);
    }

    private static void ResetGlideSession()
    {
        sGlideSessionPlayer = null;
        sGlideSessionActive = false;
        sGlideHasHorizontalMomentum = false;
        sGlideDirection = Vector2.zero;
        sGlideMinimumHorizontalSpeed = 0f;
        sGlideFallSpeedLimitActive = false;
        sGlideFallSpeedLimit = 0f;
    }

    private static Vector2 TurnDirectionToward(
        Vector2 current,
        Vector2 target,
        float maximumTurnRadians)
    {
        float cross = current.x * target.y - current.y * target.x;
        float dot = Vector2.Dot(current, target);
        float angle = Mathf.Atan2(cross, dot);
        float turn = Mathf.Clamp(angle, -maximumTurnRadians, maximumTurnRadians);
        float cosine = Mathf.Cos(turn);
        float sine = Mathf.Sin(turn);
        return new Vector2(
            current.x * cosine - current.y * sine,
            current.x * sine + current.y * cosine).normalized;
    }

    private static bool IsGliding(LocalPlayerScript player)
    {
        return CanUseGliderInput(player)
            && !player.mbGrapple
            && !player.mbWinching
            && player.mVelocity.y < 0f;
    }

    private static bool CanUseGliderInput(LocalPlayerScript player)
    {
        return player != null
            && sGliderEquipped
            && !sGlideRequiresJumpRelease
            && CanGlideInput()
            && !player.mbGrounded
            && player.mnRiddenColliderIndex < 0
            && !player.mbOrbiting
            && !player.mbFlyThrough
            && !player.mbAntiGrav
            && !player.mbJetPack
            && !player.mbInFluid
            && !player.mbFeetInMagma
            && !player.mbHeadInMagma;
    }

    private static bool CanGlideInput()
    {
        return UIManager.AllowMovement
            && !UIManager.GamePaused
            && !UIManager.CursorShown
            && !UIManager.mbEditingTextField
            && !global::Console.IsOpen
            && PhoenixInput.GameplayInputAllowed
            && PhoenixInput.GetButton("Jump", null);
    }
}

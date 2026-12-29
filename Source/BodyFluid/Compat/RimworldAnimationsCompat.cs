using System;
using System.Linq.Expressions;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Compat;

/// <summary>Rimworld Animations：关键帧抽插节拍让身上已有奶/精液挂液闪动、略甩（不抬 Severity）。</summary>
public static class RimworldAnimationsCompat
{
    const string PackageId = "c0ffee.rimworld.animations";

    static bool _applied;
    static Type _compType;
    static MethodInfo _checkSounds;
    static MethodInfo _isAnimatingGetter;
    static PropertyInfo _currentAnimation;
    static FieldInfo _animationTicksField;
    static Type _keyframesWorkerType;
    static MethodInfo _soundAtTick;
    static MethodInfo _visibleAtTick;
    static Func<object, bool> _isAnimatingDelegate;
    static Func<object, int, AnimationDef, PawnRenderNode, bool> _visibleAtTickDelegate;
    static Func<object, int, AnimationDef, PawnRenderNode, SoundDef> _soundAtTickDelegate;

    public static bool Installed => ModsConfig.IsActive(PackageId);

    public static void ApplyPatches(Harmony harmony)
    {
        if (_applied || harmony == null || !Installed) return;
        _applied = true;

        try
        {
            _compType = GenTypes.GetTypeInAnyAssembly("Rimworld_Animations.CompExtendedAnimator");
            _keyframesWorkerType = GenTypes.GetTypeInAnyAssembly("Rimworld_Animations.AnimationWorker_KeyframesExtended");
            if (_compType == null || _keyframesWorkerType == null)
            {
                Log.Warning("[BodyFluid] Rimworld Animations present but core types not found; body-fluid thrust hook skipped.");
                return;
            }

            _checkSounds = AccessTools.Method(_compType, "CheckAndPlaySounds");
            _isAnimatingGetter = AccessTools.Property(_compType, "IsAnimating")?.GetGetMethod();
            _currentAnimation = AccessTools.Property(_compType, "CurrentAnimation");
            _animationTicksField = AccessTools.Field(_compType, "animationTicks");
            _soundAtTick = AccessTools.Method(_keyframesWorkerType, "soundAtTick");
            _visibleAtTick = AccessTools.Method(_keyframesWorkerType, "visibleAtTick");
            if (_checkSounds == null || _isAnimatingGetter == null || _currentAnimation == null
                || _animationTicksField == null || _soundAtTick == null || _visibleAtTick == null)
            {
                Log.Warning("[BodyFluid] Rimworld Animations CompExtendedAnimator API mismatch; body-fluid thrust hook skipped.");
                return;
            }

            _isAnimatingDelegate = CompileInstanceGetter<bool>(_isAnimatingGetter);
            _visibleAtTickDelegate = CompileKeyframeCall<bool>(_visibleAtTick);
            _soundAtTickDelegate = CompileKeyframeCall<SoundDef>(_soundAtTick);
            if (_isAnimatingDelegate == null || _visibleAtTickDelegate == null || _soundAtTickDelegate == null)
            {
                Log.Warning("[BodyFluid] Rimworld Animations method signature mismatch; body-fluid thrust hook skipped.");
                return;
            }

            harmony.Patch(_checkSounds, postfix: new HarmonyMethod(typeof(RimworldAnimationsCompat), nameof(CheckAndPlaySounds_Postfix)));
            Log.Message("[BodyFluid] Rimworld Animations thrust body-fluid remind hook active.");
        }
        catch (Exception ex)
        {
            _isAnimatingDelegate = null;
            _visibleAtTickDelegate = null;
            _soundAtTickDelegate = null;
            Log.Warning($"[BodyFluid] Rimworld Animations compat skipped: {ex.Message}");
        }
    }

    static Func<object, TRet> CompileInstanceGetter<TRet>(MethodInfo method)
    {
        if (method == null || method.IsStatic || method.DeclaringType == null) return null;
        if (method.GetParameters().Length != 0 || !typeof(TRet).IsAssignableFrom(method.ReturnType)) return null;
        var obj = Expression.Parameter(typeof(object), "o");
        var cast = Expression.Convert(obj, method.DeclaringType);
        var call = Expression.Call(cast, method);
        Expression body = method.ReturnType == typeof(TRet) ? (Expression)call : Expression.Convert(call, typeof(TRet));
        return Expression.Lambda<Func<object, TRet>>(body, obj).Compile();
    }

    static Func<object, int, AnimationDef, PawnRenderNode, TRet> CompileKeyframeCall<TRet>(MethodInfo method)
    {
        if (method == null || method.IsStatic || method.DeclaringType == null) return null;
        var ps = method.GetParameters();
        if (ps.Length != 3
            || ps[0].ParameterType != typeof(int)
            || !ps[1].ParameterType.IsAssignableFrom(typeof(AnimationDef))
            || !ps[2].ParameterType.IsAssignableFrom(typeof(PawnRenderNode))
            || !typeof(TRet).IsAssignableFrom(method.ReturnType))
            return null;
        var obj = Expression.Parameter(typeof(object), "o");
        var p0 = Expression.Parameter(typeof(int), "tick");
        var p1 = Expression.Parameter(typeof(AnimationDef), "anim");
        var p2 = Expression.Parameter(typeof(PawnRenderNode), "node");
        var cast = Expression.Convert(obj, method.DeclaringType);
        Expression a1 = ps[1].ParameterType == typeof(AnimationDef) ? (Expression)p1 : Expression.Convert(p1, ps[1].ParameterType);
        Expression a2 = ps[2].ParameterType == typeof(PawnRenderNode) ? (Expression)p2 : Expression.Convert(p2, ps[2].ParameterType);
        var call = Expression.Call(cast, method, p0, a1, a2);
        Expression body = method.ReturnType == typeof(TRet) ? (Expression)call : Expression.Convert(call, typeof(TRet));
        return Expression.Lambda<Func<object, int, AnimationDef, PawnRenderNode, TRet>>(body, obj, p0, p1, p2).Compile();
    }

    public static bool IsPawnAnimating(Pawn pawn)
    {
        if (!Installed || pawn?.AllComps == null || _compType == null || _isAnimatingGetter == null) return false;
        for (int i = 0; i < pawn.AllComps.Count; i++)
        {
            var comp = pawn.AllComps[i];
            if (!_compType.IsInstanceOfType(comp)) continue;
            return _isAnimatingDelegate != null && _isAnimatingDelegate(comp);
        }

        return false;
    }

    /// <summary>当前动画帧下 Body 被关键帧藏起时不画胸前叠层 / 胸泵。</summary>
    public static bool IsBodyHidden(PawnRenderTree tree, PawnRenderNode body)
    {
        if (!Installed || tree?.currentAnimation == null || body == null || _keyframesWorkerType == null)
            return false;
        if (!(_visibleAtTick != null && body.AnimationWorker != null
              && _keyframesWorkerType.IsInstanceOfType(body.AnimationWorker)))
            return false;
        if (_visibleAtTickDelegate == null) return false;
        return !_visibleAtTickDelegate(body.AnimationWorker, tree.AnimationTick, tree.currentAnimation, body);
    }

    public static void CheckAndPlaySounds_Postfix(object __instance)
    {
        if (__instance == null || !Installed) return;
        if (_isAnimatingDelegate == null || !_isAnimatingDelegate(__instance)) return;
        var pawn = (__instance as ThingComp)?.parent as Pawn;
        if (pawn == null || !pawn.Spawned || !pawn.RaceProps.Humanlike) return;
        if (!IsThrustBeat(__instance, pawn)) return;
        BodyFluidVisualHelper.PulseActivityRemindExistingBodyFluid(pawn);
        MilkingChestDropVisualHelper.TrySpawnThrustDrop(pawn);
    }

    static bool IsThrustBeat(object animator, Pawn pawn)
    {
        if (HasThrustKeyframeSound(pawn)) return true;

        var anim = _currentAnimation.GetValue(animator) as AnimationDef;
        if (anim == null || anim.durationTicks <= 0) return false;
        int ticks = (int)_animationTicksField.GetValue(animator);
        if (ticks <= 0) return false;
        int period = Mathf.Max(15, anim.durationTicks / 2);
        return ticks % period == 0;
    }

    static bool HasThrustKeyframeSound(Pawn pawn)
    {
        var tree = pawn.Drawer?.renderer?.renderTree;
        if (tree?.currentAnimation == null) return false;
        int tick = tree.AnimationTick;
        var anim = tree.currentAnimation;
        if (NodeHasThrustSound(tree.rootNode, tick, anim)) return true;
        if (tree.rootNode?.children == null) return false;
        foreach (var child in tree.rootNode.children)
        {
            if (child != null && NodeHasThrustSound(child, tick, anim)) return true;
        }

        return false;
    }

    static bool NodeHasThrustSound(PawnRenderNode node, int tick, AnimationDef anim)
    {
        if (node?.AnimationWorker == null || !_keyframesWorkerType.IsInstanceOfType(node.AnimationWorker)) return false;
        var sound = _soundAtTickDelegate?.Invoke(node.AnimationWorker, tick, anim, node);
        return IsThrustSound(sound);
    }

    static bool IsThrustSound(SoundDef sound)
    {
        if (sound?.defName == null) return false;
        string name = sound.defName;
        return name.Contains("Thrust", StringComparison.OrdinalIgnoreCase)
               || name.Equals("Sex", StringComparison.OrdinalIgnoreCase)
               || name.Equals("FMThrust", StringComparison.OrdinalIgnoreCase);
    }
}
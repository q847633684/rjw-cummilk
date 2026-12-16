using System;
using System.Reflection;
using HarmonyLib;
using MilkCum.Milk.Helpers;
using UnityEngine;
using Verse;

namespace MilkCum.Compat;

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

        _compType = GenTypes.GetTypeInAnyAssembly("Rimworld_Animations.CompExtendedAnimator");
        _keyframesWorkerType = GenTypes.GetTypeInAnyAssembly("Rimworld_Animations.AnimationWorker_KeyframesExtended");
        if (_compType == null || _keyframesWorkerType == null)
        {
            Log.Warning("[MilkCum] Rimworld Animations present but core types not found; body-fluid thrust hook skipped.");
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
            Log.Warning("[MilkCum] Rimworld Animations CompExtendedAnimator API mismatch; body-fluid thrust hook skipped.");
            return;
        }

        _isAnimatingDelegate = AccessTools.MethodDelegate<Func<object, bool>>(_isAnimatingGetter);
        _visibleAtTickDelegate =
            AccessTools.MethodDelegate<Func<object, int, AnimationDef, PawnRenderNode, bool>>(_visibleAtTick);
        _soundAtTickDelegate =
            AccessTools.MethodDelegate<Func<object, int, AnimationDef, PawnRenderNode, SoundDef>>(_soundAtTick);

        harmony.Patch(_checkSounds, postfix: new HarmonyMethod(typeof(RimworldAnimationsCompat), nameof(CheckAndPlaySounds_Postfix)));
        Log.Message("[MilkCum] Rimworld Animations thrust body-fluid remind hook active.");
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
        if (pawn == null || !pawn.Spawned || !pawn.IsAdult() || !pawn.RaceProps.Humanlike) return;
        if (!IsThrustBeat(__instance, pawn)) return;
        BodyFluidVisualHelper.PulseActivityRemindExistingMilkCum(pawn);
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
using System;
using System.Linq.Expressions;
using System.Reflection;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Helpers;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Compat;

/// <summary>Nice Health Tab 纸娃娃：胸前挂液、便携泵、乳垫叠图（零硬引用；未装 NHT 不挂钩）。</summary>
static class NiceHealthTabDollOverlay
{
    const string WetRoot = "Things/Pawn/Humanlike/Apparel/WetStain/WetStain";

    static bool _hooked;
    static bool _ready;
    static Type _contextType;
    static Type _dollType;
    static FieldInfo _pawnField;
    static FieldInfo _filterField;
    static FieldInfo _armorField;
    static FieldInfo _bboxField;
    static MethodInfo _getRectMethod;
    static Func<object, Pawn> _ctxPawnGetter;
    static Func<object, bool> _ctxArmorGetter;
    static Func<object, int> _ctxFilterGetter;
    static Func<object, Rect> _dollBboxGetter;
    static Func<Def, Rect, Rect, Vector2, Rect> _partRectGetter;
    static Texture2D _wetFront;

    public static void TryInstall(Harmony harmony)
    {
        if (_hooked || harmony == null || !NiceHealthTabCompat.Installed) return;
        _hooked = true;
        try
        {
            _contextType = GenTypes.GetTypeInAnyAssembly("NiceHealthTab.DollRenderContext");
            _dollType = GenTypes.GetTypeInAnyAssembly("NiceHealthTab.Doll");
            var partDefType = GenTypes.GetTypeInAnyAssembly("NiceHealthTab.DollBodyPartDef")
                              ?? GenTypes.GetTypeInAnyAssembly("NiceHealthTab.DollBodyPart");
            _pawnField = _contextType != null ? AccessTools.Field(_contextType, "Pawn") : null;
            _filterField = _contextType != null ? AccessTools.Field(_contextType, "FilterMode") : null;
            _armorField = _contextType != null ? AccessTools.Field(_contextType, "ArmorMode") : null;
            _bboxField = _dollType != null ? AccessTools.Field(_dollType, "BoundingBox") : null;
            _getRectMethod = partDefType != null
                ? AccessTools.Method(partDefType, "GetRect",
                    new[] { typeof(Rect), typeof(Rect), typeof(Vector2) })
                : null;

            if (_contextType == null || _dollType == null || _bboxField == null || _getRectMethod == null)
                return;

            if (_pawnField != null)
                _ctxPawnGetter = CompileFieldGetter<Pawn>(_pawnField);
            if (_armorField != null)
                _ctxArmorGetter = CompileFieldGetter<bool>(_armorField);
            if (_filterField != null)
                _ctxFilterGetter = CompileFilterGetter(_filterField);
            _dollBboxGetter = CompileFieldGetter<Rect>(_bboxField);
            _partRectGetter = CompileGetRect(_getRectMethod);

            var postfix = new HarmonyMethod(typeof(NiceHealthTabDollOverlay), nameof(DrawPartPostfix));
            int n = 0;
            n += PatchRenderer(harmony, "NiceHealthTab.DollPartRenderer", postfix);
            n += PatchRenderer(harmony, "NiceHealthTab.DollDrawer", postfix);
            _ready = n > 0;
            if (_ready)
                Log.Message("[MilkCum] Nice Health Tab doll overlay hooks active.");
        }
        catch (Exception ex)
        {
            Log.Warning($"[MilkCum] Nice Health Tab doll overlay skipped: {ex.Message}");
        }
    }

    static Func<object, T> CompileFieldGetter<T>(FieldInfo field)
    {
        var obj = Expression.Parameter(typeof(object), "o");
        Expression access = Expression.Field(Expression.Convert(obj, field.DeclaringType), field);
        if (access.Type != typeof(T))
            access = Expression.Convert(access, typeof(T));
        return Expression.Lambda<Func<object, T>>(access, obj).Compile();
    }

    static Func<object, int> CompileFilterGetter(FieldInfo field)
    {
        var obj = Expression.Parameter(typeof(object), "o");
        Expression access = Expression.Field(Expression.Convert(obj, field.DeclaringType), field);
        if (access.Type != typeof(int))
            access = Expression.Convert(access, typeof(int));
        return Expression.Lambda<Func<object, int>>(access, obj).Compile();
    }

    static Func<Def, Rect, Rect, Vector2, Rect> CompileGetRect(MethodInfo method)
    {
        var def = Expression.Parameter(typeof(Def), "def");
        var bbox = Expression.Parameter(typeof(Rect), "bbox");
        var dollRect = Expression.Parameter(typeof(Rect), "dollRect");
        var offset = Expression.Parameter(typeof(Vector2), "offset");
        var call = Expression.Call(Expression.Convert(def, method.DeclaringType), method, bbox, dollRect, offset);
        return Expression.Lambda<Func<Def, Rect, Rect, Vector2, Rect>>(call, def, bbox, dollRect, offset).Compile();
    }

    static int PatchRenderer(Harmony harmony, string typeName, HarmonyMethod postfix)
    {
        var t = GenTypes.GetTypeInAnyAssembly(typeName);
        var draw = t != null ? AccessTools.Method(t, "DrawPart") : null;
        if (draw == null) return 0;
        harmony.Patch(draw, postfix: postfix);
        return 1;
    }

    public static void DrawPartPostfix(object[] __args)
    {
        if (!_ready || __args == null) return;
        try
        {
            Def partDef = null;
            object doll = null;
            Rect dollRect = default;
            Vector2 offset = Vector2.zero;
            Pawn pawn = null;
            bool armor = false;
            int filterMode = 0;
            bool haveRect;

            haveRect = false;
            for (int i = 0; i < __args.Length; i++)
            {
                object a = __args[i];
                if (a == null) continue;
                if (doll == null && _dollType.IsInstanceOfType(a))
                {
                    doll = a;
                    continue;
                }
                if (a is Pawn p)
                {
                    pawn = p;
                    continue;
                }
                if (a is Def d)
                {
                    partDef = d;
                    continue;
                }
                if (!haveRect && a is Rect r)
                {
                    dollRect = r;
                    haveRect = true;
                    continue;
                }
                if (a is Vector2 v2)
                {
                    offset = v2;
                    continue;
                }
                if (_contextType != null && _contextType.IsInstanceOfType(a))
                {
                    pawn ??= _ctxPawnGetter?.Invoke(a);
                    if (_ctxArmorGetter != null)
                        armor = _ctxArmorGetter(a);
                    if (_ctxFilterGetter != null)
                        filterMode = _ctxFilterGetter(a);
                }
            }

            if (pawn == null || doll == null || partDef == null || !haveRect) return;
            if (armor || filterMode != 0) return;
            if (!pawn.RaceProps.Humanlike || !pawn.IsAdult()) return;
            if (!IsTorsoPart(partDef)) return;

            var bbox = _dollBboxGetter(doll);
            var partRect = _partRectGetter(partDef, bbox, dollRect, offset);
            DrawOnTorso(pawn, partRect);
        }
        catch (Exception ex)
        {
            _ready = false;
            GUI.color = Color.white;
            Log.Warning($"[MilkCum] Nice Health Tab doll overlay disabled: {ex.Message}");
        }
    }

    static bool IsTorsoPart(Def part) =>
        part?.defName != null && part.defName.EndsWith("Torso", StringComparison.Ordinal);

    static void DrawOnTorso(Pawn pawn, Rect torso)
    {
        var levels = BodyFluidVisualHelper.Read(pawn);
        var chest = UpperChest(torso);
        var pelvis = PelvisBand(torso);
        bool anyFluid = levels.Max01 >= 0.05f;

        var pad = GetWornNursingPad(pawn);
        var pump = Comp_PortableBreastPump.GetWornBreastPump(pawn);
        if (!anyFluid && pad == null && pump == null) return;

        var prev = GUI.color;
        try
        {
            if (pad != null)
                DrawNursingPad(pad, chest);

            if (levels.Milk01 > 0.05f)
                DrawWet(chest, Mathf.Clamp01(levels.Milk01), new Color(1f, 1f, 1f, 0.92f));

            if (levels.Cum01 > 0.05f)
                DrawWet(pelvis, Mathf.Clamp01(levels.Cum01) * 0.9f, new Color(1f, 0.96f, 0.82f, 0.88f));

            if (levels.GirlCum01 > 0.05f)
            {
                var g = new Rect(pelvis.x + pelvis.width * 0.08f, pelvis.y, pelvis.width * 0.84f, pelvis.height * 0.9f);
                DrawWet(g, Mathf.Clamp01(levels.GirlCum01) * 0.85f, new Color(1f, 0.72f, 0.86f, 0.82f));
            }

            if (pump != null)
                DrawPump(pump, chest);
        }
        finally
        {
            GUI.color = prev;
        }
    }

    static Rect UpperChest(Rect torso) =>
        new(torso.x + torso.width * 0.1f, torso.y + torso.height * 0.06f, torso.width * 0.8f, torso.height * 0.4f);

    static Rect PelvisBand(Rect torso) =>
        new(torso.x + torso.width * 0.16f, torso.y + torso.height * 0.5f, torso.width * 0.68f, torso.height * 0.34f);

    static void DrawWet(Rect r, float alpha, Color tint)
    {
        if (alpha < 0.04f) return;
        var tex = _wetFront ??= ContentFinder<Texture2D>.Get($"{WetRoot}_south", reportFailure: false);
        if (tex == null) return;
        tint.a *= 0.35f + alpha * 0.55f;
        GUI.color = tint;
        GUI.DrawTexture(r, tex, ScaleMode.StretchToFill);
    }

    static void DrawNursingPad(Apparel pad, Rect chest)
    {
        string root = pad.def?.apparel?.wornGraphicPath;
        if (root.NullOrEmpty()) return;
        var absorb = pad.TryGetComp<Comp_ApparelFluidAbsorb>();
        bool wet = absorb != null && absorb.FillRatio > 0.05f;
        string path = wet ? root.Replace("_Dry", "_Wet") : root;
        var tex = ContentFinder<Texture2D>.Get($"{path}_south", reportFailure: false);
        if (tex == null)
            tex = ContentFinder<Texture2D>.Get($"{root}_south", reportFailure: false);
        if (tex == null) return;
        Color c = Color.white;
        if (wet && absorb != null)
        {
            float t = Mathf.Clamp01((absorb.FillRatio - 0.05f) / 0.95f);
            c = Color.Lerp(new Color(0.96f, 0.95f, 0.94f), new Color(0.42f, 0.4f, 0.48f), t);
        }
        GUI.color = c;
        var r = new Rect(chest.x, chest.y + chest.height * 0.05f, chest.width, chest.height * 0.92f);
        GUI.DrawTexture(r, tex, ScaleMode.StretchToFill);
    }

    static void DrawPump(Apparel pump, Rect chest)
    {
        if (pump?.def?.apparel == null) return;
        int level = PortablePumpVisualHelper.BottleFillLevel(pump);
        string worn = pump.def.apparel.wornGraphicPath;
        string path = PortablePumpVisualHelper.ResolvePumpGraphicPath(pump, worn, level);
        var tex = ContentFinder<Texture2D>.Get($"{path}_south", reportFailure: false);
        if (tex == null && !worn.NullOrEmpty())
            tex = ContentFinder<Texture2D>.Get($"{worn}_Thin_south", reportFailure: false);
        if (tex == null) return;
        GUI.color = Color.white;
        var r = new Rect(chest.x - chest.width * 0.02f, chest.y, chest.width * 1.04f, chest.height * 1.05f);
        GUI.DrawTexture(r, tex, ScaleMode.StretchToFill);
    }

    internal static Apparel GetWornNursingPad(Pawn pawn)
    {
        if (pawn?.apparel == null || MilkCumDefOf.MilkCum_NursingPad == null) return null;
        var worn = pawn.apparel.WornApparel;
        for (int i = 0; i < worn.Count; i++)
        {
            var a = worn[i];
            if (a?.def == MilkCumDefOf.MilkCum_NursingPad) return a;
        }
        return null;
    }
}
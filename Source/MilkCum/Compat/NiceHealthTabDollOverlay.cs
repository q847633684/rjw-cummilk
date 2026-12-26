using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Data;
using MilkCum.Milk.Fluids;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.Permissions;
using MilkCum.UI;
using RimWorld;
using UnityEngine;
using Verse;

namespace MilkCum.Compat;

/// <summary>Nice Health Tab 纸娃娃双视图叠加：外层（湿润/泵/乳垫/左右缺失/锁微点）+ 内脏层（左右乳腺双色液位/膀胱导管/直肠/子宫灌注）+ 右键快捷操控。</summary>
static class NiceHealthTabDollOverlay
{
    const string WetRoot = "Things/Pawn/Humanlike/Apparel/WetStain/WetStain";

    static readonly List<BreastPoolEntry> OverlayPoolScratch = new(8);

    static readonly Color ColStatusOpen = new(0.35f, 0.90f, 0.45f, 0.95f);
    static readonly Color ColStatusClosed = new(0.95f, 0.78f, 0.28f, 0.95f);
    static readonly Color ColStatusLocked = new(0.95f, 0.30f, 0.30f, 0.95f);
    static readonly Color ColStatusRemote = new(0.78f, 0.45f, 0.98f, 1.00f);
    static readonly Color ColHindmilk = new(0.98f, 0.86f, 0.50f, 0.92f);
    static readonly Color ColForemilk = new(0.96f, 0.97f, 1.00f, 0.92f);
    static readonly Color ColMissingMask = new(0.18f, 0.18f, 0.20f, 0.72f);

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
                Log.Message("[MilkCum] Nice Health Tab doll overlay hooks active (outer + organ + quick menu).");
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
            bool haveRect = false;

            for (int i = 0; i < __args.Length; i++)
            {
                object a = __args[i];
                if (a == null) continue;
                if (doll == null && _dollType.IsInstanceOfType(a)) { doll = a; continue; }
                if (a is Pawn p) { pawn = p; continue; }
                if (a is Def d) { partDef = d; continue; }
                if (!haveRect && a is Rect r) { dollRect = r; haveRect = true; continue; }
                if (a is Vector2 v2) { offset = v2; continue; }
                if (_contextType != null && _contextType.IsInstanceOfType(a))
                {
                    pawn ??= _ctxPawnGetter?.Invoke(a);
                    if (_ctxArmorGetter != null) armor = _ctxArmorGetter(a);
                    if (_ctxFilterGetter != null) filterMode = _ctxFilterGetter(a);
                }
            }

            if (pawn == null || doll == null || partDef == null || !haveRect) return;
            if (armor || !pawn.RaceProps.Humanlike) return;

            bool isTorso = IsTorsoPart(partDef);
            bool isHead = !isTorso && IsHeadPart(partDef);
            if (!isTorso && !isHead) return;

            var bbox = _dollBboxGetter(doll);
            var partRect = _partRectGetter(partDef, bbox, dollRect, offset);
            if (partRect.width < 18f || partRect.height < 18f) return;

            bool organView = filterMode != 0;
            if (isHead)
                DrawHeadOverlay(pawn, partRect);
            else if (organView)
                DrawOrganViewOnTorso(pawn, partRect);
            else
                DrawOuterViewOnTorso(pawn, partRect);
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

    static bool IsHeadPart(Def part) =>
        part?.defName != null && part.defName.EndsWith("Head", StringComparison.Ordinal);

    static void DrawHeadOverlay(Pawn pawn, Rect headRect)
    {
        float assim = LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.Head);
        bool blocked = BodyPortResolver.IsMouthBlocked(pawn, out _);
        bool locked = BodyPortResolver.IsPortLocked(pawn, UnifiedBodyPort.Head);
        Comp_NanoBodysuit nano = NanoBodysuitUtility.GetWornComp(pawn);
        bool showDot = blocked || locked || assim > 0.01f || (nano != null && nano.HasOpeningCapability(NanoOpeningFlags.Head));

        var prevColor = GUI.color;
        try
        {
            if (showDot)
            {
                Rect dot = new(headRect.center.x - 3.5f, headRect.yMax - headRect.height * 0.28f, 7f, 7f);
                DrawStatusDot(dot, !blocked, locked, assim >= 0.99f);
            }
        }
        finally
        {
            GUI.color = prevColor;
        }

        string tip = BuildHeadTooltip(blocked, locked, assim);
        HandleZoneInteraction(pawn, headRect, UnifiedBodyPort.Head, tip);
    }

    static void DrawOuterViewOnTorso(Pawn pawn, Rect torso)
    {
        var levels = BodyFluidVisualHelper.Read(pawn);
        Rect chest = UpperChest(torso);
        Rect pelvis = PelvisBand(torso);
        // 正面朝下纸娃娃：屏幕右侧 = 解剖左乳，屏幕左侧 = 解剖右乳
        Rect rightBreastZone = new(chest.x, chest.y, chest.width * 0.5f, chest.height);
        Rect leftBreastZone = new(chest.x + chest.width * 0.5f, chest.y, chest.width * 0.5f, chest.height);
        Rect bladderZone = new(torso.x + torso.width * 0.30f, torso.y + torso.height * 0.54f, torso.width * 0.40f, torso.height * 0.17f);
        Rect genitalsZone = new(torso.x + torso.width * 0.30f, torso.y + torso.height * 0.72f, torso.width * 0.38f, torso.height * 0.22f);
        Rect anusZone = new(torso.x + torso.width * 0.68f, torso.y + torso.height * 0.72f, torso.width * 0.26f, torso.height * 0.22f);

        var pad = GetWornNursingPad(pawn);
        var pump = Comp_PortableBreastPump.GetWornBreastPump(pawn);
        var nano = NanoBodysuitUtility.GetWornComp(pawn);
        var milk = pawn.CompMilkCumMilkable();

        var prevColor = GUI.color;
        var prevFont = Text.Font;
        var prevAnchor = Text.Anchor;
        try
        {
            if (nano != null && nano.BodyForm != NanoBodyForm.None)
            {
                GUI.color = new Color(0.55f, 0.28f, 0.78f, 0.32f);
                Widgets.DrawBox(torso);
                GUI.color = Color.white;
            }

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

            DrawOuterBreastSideHints(pawn, milk, leftBreastZone, isLeft: true);
            DrawOuterBreastSideHints(pawn, milk, rightBreastZone, isLeft: false);

            DrawPortDotIfRelevant(pawn, nano, UnifiedBodyPort.Breasts, new Vector2(chest.center.x, chest.y + 4f));
            DrawPortDotIfRelevant(pawn, nano, UnifiedBodyPort.Urethra, new Vector2(bladderZone.center.x, bladderZone.center.y));
            DrawPortDotIfRelevant(pawn, nano, UnifiedBodyPort.Genitals, new Vector2(genitalsZone.center.x, genitalsZone.yMax - 6f));
            DrawPortDotIfRelevant(pawn, nano, UnifiedBodyPort.Anus, new Vector2(anusZone.center.x, anusZone.center.y));
        }
        finally
        {
            GUI.color = prevColor;
            Text.Font = prevFont;
            Text.Anchor = prevAnchor;
        }

        RegisterTorsoHotzones(pawn, milk, leftBreastZone, rightBreastZone, bladderZone, genitalsZone, anusZone);
    }

    static void DrawOuterBreastSideHints(Pawn pawn, CompMilkCumMilkable milk, Rect zone, bool isLeft)
    {
        if (!pawn.HasRealBreastLeafParts()) return;
        bool missingBreast = pawn.IsBreastSideMissing(isLeft);
        if (missingBreast)
        {
            Widgets.DrawBoxSolid(zone.ContractedBy(3f), ColMissingMask);
            DrawCenteredTag(zone, "×", Color.red);
            return;
        }
        bool missingNipple = pawn.IsNippleSideMissing(isLeft);
        if (missingNipple)
        {
            Rect nRect = new(zone.center.x - 4f, zone.center.y - 4f, 8f, 8f);
            Widgets.DrawBoxSolid(nRect, new Color(0.55f, 0.12f, 0.12f, 0.80f));
            GUI.color = new Color(1f, 0.65f, 0.30f, 0.95f);
            Widgets.DrawBox(nRect);
            GUI.color = Color.white;
        }
        if (HasSideMastitis(milk, isLeft))
        {
            Widgets.DrawBoxSolid(zone.ContractedBy(2f), new Color(0.95f, 0.22f, 0.22f, 0.24f));
        }
    }

    static void DrawOrganViewOnTorso(Pawn pawn, Rect torso)
    {
        Rect chest = UpperChest(torso);
        Rect rightBreastZone = new(chest.x + 2f, chest.y + 2f, chest.width * 0.5f - 4f, chest.height - 4f);
        Rect leftBreastZone = new(chest.x + chest.width * 0.5f + 2f, chest.y + 2f, chest.width * 0.5f - 4f, chest.height - 4f);
        Rect bladderZone = new(torso.x + torso.width * 0.30f, torso.y + torso.height * 0.53f, torso.width * 0.40f, torso.height * 0.17f);
        Rect genitalsZone = new(torso.x + torso.width * 0.30f, torso.y + torso.height * 0.72f, torso.width * 0.38f, torso.height * 0.20f);
        Rect anusZone = new(torso.x + torso.width * 0.69f, torso.y + torso.height * 0.72f, torso.width * 0.25f, torso.height * 0.20f);

        var milk = pawn.CompMilkCumMilkable();
        var prevColor = GUI.color;
        var prevFont = Text.Font;
        var prevAnchor = Text.Anchor;
        try
        {
            DrawOrganBreastCapsule(pawn, milk, leftBreastZone, isLeft: true);
            DrawOrganBreastCapsule(pawn, milk, rightBreastZone, isLeft: false);
            DrawOrganBladderCapsule(pawn, bladderZone);
            DrawOrganWombStrip(pawn, genitalsZone);
            DrawOrganRectumCapsule(pawn, anusZone);
        }
        finally
        {
            GUI.color = prevColor;
            Text.Font = prevFont;
            Text.Anchor = prevAnchor;
        }

        RegisterTorsoHotzones(pawn, milk, leftBreastZone, rightBreastZone, bladderZone, genitalsZone, anusZone);
    }

    static void DrawOrganBreastCapsule(Pawn pawn, CompMilkCumMilkable milk, Rect rect, bool isLeft)
    {
        bool realLeaf = pawn.HasRealBreastLeafParts();
        if (realLeaf && pawn.IsBreastSideMissing(isLeft))
        {
            Widgets.DrawBoxSolid(rect, ColMissingMask);
            DrawCenteredTag(rect, "×", Color.gray);
            return;
        }
        if (milk == null || !pawn.IsLactating()) return;

        float baseCap = Mathf.Max(0.01f, GetSideCapacitySum(pawn, isLeft, out float fullSum));
        float fill01 = Mathf.Clamp01(fullSum / baseCap);
        bool engorged = fullSum > baseCap * 1.02f;
        bool mastitis = HasSideMastitis(milk, isLeft);
        bool missingNipple = realLeaf && pawn.IsNippleSideMissing(isLeft);
        float assim = LatexAssimilationSystem.GetPortAssimilationProgress(
            pawn, isLeft ? UnifiedBodyPort.LeftBreast : UnifiedBodyPort.RightBreast);

        Widgets.DrawBoxSolid(rect, new Color(0.08f, 0.09f, 0.12f, 0.65f));
        if (fill01 > 0.01f)
        {
            float fillH = rect.height * fill01;
            float yBottom = rect.yMax;
            // 后奶（底层浓金）约占液位下 55%，前奶（上层浅白）占上 45%
            float hindH = fillH * 0.55f;
            float foreH = fillH - hindH;
            Widgets.DrawBoxSolid(new Rect(rect.x + 1f, yBottom - hindH, rect.width - 2f, hindH), ColHindmilk);
            if (foreH > 0.5f)
                Widgets.DrawBoxSolid(new Rect(rect.x + 1f, yBottom - fillH, rect.width - 2f, foreH), ColForemilk);
        }

        if (missingNipple)
            Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, rect.width, 2.5f), new Color(0.95f, 0.30f, 0.25f, 0.95f));

        Color border = mastitis ? new Color(1f, 0.28f, 0.28f, 0.95f)
            : (assim >= 0.99f ? ColStatusRemote
            : (engorged ? new Color(1f, 0.85f, 0.35f, 0.95f) : new Color(0.65f, 0.72f, 0.80f, 0.65f)));
        GUI.color = border;
        Widgets.DrawBox(rect);
        GUI.color = Color.white;
    }

    static void DrawOrganBladderCapsule(Pawn pawn, Rect rect)
    {
        if (!BodyPortResolver.IsPortPhysicallyPresent(pawn, UnifiedBodyPort.Urethra))
        {
            Widgets.DrawBoxSolid(rect, ColMissingMask);
            DrawCenteredTag(rect, "×", Color.gray);
            return;
        }
        var comp = FluidInfusionUtility.TryGet(pawn, FluidInfusionChamber.Bladder);
        float capMl = Mathf.Max(1f, FluidInfusionUtility.GetChamberCapacityMl(pawn, FluidInfusionChamber.Bladder));
        bool hasCath = CatheterUtility.TryGetActiveCatheter(pawn, out bool vOpen, out bool cLocked, out _, out BagHangPosition hang);
        float assim = LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.Urethra);

        if ((comp == null || comp.TotalAmount <= 0.001f) && !hasCath && assim < 0.01f) return;

        Widgets.DrawBoxSolid(rect, new Color(0.06f, 0.08f, 0.12f, 0.72f));
        DrawChamberVerticalSegments(rect, comp);
        Color border = cLocked ? ColStatusLocked
            : (assim >= 0.99f ? ColStatusRemote : new Color(0.55f, 0.85f, 0.98f, 0.85f));
        GUI.color = border;
        Widgets.DrawBox(rect);
        GUI.color = Color.white;

        if (hasCath && vOpen && hang != BagHangPosition.None)
        {
            string arrow = hang == BagHangPosition.HighInfuse ? "↑" : "↓";
            DrawCenteredTag(rect, arrow, Color.cyan);
        }
        else if (capMl > 0f && comp != null && comp.TotalAmount >= 0.85f)
        {
            DrawCenteredTag(rect, "!", Color.yellow);
        }
    }

    static void DrawOrganWombStrip(Pawn pawn, Rect rect)
    {
        var comp = FluidInfusionUtility.TryGet(pawn, FluidInfusionChamber.Womb);
        if (comp == null || comp.TotalAmount <= 0.001f) return;
        Rect strip = new(rect.x + 2f, rect.yMax - 6f, rect.width - 4f, 5f);
        Widgets.DrawBoxSolid(strip, new Color(0.08f, 0.08f, 0.10f, 0.75f));
        DrawChamberHorizontalSegments(strip, comp);
    }

    static void DrawOrganRectumCapsule(Pawn pawn, Rect rect)
    {
        if (!BodyPortResolver.IsPortPhysicallyPresent(pawn, UnifiedBodyPort.Anus))
        {
            Widgets.DrawBoxSolid(rect, ColMissingMask);
            DrawCenteredTag(rect, "×", Color.gray);
            return;
        }
        var comp = FluidInfusionUtility.TryGet(pawn, FluidInfusionChamber.Anus);
        bool sealedPlug = FluidInfusionUtility.IsChamberSealed(pawn, FluidInfusionChamber.Anus);
        float assim = LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.Anus);
        if ((comp == null || comp.TotalAmount <= 0.001f) && !sealedPlug && assim < 0.01f) return;

        Widgets.DrawBoxSolid(rect, new Color(0.08f, 0.07f, 0.12f, 0.72f));
        DrawChamberVerticalSegments(rect, comp);
        Color border = sealedPlug ? ColStatusLocked
            : (assim >= 0.99f ? ColStatusRemote : new Color(0.78f, 0.72f, 0.96f, 0.85f));
        GUI.color = border;
        Widgets.DrawBox(rect);
        GUI.color = Color.white;
    }

    static void DrawChamberVerticalSegments(Rect rect, HediffComp_FluidInfusion comp)
    {
        if (comp?.entries == null || comp.entries.Count == 0) return;
        float y = rect.yMax - 1f;
        float availH = Mathf.Max(0f, rect.height - 2f);
        for (int i = 0; i < comp.entries.Count; i++)
        {
            var e = comp.entries[i];
            if (e == null || e.amount <= 0.0001f) continue;
            float segH = Mathf.Clamp01(e.amount) * availH;
            y -= segH;
            if (y < rect.y + 1f) { segH -= (rect.y + 1f) - y; y = rect.y + 1f; }
            if (segH > 0.4f)
                Widgets.DrawBoxSolid(new Rect(rect.x + 1f, y, rect.width - 2f, segH), FluidAccessSnapshot.FluidColor(e.kind, e.sourceProducer));
        }
    }

    static void DrawChamberHorizontalSegments(Rect rect, HediffComp_FluidInfusion comp)
    {
        if (comp?.entries == null || comp.entries.Count == 0) return;
        float x = rect.x;
        float availW = rect.width;
        for (int i = 0; i < comp.entries.Count; i++)
        {
            var e = comp.entries[i];
            if (e == null || e.amount <= 0.0001f) continue;
            float segW = Mathf.Min(availW - (x - rect.x), Mathf.Clamp01(e.amount) * availW);
            if (segW > 0.4f)
            {
                Widgets.DrawBoxSolid(new Rect(x, rect.y, segW, rect.height), FluidAccessSnapshot.FluidColor(e.kind, e.sourceProducer));
                x += segW;
            }
        }
    }

    static void DrawPortDotIfRelevant(Pawn pawn, Comp_NanoBodysuit nano, UnifiedBodyPort port, Vector2 center)
    {
        bool locked = BodyPortResolver.IsPortLocked(pawn, port);
        bool blocked = BodyPortResolver.IsPortBlocked(pawn, port);
        float assim = LatexAssimilationSystem.GetPortAssimilationProgress(pawn, port);
        bool hasNano = nano != null && nano.BodyForm != NanoBodyForm.None;
        if (!locked && !blocked && assim < 0.99f && !hasNano) return;
        DrawStatusDot(new Rect(center.x - 3.5f, center.y - 3.5f, 7f, 7f), !blocked, locked, assim >= 0.99f);
    }

    static void DrawStatusDot(Rect dot, bool isOpen, bool isLocked, bool assimilated100)
    {
        Color fill = isLocked ? ColStatusLocked : (isOpen ? ColStatusOpen : ColStatusClosed);
        Widgets.DrawBoxSolid(dot, fill);
        GUI.color = assimilated100 ? ColStatusRemote : new Color(0f, 0f, 0f, 0.75f);
        Widgets.DrawBox(dot);
        GUI.color = Color.white;
    }

    static void DrawCenteredTag(Rect r, string text, Color color)
    {
        Text.Font = GameFont.Tiny;
        Text.Anchor = TextAnchor.MiddleCenter;
        GUI.color = color;
        Widgets.Label(r, text);
        GUI.color = Color.white;
    }

    static void RegisterTorsoHotzones(
        Pawn pawn,
        CompMilkCumMilkable milk,
        Rect leftBreastZone,
        Rect rightBreastZone,
        Rect bladderZone,
        Rect genitalsZone,
        Rect anusZone)
    {
        HandleZoneInteraction(pawn, leftBreastZone, UnifiedBodyPort.LeftBreast, BuildBreastTooltip(pawn, milk, true));
        HandleZoneInteraction(pawn, rightBreastZone, UnifiedBodyPort.RightBreast, BuildBreastTooltip(pawn, milk, false));
        HandleZoneInteraction(pawn, bladderZone, UnifiedBodyPort.Urethra, BuildChamberTooltip(pawn, FluidInfusionChamber.Bladder, UnifiedBodyPort.Urethra));
        HandleZoneInteraction(pawn, genitalsZone, UnifiedBodyPort.Genitals, BuildChamberTooltip(pawn, FluidInfusionChamber.Womb, UnifiedBodyPort.Genitals));
        HandleZoneInteraction(pawn, anusZone, UnifiedBodyPort.Anus, BuildChamberTooltip(pawn, FluidInfusionChamber.Anus, UnifiedBodyPort.Anus));
    }

    static void HandleZoneInteraction(Pawn pawn, Rect rect, UnifiedBodyPort port, string tip)
    {
        if (!string.IsNullOrEmpty(tip))
            TooltipHandler.TipRegion(rect, tip);
        Event e = Event.current;
        if (e != null && e.type == EventType.MouseDown && e.button == 1 && Mouse.IsOver(rect))
        {
            e.Use();
            NiceHealthTabQuickMenu.OpenForPort(pawn, port);
        }
    }

    static string BuildBreastTooltip(Pawn pawn, CompMilkCumMilkable milk, bool isLeft)
    {
        var sb = new StringBuilder();
        sb.Append((isLeft ? "MilkCum.PoolLeftBreast" : "MilkCum.PoolRightBreast").Translate());
        if (pawn.HasRealBreastLeafParts() && pawn.IsBreastSideMissing(isLeft))
        {
            sb.Append(": ").Append("MilkCum.NhtTipMissing".Translate());
        }
        else if (milk != null && pawn.IsLactating())
        {
            float cap = GetSideCapacitySum(pawn, isLeft, out float full);
            float ml = BreastVolumeMath.PoolUnitsToMl(full);
            float capMl = BreastVolumeMath.PoolUnitsToMl(cap);
            sb.Append($": {ml:0}/{capMl:0} mL");
            if (pawn.HasRealBreastLeafParts() && pawn.IsNippleSideMissing(isLeft))
                sb.Append(" · ").Append("MilkCum.NhtTipNippleMissing".Translate());
            if (HasSideMastitis(milk, isLeft))
                sb.Append(" · ").Append("MilkCum.NhtTipMastitis".Translate());
        }
        float assim = LatexAssimilationSystem.GetPortAssimilationProgress(
            pawn, isLeft ? UnifiedBodyPort.LeftBreast : UnifiedBodyPort.RightBreast);
        if (assim > 0.01f)
            sb.Append($" · {assim:P0}");
        if (BodyPortResolver.IsPortLocked(pawn, isLeft ? UnifiedBodyPort.LeftBreast : UnifiedBodyPort.RightBreast))
            sb.Append(" · ").Append("MilkCum.NhtTipLocked".Translate());
        sb.AppendLine();
        sb.Append("MilkCum.NhtTipRightClick".Translate());
        return sb.ToString();
    }

    static string BuildChamberTooltip(Pawn pawn, FluidInfusionChamber chamber, UnifiedBodyPort port)
    {
        var sb = new StringBuilder();
        string titleKey = chamber switch
        {
            FluidInfusionChamber.Bladder => "MilkCum.FluidAccessChamberBladder",
            FluidInfusionChamber.Anus => "MilkCum.FluidAccessChamberAnusCum",
            _ => "MilkCum.FluidAccessChamberWomb"
        };
        sb.Append(titleKey.Translate());
        var comp = FluidInfusionUtility.TryGet(pawn, chamber);
        float capMl = FluidInfusionUtility.GetChamberCapacityMl(pawn, chamber);
        float occMl = (comp != null ? Mathf.Clamp01(comp.TotalAmount) : 0f) * capMl;
        if (capMl > 0f)
            sb.Append($": {occMl:0}/{capMl:0} mL");
        if (chamber == FluidInfusionChamber.Bladder && CatheterUtility.TryGetActiveCatheter(pawn, out bool vOpen, out _, out _, out BagHangPosition hang))
            sb.Append($" · {(vOpen ? Comp_Catheter.HangLabel(hang) : "MilkCum.NhtPumpModeOff".Translate().ToString())}");
        float assim = LatexAssimilationSystem.GetPortAssimilationProgress(pawn, port);
        if (assim > 0.01f)
            sb.Append($" · {assim:P0}");
        if (BodyPortResolver.IsPortLocked(pawn, port))
            sb.Append(" · ").Append("MilkCum.NhtTipLocked".Translate());
        sb.AppendLine();
        sb.Append("MilkCum.NhtTipRightClick".Translate());
        return sb.ToString();
    }

    static string BuildHeadTooltip(bool blocked, bool locked, float assim)
    {
        var sb = new StringBuilder();
        sb.Append("MilkCum.NhtTipMouth".Translate());
        if (locked) sb.Append(" · ").Append("MilkCum.NhtTipLocked".Translate());
        else if (blocked) sb.Append(" · ").Append("MilkCum.NhtTipBlocked".Translate());
        if (assim > 0.01f) sb.Append($" · {assim:P0}");
        sb.AppendLine();
        sb.Append("MilkCum.NhtTipRightClick".Translate());
        return sb.ToString();
    }

    static float GetSideCapacitySum(Pawn pawn, bool isLeft, out float fullSum)
    {
        fullSum = 0f;
        float capSum = 0f;
        var milk = pawn?.CompMilkCumMilkable();
        if (milk == null) return 0f;
        pawn.GetBreastPoolEntries(OverlayPoolScratch);
        for (int i = 0; i < OverlayPoolScratch.Count; i++)
        {
            var e = OverlayPoolScratch[i];
            if (e.IsLeft != isLeft) continue;
            capSum += Mathf.Max(0f, e.Capacity);
            fullSum += Mathf.Max(0f, milk.GetFullnessForKey(e.Key));
        }
        return capSum;
    }

    static bool HasSideMastitis(CompMilkCumMilkable milk, bool isLeft)
    {
        if (milk?.MastitisInflamedSides == null) return false;
        string suffix = isLeft ? "_L" : "_R";
        foreach (string key in milk.MastitisInflamedSides)
        {
            if (key != null && key.EndsWith(suffix, StringComparison.Ordinal))
                return true;
        }
        return false;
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
        int level = PortablePumpVisualHelper.OrganSizeTier(pump);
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

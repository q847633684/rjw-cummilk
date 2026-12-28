using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;
using HarmonyLib;
using MilkCum.Core;
using MilkCum.Milk.Comps;
using MilkCum.Milk.Cultivation;
using MilkCum.Milk.Data;
using MilkCum.Milk.Fluids;
using MilkCum.Milk.Helpers;
using MilkCum.Milk.Permissions;
using MilkCum.Milk.SiblingBond;
using MilkCum.UI;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace MilkCum.Compat;

/// <summary>
/// Nice Health Tab 纸娃娃兼容叠层（与 NHT - RJW Genitalia 协同）：
/// - 屏蔽 NHT - RJW Genitalia 右侧 3 个面板（子宫/肛门/纵排面板），保留其 309 张手绘身体器官真 PNG。
/// - 不画任何 C# 纸娃娃简笔画器官，也不在纸娃娃内脏视图画奶量/腔室液位条（动态液位统一在 X-Ray 2.0 窗查看）。
/// - 只叠加真实穿戴 PNG（溢乳垫/便携泵/湿痕）+ 坏状态微标（缺失/乳腺炎/锁闭），并在右侧放置：
///   1) 正向双乳缩略按钮（左键直接打开左右双乳 X-Ray 全窗，右键双乳权限菜单）
///   2) 骨盆三腔室缩略按钮（顶部附 Menstruation 经期进度条；左键直接打开骨盆三腔室 X-Ray 全窗，右键总览菜单）
/// - 支持左键部位筛选联动 NHT 右侧列表（HoverFilterPart），全局成年门控 pawn.IsAdult()。
/// </summary>
[StaticConstructorOnStartup]
static class NiceHealthTabDollOverlay
{
    const string WetRoot = "Things/Pawn/Humanlike/Apparel/WetStain/WetStain";

    static readonly List<BreastPoolEntry> OverlayPoolScratch = new(8);

    static readonly Color ColStatusClosed = new(0.95f, 0.78f, 0.28f, 0.95f);
    static readonly Color ColStatusLocked = new(0.95f, 0.30f, 0.30f, 0.95f);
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
    static FieldInfo _widgetCtxField;
    static Texture2D _wetFront;
    static readonly Dictionary<string, Texture2D> SouthTexCache = new(32);
    static readonly Dictionary<string, string> WetPathCache = new(8);
    static readonly Dictionary<string, Texture2D> FrontBreastTexCache = new(16);
    static Texture2D _frontThumbOverride;
    static bool _frontThumbChecked;

    static BodyPartRecord _pinnedFilterPart;
    static int _pinnedFilterPawnId = -1;

    static bool? _hasNhtGenitalia;
    static bool HasNhtGenitalia => _hasNhtGenitalia ??= ModsConfig.IsActive("zoc2k.nicehealthtab.rjwgenitalia");

    internal static void ClearTransientCaches()
    {
        SouthTexCache.Clear();
        WetPathCache.Clear();
        FrontBreastTexCache.Clear();
        _pinnedFilterPart = null;
        _pinnedFilterPawnId = -1;
    }

    static Texture2D GetSouthTexCached(string basePath)
    {
        if (basePath.NullOrEmpty()) return null;
        if (SouthTexCache.TryGetValue(basePath, out var cached)) return cached;
        var tex = ContentFinder<Texture2D>.Get($"{basePath}_south", reportFailure: false);
        SouthTexCache[basePath] = tex;
        return tex;
    }

    static string GetWetPathCached(string root)
    {
        if (WetPathCache.TryGetValue(root, out var wetPath)) return wetPath;
        wetPath = root.Replace("_Dry", "_Wet");
        WetPathCache[root] = wetPath;
        return wetPath;
    }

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
                ? AccessTools.Method(partDefType, "GetRect", new[] { typeof(Rect), typeof(Rect), typeof(Vector2) })
                : null;

            if (_contextType == null || _dollType == null || _bboxField == null || _getRectMethod == null)
                return;

            if (_pawnField != null) _ctxPawnGetter = CompileFieldGetter<Pawn>(_pawnField);
            if (_armorField != null) _ctxArmorGetter = CompileFieldGetter<bool>(_armorField);
            if (_filterField != null) _ctxFilterGetter = CompileFilterGetter(_filterField);
            _dollBboxGetter = CompileFieldGetter<Rect>(_bboxField);
            _partRectGetter = CompileGetRect(_getRectMethod);

            var prefix = new HarmonyMethod(typeof(NiceHealthTabDollOverlay), nameof(SuppressStrayAnusPart_Prefix));
            var postfix = new HarmonyMethod(typeof(NiceHealthTabDollOverlay), nameof(DrawPartPostfix));
            int n = 0;
            n += PatchRenderer(harmony, "NiceHealthTab.DollPartRenderer", prefix, postfix);
            n += PatchRenderer(harmony, "NiceHealthTab.DollDrawer", prefix, postfix);

            // 挂接 NHT DollWidget：右侧双 X-Ray 按钮 + 左键部位筛选联动
            Type widgetType = GenTypes.GetTypeInAnyAssembly("NiceHealthTab.DollWidget");
            if (widgetType != null)
            {
                _widgetCtxField = AccessTools.Field(widgetType, "ctx");
                MethodInfo drawOverlay = AccessTools.Method(widgetType, "DrawOverlay");
                if (drawOverlay != null)
                {
                    harmony.Patch(drawOverlay, postfix: new HarmonyMethod(typeof(NiceHealthTabDollOverlay), nameof(DrawDollOverlay_Postfix)));
                    n++;
                }
                MethodInfo getHoverFilter = AccessTools.Method(widgetType, "get_HoverFilterPart");
                if (getHoverFilter != null && getHoverFilter.ReturnType == typeof(BodyPartRecord))
                    harmony.Patch(getHoverFilter, postfix: new HarmonyMethod(typeof(NiceHealthTabDollOverlay), nameof(GetHoverFilterPart_Postfix)));
            }

            // 移除 NHT - RJW Genitalia 右侧 3 个面板（子宫/肛门/纵排面板），保留其主纸娃娃 309 张手绘器官 PNG
            if (HasNhtGenitalia)
            {
                var suppress = new HarmonyMethod(typeof(NiceHealthTabDollOverlay), nameof(SuppressNhtRjwPanel_Prefix));
                Type panelType = GenTypes.GetTypeInAnyAssembly("NHTRJWGenitalia.PanelRenderer");
                if (panelType != null)
                {
                    MethodInfo mPre = AccessTools.Method(panelType, "DrawMainDollPrefix");
                    if (mPre != null) harmony.Patch(mPre, prefix: suppress);
                    MethodInfo mPost = AccessTools.Method(panelType, "DrawOverlayPostfix");
                    if (mPost != null) harmony.Patch(mPost, prefix: suppress);
                }
                Type anusWinType = GenTypes.GetTypeInAnyAssembly("NHTRJWGenitalia.AnusWindow");
                if (anusWinType != null)
                {
                    MethodInfo mPrep = AccessTools.Method(anusWinType, "Prepare", new[] { typeof(bool) });
                    if (mPrep != null) harmony.Patch(mPrep, prefix: suppress);
                }
            }

            _ready = n > 0;
            if (_ready)
                Log.Message("[MilkCum] Nice Health Tab doll overlay active (NHT-RJW panels replaced, zero procedural doll doodles).");
        }
        catch (Exception ex)
        {
            Log.Warning($"[MilkCum] Nice Health Tab doll overlay skipped: {ex.Message}");
        }
    }

    static bool SuppressNhtRjwPanel_Prefix() => !MilkCumSettings.nhtUseAtlasOverview;

    static bool SuppressStrayAnusPart_Prefix(object[] __args)
    {
        if (!MilkCumSettings.nhtUseAtlasOverview || !HasNhtGenitalia || __args == null) return true;
        for (int i = 0; i < __args.Length; i++)
        {
            if (__args[i] is Def d && d.defName != null
                && (d.defName.StartsWith("NHTRJW_Anus_", StringComparison.Ordinal)
                    || d.defName.StartsWith("NHTRJW_OuterAnus_", StringComparison.Ordinal)))
            {
                return false;
            }
        }
        return true;
    }

    static Func<object, T> CompileFieldGetter<T>(FieldInfo field)
    {
        var obj = Expression.Parameter(typeof(object), "o");
        Expression access = Expression.Field(Expression.Convert(obj, field.DeclaringType), field);
        if (access.Type != typeof(T)) access = Expression.Convert(access, typeof(T));
        return Expression.Lambda<Func<object, T>>(access, obj).Compile();
    }

    static Func<object, int> CompileFilterGetter(FieldInfo field)
    {
        var obj = Expression.Parameter(typeof(object), "o");
        Expression access = Expression.Field(Expression.Convert(obj, field.DeclaringType), field);
        if (access.Type != typeof(int)) access = Expression.Convert(access, typeof(int));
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

    static int PatchRenderer(Harmony harmony, string typeName, HarmonyMethod prefix, HarmonyMethod postfix)
    {
        var t = GenTypes.GetTypeInAnyAssembly(typeName);
        var draw = t != null ? AccessTools.Method(t, "DrawPart") : null;
        if (draw == null) return 0;
        harmony.Patch(draw, prefix: prefix, postfix: postfix);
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
            if (armor || !pawn.RaceProps.Humanlike || !pawn.IsAdult()) return;

            bool isTorso = partDef?.defName != null && partDef.defName.EndsWith("Torso", StringComparison.Ordinal);
            bool isHead = !isTorso && partDef?.defName != null && partDef.defName.EndsWith("Head", StringComparison.Ordinal);
            if (!isTorso && !isHead) return;

            var bbox = _dollBboxGetter(doll);
            var partRect = _partRectGetter(partDef, bbox, dollRect, offset);
            if (partRect.width < 18f || partRect.height < 18f) return;

            bool organView = filterMode != 0;
            Rect bodyTorso = GetVisibleTorsoRect(partDef, partRect);
            if (isHead)
                DrawHeadOverlay(pawn, partRect);
            else if (organView)
                DrawOrganViewOnTorso(pawn, bodyTorso);
            else
                DrawOuterViewOnTorso(pawn, bodyTorso);
        }
        catch (Exception ex)
        {
            GUI.color = Color.white;
            Log.WarningOnce($"[MilkCum] Nice Health Tab doll overlay frame error: {ex.Message}", 0x4E485433);
        }
    }

    static Rect GetVisibleTorsoRect(Def partDef, Rect rawRect)
    {
        string dn = partDef?.defName ?? string.Empty;
        float x0 = 0.152f, x1 = 0.828f, y0 = 0.197f, y1 = 0.795f;
        if (dn.IndexOf("Male", StringComparison.OrdinalIgnoreCase) >= 0 && dn.IndexOf("Female", StringComparison.OrdinalIgnoreCase) < 0)
        { x0 = 0.137f; x1 = 0.844f; y0 = 0.162f; y1 = 0.834f; }
        else if (dn.IndexOf("Fat", StringComparison.OrdinalIgnoreCase) >= 0)
        { x0 = 0.246f; x1 = 0.752f; y0 = 0.121f; y1 = 0.877f; }
        else if (dn.IndexOf("Hulk", StringComparison.OrdinalIgnoreCase) >= 0)
        { x0 = 0.248f; x1 = 0.750f; y0 = 0.152f; y1 = 0.842f; }
        else if (dn.IndexOf("Kid", StringComparison.OrdinalIgnoreCase) >= 0)
        { x0 = 0.188f; x1 = 0.809f; y0 = 0.230f; y1 = 0.764f; }
        return new Rect(
            rawRect.x + rawRect.width * x0,
            rawRect.y + rawRect.height * y0,
            rawRect.width * (x1 - x0),
            rawRect.height * (y1 - y0));
    }

    static void DrawHeadOverlay(Pawn pawn, Rect headRect)
    {
        bool blocked = BodyPortResolver.IsMouthBlocked(pawn, out _);
        bool locked = BodyPortResolver.IsPortLocked(pawn, UnifiedBodyPort.Head);
        if (blocked || locked)
        {
            var prev = GUI.color;
            DrawBadStatusDot(new Rect(headRect.center.x - 3.5f, headRect.yMax - headRect.height * 0.28f, 7f, 7f), locked);
            GUI.color = prev;
        }
        HandleZoneInteraction(pawn, headRect, UnifiedBodyPort.Head, BuildHeadTooltip(pawn, blocked, locked));
    }

    static void DrawOuterViewOnTorso(Pawn pawn, Rect torso)
    {
        var levels = BodyFluidVisualHelper.Read(pawn);
        Rect chest = UpperChest(torso);
        Rect pelvis = PelvisBand(torso);
        Rect rightBreastZone = new(chest.x, chest.y, chest.width * 0.5f, chest.height);
        Rect leftBreastZone = new(chest.x + chest.width * 0.5f, chest.y, chest.width * 0.5f, chest.height);
        Rect bladderZone = new(torso.x + torso.width * 0.30f, torso.y + torso.height * 0.54f, torso.width * 0.40f, torso.height * 0.17f);
        Rect genitalsZone = new(torso.x + torso.width * 0.30f, torso.y + torso.height * 0.72f, torso.width * 0.38f, torso.height * 0.22f);
        Rect anusZone = new(torso.x + torso.width * 0.68f, torso.y + torso.height * 0.72f, torso.width * 0.26f, torso.height * 0.22f);

        var pad = GetWornNursingPad(pawn);
        var pump = Comp_PortableBreastPump.GetWornBreastPump(pawn);
        var milk = pawn.CompMilkCumMilkable();

        var prevColor = GUI.color;
        var prevFont = Text.Font;
        var prevAnchor = Text.Anchor;
        try
        {
            // 仅叠加乳井真实穿戴 PNG（溢乳垫/湿痕/便携吸奶泵）与坏状态微标
            if (pad != null) DrawNursingPad(pad, chest);
            if (levels.Milk01 > 0.05f) DrawWet(chest, Mathf.Clamp01(levels.Milk01), new Color(1f, 1f, 1f, 0.92f));
            if (levels.Cum01 > 0.05f) DrawWet(pelvis, Mathf.Clamp01(levels.Cum01) * 0.9f, new Color(1f, 0.96f, 0.82f, 0.88f));
            if (levels.GirlCum01 > 0.05f)
            {
                var g = new Rect(pelvis.x + pelvis.width * 0.08f, pelvis.y, pelvis.width * 0.84f, pelvis.height * 0.9f);
                DrawWet(g, Mathf.Clamp01(levels.GirlCum01) * 0.85f, new Color(1f, 0.72f, 0.86f, 0.82f));
            }
            if (pump != null) DrawPump(pump, chest);

            DrawBadBreastSideHints(pawn, milk, leftBreastZone, isLeft: true);
            DrawBadBreastSideHints(pawn, milk, rightBreastZone, isLeft: false);

            DrawBadPortDotIfNeeded(pawn, UnifiedBodyPort.Breasts, new Vector2(chest.center.x, chest.y + 4f));
            DrawBadPortDotIfNeeded(pawn, UnifiedBodyPort.Urethra, new Vector2(bladderZone.center.x, bladderZone.center.y));
            DrawBadPortDotIfNeeded(pawn, UnifiedBodyPort.Genitals, new Vector2(genitalsZone.center.x, genitalsZone.yMax - 6f));
            DrawBadPortDotIfNeeded(pawn, UnifiedBodyPort.Anus, new Vector2(anusZone.center.x, anusZone.center.y));

            XRayOverlayRegistry.DrawSlotOverlays(torso, pawn, XRayOverlaySlot.DollOuter, pawn.gender == Gender.Male, 0f, false);
        }
        finally
        {
            GUI.color = prevColor;
            Text.Font = prevFont;
            Text.Anchor = prevAnchor;
        }

        RegisterTorsoHotzones(pawn, milk, leftBreastZone, rightBreastZone, bladderZone, genitalsZone, anusZone);
    }

    static void DrawOrganViewOnTorso(Pawn pawn, Rect torso)
    {
        // 内脏视图不画任何奶量/膀胱/子宫/直肠进度条；仅显示坏状态（缺失/乳腺炎/锁闭）与交互热区
        Rect chest = UpperChest(torso);
        Rect rightBreastZone = new(torso.x - 4f, chest.y + 4f, 16f, chest.height - 8f);
        Rect leftBreastZone = new(torso.xMax - 12f, chest.y + 4f, 16f, chest.height - 8f);
        Rect bladderZone = new(torso.x + torso.width * 0.22f, torso.y + torso.height * 0.78f, torso.width * 0.26f, torso.height * 0.22f);
        Rect genitalsZone = new(torso.x + torso.width * 0.28f, torso.y + torso.height * 0.68f, torso.width * 0.44f, torso.height * 0.26f);
        Rect anusZone = new(torso.x + torso.width * 0.64f, torso.y + torso.height * 0.78f, torso.width * 0.24f, torso.height * 0.24f);

        var milk = pawn.CompMilkCumMilkable();
        var prevColor = GUI.color;
        var prevFont = Text.Font;
        var prevAnchor = Text.Anchor;
        try
        {
            DrawBadBreastSideHints(pawn, milk, leftBreastZone, isLeft: true);
            DrawBadBreastSideHints(pawn, milk, rightBreastZone, isLeft: false);
            DrawBadPortDotIfNeeded(pawn, UnifiedBodyPort.Urethra, bladderZone.center);
            DrawBadPortDotIfNeeded(pawn, UnifiedBodyPort.Genitals, new Vector2(genitalsZone.center.x, genitalsZone.yMax - 6f));
            DrawBadPortDotIfNeeded(pawn, UnifiedBodyPort.Anus, anusZone.center);

            XRayOverlayRegistry.DrawSlotOverlays(torso, pawn, XRayOverlaySlot.DollOrgan, pawn.gender == Gender.Male, 0f, false);
        }
        finally
        {
            GUI.color = prevColor;
            Text.Font = prevFont;
            Text.Anchor = prevAnchor;
        }

        RegisterTorsoHotzones(pawn, milk, leftBreastZone, rightBreastZone, bladderZone, genitalsZone, anusZone);
    }

    static void DrawBadBreastSideHints(Pawn pawn, CompMilkCumMilkable milk, Rect zone, bool isLeft)
    {
        if (pawn.HasRealBreastLeafParts())
        {
            if (pawn.IsBreastSideMissing(isLeft))
            {
                Widgets.DrawBoxSolid(zone.ContractedBy(3f), ColMissingMask);
                DrawCenteredTag(zone, "×", Color.red);
                return;
            }
            if (pawn.IsNippleSideMissing(isLeft))
            {
                Rect nRect = new(zone.center.x - 4f, zone.center.y - 4f, 8f, 8f);
                Widgets.DrawBoxSolid(nRect, new Color(0.55f, 0.12f, 0.12f, 0.80f));
                GUI.color = new Color(1f, 0.65f, 0.30f, 0.95f);
                Widgets.DrawBox(nRect);
                GUI.color = Color.white;
            }
        }
        if (HasSideMastitis(milk, isLeft))
            Widgets.DrawBoxSolid(zone.ContractedBy(2f), new Color(0.95f, 0.22f, 0.22f, 0.24f));
    }

    static void DrawBadPortDotIfNeeded(Pawn pawn, UnifiedBodyPort port, Vector2 center)
    {
        bool locked = BodyPortResolver.IsPortLocked(pawn, port);
        bool blocked = BodyPortResolver.IsPortBlocked(pawn, port);
        if (!locked && !blocked) return;
        DrawBadStatusDot(new Rect(center.x - 3.5f, center.y - 3.5f, 7f, 7f), locked);
    }

    static void DrawBadStatusDot(Rect dot, bool isLocked)
    {
        Widgets.DrawBoxSolid(dot, isLocked ? ColStatusLocked : ColStatusClosed);
        GUI.color = new Color(0f, 0f, 0f, 0.78f);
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
        BodyPartRecord targetPart = ResolveTargetBodyPart(pawn, port);
        if (targetPart != null && _pinnedFilterPart == targetPart && _pinnedFilterPawnId == pawn.thingIDNumber)
        {
            Color prevC = GUI.color;
            GUI.color = new Color(0.45f, 0.88f, 1f, 0.72f);
            Widgets.DrawBox(rect);
            GUI.color = prevC;
        }
        if (!string.IsNullOrEmpty(tip))
            TooltipHandler.TipRegion(rect, tip);
        Event e = Event.current;
        if (e != null && e.type == EventType.MouseDown && Mouse.IsOver(rect))
        {
            if (e.button == 1)
            {
                e.Use();
                NiceHealthTabQuickMenu.OpenForPort(pawn, port);
            }
            else if (e.button == 0 && targetPart != null)
            {
                e.Use();
                if (_pinnedFilterPawnId == pawn.thingIDNumber && _pinnedFilterPart == targetPart)
                    _pinnedFilterPart = null;
                else
                {
                    _pinnedFilterPart = targetPart;
                    _pinnedFilterPawnId = pawn.thingIDNumber;
                }
                SoundDefOf.Click.PlayOneShotOnCamera();
            }
        }
    }

    static BodyPartRecord ResolveTargetBodyPart(Pawn pawn, UnifiedBodyPort port)
    {
        var parts = pawn?.RaceProps?.body?.AllParts;
        if (parts == null) return null;
        string primary = port switch
        {
            UnifiedBodyPort.LeftBreast => "MilkCum_LeftBreast",
            UnifiedBodyPort.RightBreast => "MilkCum_RightBreast",
            UnifiedBodyPort.Urethra => "MilkCum_Bladder",
            UnifiedBodyPort.Genitals => "Genitals",
            UnifiedBodyPort.Anus => "MilkCum_Rectum",
            UnifiedBodyPort.Head => "Head",
            _ => null,
        };
        string fallback = port switch
        {
            UnifiedBodyPort.LeftBreast or UnifiedBodyPort.RightBreast => "Chest",
            UnifiedBodyPort.Genitals => "ReproductiveOrgans",
            UnifiedBodyPort.Anus => "Anus",
            _ => null,
        };
        BodyPartRecord foundFallback = null;
        BodyPartRecord pelvisFallback = null;
        for (int i = 0; i < parts.Count; i++)
        {
            BodyPartRecord bpr = parts[i];
            string dn = bpr?.def?.defName;
            if (dn == null) continue;
            if (primary != null && dn == primary) return bpr;
            if (fallback != null && dn == fallback && foundFallback == null) foundFallback = bpr;
            if (dn == "Pelvis" && pelvisFallback == null) pelvisFallback = bpr;
        }
        return foundFallback ?? ((port == UnifiedBodyPort.Urethra || port == UnifiedBodyPort.Genitals || port == UnifiedBodyPort.Anus) ? pelvisFallback : null);
    }

    static void GetHoverFilterPart_Postfix(object __instance, ref BodyPartRecord __result)
    {
        if (_pinnedFilterPart == null || __instance == null || _widgetCtxField == null) return;
        object ctx = _widgetCtxField.GetValue(__instance);
        if (ctx == null) return;
        Pawn pawn = _ctxPawnGetter?.Invoke(ctx);
        if (pawn != null && pawn.IsAdult() && _pinnedFilterPawnId == pawn.thingIDNumber)
            __result = _pinnedFilterPart;
    }

    public static void DrawDollOverlay_Postfix(object __instance, object[] __args)
    {
        if (!_ready || __instance == null || _widgetCtxField == null || __args == null) return;
        try
        {
            object ctx = _widgetCtxField.GetValue(__instance);
            if (ctx == null) return;
            Pawn pawn = _ctxPawnGetter?.Invoke(ctx);
            if (pawn == null || !pawn.RaceProps.Humanlike) return;
            if (_ctxArmorGetter != null && _ctxArmorGetter(ctx)) return;
            if (!pawn.IsAdult())
            {
                if (_pinnedFilterPawnId == pawn.thingIDNumber) _pinnedFilterPart = null;
                return;
            }

            Rect dollRect = default;
            bool gotRect = false;
            for (int i = 0; i < __args.Length; i++)
            {
                if (__args[i] is Rect r && r.width > 60f && r.height > 80f)
                {
                    dollRect = r;
                    gotRect = true;
                    break;
                }
            }
            if (!gotRect) return;

            var prevColor = GUI.color;
            var prevFont = Text.Font;
            var prevAnchor = Text.Anchor;
            try
            {
                Text.Font = GameFont.Tiny;

                // 一键切换钮：右上角「切回原版 / 切到图谱」（兼容 NHT 与所有 NHT 次模组）
                string swLbl = MilkCumSettings.nhtUseAtlasOverview
                    ? "MilkCum.NhtSwitchToVanilla".Translate().ToString()
                    : "MilkCum.NhtSwitchToAtlas".Translate().ToString();
                float swW = Mathf.Clamp(Text.CalcSize(swLbl).x + 12f, 58f, Mathf.Min(110f, dollRect.width * 0.45f));
                Rect swRect = new(dollRect.xMax - swW - 4f, dollRect.y + 4f, swW, 20f);

                if (MilkCumSettings.nhtUseAtlasOverview)
                {
                    DrawFullBodyAtlasViewport(dollRect, pawn, swRect);
                }

                // 仅在激活左键部位筛选时于左上角显示清除钮
                if (_pinnedFilterPawnId == pawn.thingIDNumber && _pinnedFilterPart != null)
                {
                    string fLbl = $"× {_pinnedFilterPart.LabelCap}";
                    float fw = Mathf.Clamp(Text.CalcSize(fLbl).x + 10f, 44f, dollRect.width * 0.50f);
                    if (UiFlowLayout.DrawButton(new Rect(dollRect.x + 6f, dollRect.y + 4f, fw, 19f), fLbl, UiBtnTone.Active))
                        _pinnedFilterPart = null;
                }

                // 绘制一键切换按钮在最顶层，确保任何模式下都可立即切换
                TooltipHandler.TipRegion(swRect, "MilkCum.NhtSwitchTip".Translate());
                if (UiFlowLayout.DrawButton(swRect, swLbl, MilkCumSettings.nhtUseAtlasOverview ? UiBtnTone.Active : UiBtnTone.Base))
                {
                    MilkCumSettings.nhtUseAtlasOverview = !MilkCumSettings.nhtUseAtlasOverview;
                    LoadedModManager.GetMod<MilkCumMod>()?.WriteSettings();
                    SoundDefOf.Click.PlayOneShotOnCamera();
                }

                if (!MilkCumSettings.nhtUseAtlasOverview)
                {
                    // 原版 NHT 模式下保留右下角两个直达缩略按钮，不影响原版纸娃娃及次模组面板
                    float thumbSz = 42f;
                    float tx = dollRect.xMax - thumbSz - 4f;
                    Rect mamThumb = new(tx, dollRect.yMax - thumbSz * 2f - 10f, thumbSz, thumbSz);
                    Rect pelThumb = new(tx, dollRect.yMax - thumbSz - 4f, thumbSz, thumbSz);
                    DrawDirectXRayButton(mamThumb, pawn, isPelvic: false);
                    DrawDirectXRayButton(pelThumb, pawn, isPelvic: true);
                }

                // 左下角太极微章（仅激活双修/兄妹契约时显示）
                DrawTaijiMedallionIfRelevant(new Rect(dollRect.x + 6f, dollRect.yMax - 40f, 32f, 32f), pawn);
            }
            finally
            {
                GUI.color = prevColor;
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
            }
        }
        catch (Exception ex)
        {
            Log.WarningOnce($"[MilkCum] NHT DrawOverlay hook error: {ex.Message}", 0x4E485432);
        }
    }

    static void DrawFullBodyAtlasViewport(Rect dollRect, Pawn pawn, Rect toggleRect)
    {
        bool hasV = false;
        bool hasP = false;
        try { hasV = Genital_Helper.has_vagina(pawn); hasP = Genital_Helper.has_penis_fertile(pawn) || Genital_Helper.has_penis_infertile(pawn); } catch { }
        bool isFuta = hasV && hasP;
        bool isMale = !hasV && (hasP || pawn.gender == Gender.Male);

        Texture2D bodyTex = XRayV2Renderer.GetFullBodyTexture(isMale, isFuta);
        if (bodyTex == null) return;

        UiFlowLayout.DrawBox(dollRect, AnatomyXRayTextures.ColCardBg, new Color(0.24f, 0.34f, 0.44f, 0.90f));
        Rect imgArea = dollRect.ContractedBy(4f);
        float texAspect = (float)bodyTex.width / Mathf.Max(1f, bodyTex.height);
        float areaAspect = imgArea.width / Mathf.Max(1f, imgArea.height);
        Rect drawRect;
        if (areaAspect > texAspect)
        {
            float dw = imgArea.height * texAspect;
            drawRect = new Rect(imgArea.center.x - dw * 0.5f, imgArea.y, dw, imgArea.height);
        }
        else
        {
            float dh = imgArea.width / texAspect;
            drawRect = new Rect(imgArea.x, imgArea.center.y - dh * 0.5f, imgArea.width, dh);
        }
        GUI.color = Color.white;
        GUI.DrawTexture(drawRect, bodyTex, ScaleMode.StretchToFill);

        // 乳井专属详图热区（左键打开对应单器官高精小窗，右键快捷菜单）
        DrawAtlasOrganDot(drawRect, 0.50f, 0.175f, new Color(0.96f, 0.45f, 0.72f, 0.92f), "MilkCum.XRayTabHeadOral".Translate(), pawn, AnatomyXRayTab.HeadOral, UnifiedBodyPort.Head);
        if (!isMale || isFuta)
        {
            DrawAtlasOrganDot(drawRect, 0.42f, 0.315f, new Color(0.96f, 0.62f, 0.12f, 0.92f), "MilkCum.XRayTabMammary".Translate(), pawn, AnatomyXRayTab.Mammary, UnifiedBodyPort.LeftBreast);
            DrawAtlasOrganDot(drawRect, 0.58f, 0.315f, new Color(0.96f, 0.62f, 0.12f, 0.92f), "MilkCum.XRayTabMammary".Translate(), pawn, AnatomyXRayTab.Mammary, UnifiedBodyPort.RightBreast);
        }
        DrawAtlasOrganDot(drawRect, 0.54f, 0.390f, new Color(0.92f, 0.76f, 0.34f, 0.92f), "MilkCum.XRayTabStomach".Translate(), pawn, AnatomyXRayTab.Stomach, UnifiedBodyPort.None);
        DrawAtlasOrganDot(drawRect, 0.50f, 0.505f, new Color(0.92f, 0.72f, 0.12f, 0.92f), "MilkCum.XRayTabBladder".Translate(), pawn, AnatomyXRayTab.Bladder, UnifiedBodyPort.Urethra);
        if (hasV || isFuta)
            DrawAtlasOrganDot(drawRect, 0.50f, 0.462f, new Color(0.98f, 0.45f, 0.52f, 0.92f), "MilkCum.XRayTabUterus".Translate(), pawn, AnatomyXRayTab.UterusVagina, UnifiedBodyPort.Genitals);
        if (hasP || isMale || isFuta)
            DrawAtlasOrganDot(drawRect, 0.56f, 0.515f, new Color(0.76f, 0.52f, 0.98f, 0.92f), "MilkCum.XRayTabPenis".Translate(), pawn, AnatomyXRayTab.PenisProstate, UnifiedBodyPort.Genitals);
        DrawAtlasOrganDot(drawRect, 0.44f, 0.480f, new Color(0.98f, 0.46f, 0.12f, 0.92f), "MilkCum.XRayTabRectum".Translate(), pawn, AnatomyXRayTab.Rectum, UnifiedBodyPort.Anus);

        // 原版身体部位筛选热区（左键直接过滤右侧健康栏）
        DrawAtlasVanillaDot(drawRect, 0.50f, 0.090f, "Brain", pawn);
        DrawAtlasVanillaDot(drawRect, 0.53f, 0.290f, "Heart", pawn);
        DrawAtlasVanillaDot(drawRect, 0.45f, 0.270f, "Lung", pawn);
        DrawAtlasVanillaDot(drawRect, 0.46f, 0.375f, "Liver", pawn);
        DrawAtlasVanillaDot(drawRect, 0.72f, 0.380f, "Arm", pawn);
        DrawAtlasVanillaDot(drawRect, 0.42f, 0.740f, "Leg", pawn);
    }

    static void DrawAtlasOrganDot(Rect imgRect, float u, float v, Color col, string tip, Pawn pawn, AnatomyXRayTab tab, UnifiedBodyPort port)
    {
        Rect dot = new(imgRect.x + imgRect.width * u - 5.5f, imgRect.y + imgRect.height * v - 5.5f, 11f, 11f);
        Widgets.DrawBoxSolid(dot, col);
        Widgets.DrawBox(dot, 1);
        if (!Mouse.IsOver(dot)) return;
        Widgets.DrawHighlight(dot);
        TooltipHandler.TipRegion(dot, tip);
        Event e = Event.current;
        if (e != null && e.type == EventType.MouseDown)
        {
            if (e.button == 0)
            {
                e.Use();
                Window_AnatomyXRay.Open(pawn, tab);
                SoundDefOf.Click.PlayOneShotOnCamera();
            }
            else if (e.button == 1 && port != UnifiedBodyPort.None)
            {
                e.Use();
                NiceHealthTabQuickMenu.OpenForPort(pawn, port);
            }
        }
    }

    static void DrawAtlasVanillaDot(Rect imgRect, float u, float v, string partDefName, Pawn pawn)
    {
        BodyPartRecord bpr = null;
        var parts = pawn?.RaceProps?.body?.AllParts;
        if (parts != null)
        {
            for (int i = 0; i < parts.Count; i++)
            {
                if (parts[i]?.def?.defName == partDefName) { bpr = parts[i]; break; }
            }
        }
        if (bpr == null) return;
        Rect dot = new(imgRect.x + imgRect.width * u - 4.5f, imgRect.y + imgRect.height * v - 4.5f, 9f, 9f);
        bool pinned = _pinnedFilterPawnId == pawn.thingIDNumber && _pinnedFilterPart == bpr;
        Widgets.DrawBoxSolid(dot, pinned ? Color.white : new Color(0.22f, 0.74f, 0.98f, 0.88f));
        Widgets.DrawBox(dot, 1);
        if (!Mouse.IsOver(dot)) return;
        Widgets.DrawHighlight(dot);
        TooltipHandler.TipRegion(dot, bpr.LabelCap);
        Event e = Event.current;
        if (e != null && e.type == EventType.MouseDown && e.button == 0)
        {
            e.Use();
            if (pinned) _pinnedFilterPart = null;
            else { _pinnedFilterPart = bpr; _pinnedFilterPawnId = pawn.thingIDNumber; }
            SoundDefOf.Click.PlayOneShotOnCamera();
        }
    }

    static void DrawDirectXRayButton(Rect r, Pawn pawn, bool isPelvic)
    {
        UiFlowLayout.DrawBox(r, AnatomyXRayTextures.ColCardBg, new Color(0.32f, 0.48f, 0.64f, 0.90f));
        AnatomyXRayTextures.EnsureInitialized();

        if (!isPelvic)
        {
            DrawFrontBreastsThumb(r.ContractedBy(2f), pawn);
        }
        else
        {
            var mSnap = MenstruationCompat.ReadVisualSnapshot(pawn);
            if (mSnap.Available)
            {
                Color cBar = mSnap.IsBleeding ? new Color(0.86f, 0.20f, 0.26f)
                    : (mSnap.IsOvulating ? new Color(0.98f, 0.84f, 0.30f)
                    : (string.Equals(mSnap.StageName, "Luteal", StringComparison.OrdinalIgnoreCase) ? new Color(0.66f, 0.50f, 0.86f)
                    : new Color(0.95f, 0.62f, 0.72f)));
                float fillW = (r.width - 4f) * Mathf.Clamp01(mSnap.StageProgress01 > 0.01f ? mSnap.StageProgress01 : 1f);
                Widgets.DrawBoxSolid(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, 2.5f), new Color(0.12f, 0.14f, 0.18f, 0.8f));
                Widgets.DrawBoxSolid(new Rect(r.x + 2f, r.y + 2f, fillW, 2.5f), cBar);
            }
            bool hasV = false;
            try { hasV = Genital_Helper.has_vagina(pawn); } catch { }
            Texture2D tex = (XRayV2Renderer.IsAvailable ? XRayV2Renderer.GetStaticPreviewTexture(isMale: !hasV) : null)
                ?? (hasV ? AnatomyXRayTextures.RealPelvisFemaleCutout : AnatomyXRayTextures.RealPelvisMaleCutout);
            GUI.color = Color.white;
            if (tex != null) GUI.DrawTexture(r.ContractedBy(2f), tex, ScaleMode.ScaleToFit);
        }

        if (Mouse.IsOver(r))
        {
            Widgets.DrawHighlight(r);
            Event ev = Event.current;
            if (ev != null && ev.type == EventType.MouseDown && ev.button == 1)
            {
                ev.Use();
                if (isPelvic) NiceHealthTabQuickMenu.OpenOverview(pawn);
                else NiceHealthTabQuickMenu.OpenForPort(pawn, UnifiedBodyPort.Breasts);
            }
        }
        if (Widgets.ButtonInvisible(r))
            Window_AnatomyXRay.Open(pawn, isPelvic ? AnatomyXRayTab.Pelvic : AnatomyXRayTab.Mammary);

        TooltipHandler.TipRegion(r, (isPelvic ? "MilkCum.XRayTabPelvic" : "MilkCum.XRayTabMammary").Translate());
    }

    static void DrawFrontBreastsThumb(Rect r, Pawn pawn)
    {
        if (!_frontThumbChecked)
        {
            _frontThumbChecked = true;
            _frontThumbOverride = ContentFinder<Texture2D>.Get("UI/XRay/UI_Thumb_BreastsFront", reportFailure: false);
        }
        if (_frontThumbOverride != null)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(r, _frontThumbOverride, ScaleMode.ScaleToFit);
            return;
        }

        if (HasNhtGenitalia)
        {
            string bodyName = pawn.story?.bodyType?.defName ?? "Female";
            if (bodyName == "Thin") bodyName = "Female";
            if (bodyName != "Female" && bodyName != "Male" && bodyName != "Fat" && bodyName != "Hulk")
                bodyName = pawn.gender == Gender.Male ? "Male" : "Female";

            float sev = 0.4f;
            var breasts = pawn.GetBreastList();
            if (breasts != null && breasts.Count > 0 && breasts[0] != null)
                sev = Mathf.Clamp01(breasts[0].Severity);
            int tier = Mathf.Clamp(Mathf.RoundToInt(sev * 6f), 0, 6);

            string bPath = $"HediffTab/RJW/BodyParts/{bodyName}/Breasts/Breasts_{tier}";
            string nPath = $"HediffTab/RJW/BodyParts/{bodyName}/Nipple/Nipple_{tier}";
            Texture2D bTex = GetFrontBreastTexCached(bPath) ?? GetFrontBreastTexCached("HediffTab/RJW/BodyParts/Female/Breasts/Breasts_3");
            Texture2D nTex = GetFrontBreastTexCached(nPath) ?? GetFrontBreastTexCached("HediffTab/RJW/BodyParts/Female/Nipple/Nipple_3");
            if (bTex != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(r, bTex, ScaleMode.ScaleToFit);
                if (nTex != null) GUI.DrawTexture(r, nTex, ScaleMode.ScaleToFit);
                return;
            }
        }

        // 无 NHT-RJW-Genitalia 时的对称双乳缩略图回退
        float halfW = r.width * 0.5f;
        Texture2D texR = AnatomyXRayTextures.RealMammaryCutoutR;
        Texture2D texL = AnatomyXRayTextures.RealMammaryCutoutL;
        GUI.color = Color.white;
        if (texR != null) GUI.DrawTexture(new Rect(r.x, r.y, halfW, r.height), texR, ScaleMode.ScaleToFit);
        if (texL != null) GUI.DrawTexture(new Rect(r.x + halfW, r.y, halfW, r.height), texL, ScaleMode.ScaleToFit);
    }

    static Texture2D GetFrontBreastTexCached(string path)
    {
        if (FrontBreastTexCache.TryGetValue(path, out var tex)) return tex;
        tex = ContentFinder<Texture2D>.Get(path, reportFailure: false);
        FrontBreastTexCache[path] = tex;
        return tex;
    }

    static string BuildBreastTooltip(Pawn pawn, CompMilkCumMilkable milk, bool isLeft)
    {
        var sb = new StringBuilder();
        sb.Append((isLeft ? "MilkCum.PoolLeftBreast" : "MilkCum.PoolRightBreast").Translate());
        if (pawn.HasRealBreastLeafParts() && pawn.IsBreastSideMissing(isLeft))
            sb.Append(": ").Append("MilkCum.NhtTipMissing".Translate());
        else if (milk != null && pawn.IsLactating())
        {
            float cap = GetSideCapacitySum(pawn, isLeft, out float full);
            sb.Append($": {BreastVolumeMath.PoolUnitsToMl(full):0}/{BreastVolumeMath.PoolUnitsToMl(cap):0} mL");
            if (pawn.HasRealBreastLeafParts() && pawn.IsNippleSideMissing(isLeft))
                sb.Append(" · ").Append("MilkCum.NhtTipNippleMissing".Translate());
            if (HasSideMastitis(milk, isLeft))
                sb.Append(" · ").Append("MilkCum.NhtTipMastitis".Translate());
        }
        float assim = LatexAssimilationSystem.GetPortAssimilationProgress(pawn, isLeft ? UnifiedBodyPort.LeftBreast : UnifiedBodyPort.RightBreast);
        if (assim > 0.01f) sb.Append($" · {assim:P0}");
        if (BodyPortResolver.IsPortLocked(pawn, isLeft ? UnifiedBodyPort.LeftBreast : UnifiedBodyPort.RightBreast))
            sb.Append(" · ").Append("MilkCum.NhtTipLocked".Translate());
        sb.AppendLine().Append("MilkCum.NhtTipRightClick".Translate());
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
        float baseFrac = comp != null ? comp.TotalAmount : 0f;
        if (chamber == FluidInfusionChamber.Bladder) baseFrac += DubsBadHygieneCompat.GetBladderNeed01(pawn);
        if (capMl > 0f) sb.Append($": {Mathf.Clamp01(baseFrac) * capMl:0}/{capMl:0} mL");
        if (chamber == FluidInfusionChamber.Bladder && CatheterUtility.TryGetActiveCatheter(pawn, out bool vOpen, out _, out _, out BagHangPosition hang))
            sb.Append($" · {(vOpen ? Comp_Catheter.HangLabel(hang) : "MilkCum.NhtPumpModeOff".Translate().ToString())}");
        float assim = LatexAssimilationSystem.GetPortAssimilationProgress(pawn, port);
        if (assim > 0.01f) sb.Append($" · {assim:P0}");
        if (BodyPortResolver.IsPortLocked(pawn, port)) sb.Append(" · ").Append("MilkCum.NhtTipLocked".Translate());
        sb.AppendLine().Append("MilkCum.NhtTipRightClick".Translate());
        return sb.ToString();
    }

    static string BuildHeadTooltip(Pawn pawn, bool blocked, bool locked)
    {
        var sb = new StringBuilder();
        sb.Append("MilkCum.NhtTipMouth".Translate());
        if (locked) sb.Append(" · ").Append("MilkCum.NhtTipLocked".Translate());
        else if (blocked) sb.Append(" · ").Append("MilkCum.NhtTipBlocked".Translate());
        float assim = LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.Head);
        if (assim > 0.01f) sb.Append($" · {assim:P0}");
        sb.AppendLine().Append("MilkCum.NhtTipRightClick".Translate());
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
            if (key != null && key.EndsWith(suffix, StringComparison.Ordinal)) return true;
        return false;
    }

    static Rect UpperChest(Rect torso) =>
        new(torso.x + torso.width * 0.06f, torso.y + torso.height * 0.08f, torso.width * 0.88f, torso.height * 0.40f);

    static Rect PelvisBand(Rect torso) =>
        new(torso.x + torso.width * 0.12f, torso.y + torso.height * 0.72f, torso.width * 0.76f, torso.height * 0.30f);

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
        string path = wet ? GetWetPathCached(root) : root;
        var tex = GetSouthTexCached(path) ?? GetSouthTexCached(root);
        if (tex == null) return;
        Color c = Color.white;
        if (wet && absorb != null)
        {
            float t = Mathf.Clamp01((absorb.FillRatio - 0.05f) / 0.95f);
            c = Color.Lerp(new Color(0.96f, 0.95f, 0.94f), new Color(0.42f, 0.4f, 0.48f), t);
        }
        GUI.color = c;
        GUI.DrawTexture(new Rect(chest.x, chest.y + chest.height * 0.05f, chest.width, chest.height * 0.92f), tex, ScaleMode.StretchToFill);
    }

    static void DrawPump(Apparel pump, Rect chest)
    {
        if (pump?.def?.apparel == null) return;
        int level = PortablePumpVisualHelper.OrganSizeTier(pump);
        string worn = pump.def.apparel.wornGraphicPath;
        string path = PortablePumpVisualHelper.ResolvePumpGraphicPath(pump, worn, level);
        var tex = GetSouthTexCached(path);
        if (tex == null && !worn.NullOrEmpty()) tex = GetSouthTexCached($"{worn}_Thin");
        if (tex == null) return;
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(chest.x - chest.width * 0.02f, chest.y, chest.width * 1.04f, chest.height * 1.05f), tex, ScaleMode.StretchToFill);
    }

    internal static void DrawTaijiMedallionIfRelevant(Rect rect, Pawn pawn)
    {
        if (pawn == null) return;
        bool hasBio = BioTaijiResonanceSystem.IsEnabled && BioTaijiResonanceSystem.ResolveContract(pawn, out _) != DualContractKind.None;
        bool hasSib = SiblingBondUtility.TryGetAdultSiblingPartner(pawn, out Pawn sib) && sib != null;
        if (!hasBio && !hasSib) return;

        AnatomyXRayTextures.EnsureInitialized();
        YinYangZone zone = YinYangZone.Equilibrium;
        float yy = 0f;
        ResonanceTier tier = ResonanceTier.InitialLink;
        if (BioTaijiResonanceSystem.TryGetRecord(pawn, out var rec) && rec != null)
        {
            yy = rec.yinYang;
            zone = DualCultivationMath.ClassifyZone(yy);
            tier = rec.tier;
        }

        Color glowCol = zone switch
        {
            YinYangZone.Equilibrium => UiFlowLayout.DetailGold,
            YinYangZone.YangOverload => UiFlowLayout.DetailOrange,
            YinYangZone.YinStasis => UiFlowLayout.DetailBlue,
            _ => UiFlowLayout.DetailPurple,
        };

        var prevMatrix = GUI.matrix;
        var prevColor = GUI.color;
        try
        {
            if (AnatomyXRayTextures.SoftGlow != null)
            {
                GUI.color = new Color(glowCol.r, glowCol.g, glowCol.b, 0.36f);
                GUI.DrawTexture(rect.ExpandedBy(5f), AnatomyXRayTextures.SoftGlow);
            }
            if (AnatomyXRayTextures.TaijiMedallion != null)
            {
                float angle = Mathf.Repeat(Time.realtimeSinceStartup * (zone == YinYangZone.Equilibrium ? 28f : 12f), 360f);
                Vector2 pivot = rect.center;
                GUI.matrix = prevMatrix
                    * Matrix4x4.Translate(new Vector3(pivot.x, pivot.y, 0f))
                    * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, angle))
                    * Matrix4x4.Translate(new Vector3(-pivot.x, -pivot.y, 0f));
                GUI.color = Color.white;
                GUI.DrawTexture(rect, AnatomyXRayTextures.TaijiMedallion);
            }
            else
            {
                UiFlowLayout.DrawBox(rect, AnatomyXRayTextures.ColCardBg, glowCol);
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = glowCol;
                Widgets.Label(rect, "☯");
            }
        }
        finally
        {
            GUI.matrix = prevMatrix;
            GUI.color = prevColor;
        }

        if (Widgets.ButtonInvisible(rect))
            NiceHealthTabQuickMenu.OpenContractMenu(pawn);

        TooltipHandler.TipRegion(rect, "MilkCum.NhtTaijiHoverTip".Translate(
            BioTaijiResonanceSystem.ZoneLabel(zone),
            (yy >= 0f ? "+" : "") + Mathf.RoundToInt(yy),
            BioTaijiResonanceSystem.TierLabel(tier, hasSib)));
    }

    internal static Apparel GetWornNursingPad(Pawn pawn)
    {
        if (pawn?.apparel == null || MilkCumDefOf.MilkCum_NursingPad == null) return null;
        var worn = pawn.apparel.WornApparel;
        for (int i = 0; i < worn.Count; i++)
            if (worn[i]?.def == MilkCumDefOf.MilkCum_NursingPad) return worn[i];
        return null;
    }
}

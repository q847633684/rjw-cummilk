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

namespace MilkCum.Compat;

/// <summary>Nice Health Tab 纸娃娃双视图叠加：外层（湿润/泵/乳垫/左右缺失/锁微点）+ 内脏层（左右乳腺双色液位/膀胱导管/直肠/子宫灌注）+ 右键快捷操控。</summary>
[StaticConstructorOnStartup]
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
    static readonly Dictionary<string, Texture2D> SouthTexCache = new(32);
    static readonly Dictionary<string, string> WetPathCache = new(8);
    static readonly List<(float frac, Color col, float density, bool isSelf, int srcId)> BladderLayerScratch = new(8);
    static Rect _activeZoomPanelRect;
    static FieldInfo _widgetCtxField;

    internal static void ClearTransientCaches()
    {
        SouthTexCache.Clear();
        WetPathCache.Clear();
        BladderLayerScratch.Clear();
        _activeZoomPanelRect = default;
        _zoomMode = InPlaceZoomMode.None;
        _zoomPawnId = -1;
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

    enum InPlaceZoomMode : byte { None = 0, Mammary = 1, Pelvic = 2 }
    static InPlaceZoomMode _zoomMode;
    static int _zoomPawnId = -1;
    static bool _zoomLeftBreast = true;
    static bool _zoomPreferMale;

    static bool? _hasNhtGenitalia;
    static bool HasNhtGenitalia => _hasNhtGenitalia ??= ModsConfig.IsActive("zoc2k.nicehealthtab.rjwgenitalia");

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

            // 原地展开真实解剖框 + 左上白名单/旋转太极微章 + 右下双实时缩略图（零遮挡右侧 Hediff 列表）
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
            }

            _ready = n > 0;
            if (_ready)
                Log.Message("[MilkCum] Nice Health Tab doll overlay hooks active (outer + organ + in-place anatomy + quick menu).");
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
            if (!pawn.IsAdult()) return;

            bool isTorso = IsTorsoPart(partDef);
            bool isHead = !isTorso && IsHeadPart(partDef);
            if (!isTorso && !isHead) return;

            var bbox = _dollBboxGetter(doll);
            var partRect = _partRectGetter(partDef, bbox, dollRect, offset);
            if (partRect.width < 18f || partRect.height < 18f) return;

            bool organView = filterMode != 0;
            Rect bodyTorso = GetVisibleTorsoRect(partDef, partRect);
            bool isKidDoll = partDef?.defName != null && partDef.defName.IndexOf("Kid", StringComparison.OrdinalIgnoreCase) >= 0;
            if (isHead)
                DrawHeadOverlay(pawn, partRect);
            else if (organView)
                DrawOrganViewOnTorso(pawn, bodyTorso, isKidDoll);
            else
                DrawOuterViewOnTorso(pawn, bodyTorso, isKidDoll);
        }
        catch (Exception ex)
        {
            GUI.color = Color.white;
            Log.WarningOnce($"[MilkCum] Nice Health Tab doll overlay frame error: {ex.Message}", 0x4E485433);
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

        string tip = BuildHeadTooltip(pawn, blocked, locked, assim);
        HandleZoneInteraction(pawn, headRect, UnifiedBodyPort.Head, tip);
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

    static void DrawOuterViewOnTorso(Pawn pawn, Rect torso, bool isKidDoll)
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

            // 替代 Nice Health Tab - RJW Genitalia：未装对方时直接在外层纸娃娃补画柔和双乳轮廓 / 乳头 / 孕腹 / 外生殖器
            if (!HasNhtGenitalia && !isKidDoll)
                DrawOuterBodyDetails(torso, pawn);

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

    static void DrawOrganViewOnTorso(Pawn pawn, Rect torso, bool isKidDoll)
    {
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
            if (!HasNhtGenitalia && !isKidDoll)
                DrawOrganPelvicSilhouettes(torso, pawn, ref bladderZone, ref genitalsZone, ref anusZone);

            DrawOrganBreastCapsule(pawn, milk, leftBreastZone, isLeft: true);
            DrawOrganBreastCapsule(pawn, milk, rightBreastZone, isLeft: false);
            if (HasNhtGenitalia || isKidDoll)
            {
                DrawOrganBladderCapsule(pawn, bladderZone);
                DrawOrganWombStrip(pawn, genitalsZone);
                DrawOrganRectumCapsule(pawn, anusZone);
            }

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

    static void DrawOrganPelvicSilhouettes(Rect bodyTorso, Pawn pawn, ref Rect bladderZone, ref Rect genitalsZone, ref Rect anusZone)
    {
        AnatomyXRayTextures.EnsureInitialized();
        bool hasVagina = false, hasPenis = false;
        try
        {
            hasVagina = Genital_Helper.has_vagina(pawn);
            hasPenis = Genital_Helper.has_penis_fertile(pawn) || Genital_Helper.has_penis_infertile(pawn);
        }
        catch { }

        // 1) 子宫 + 卵巢 + 阴道（置于 NHT 肾脏下方空白骨盆区，匹配纯白黑边器官风格）
        if (hasVagina && AnatomyXRayTextures.DollOrganUterusOvaries != null)
        {
            float uw = bodyTorso.width * 0.72f;
            float uh = uw * 0.75f;
            genitalsZone = new Rect(bodyTorso.center.x - uw * 0.5f, bodyTorso.y + bodyTorso.height * 0.80f - uh * 0.5f, uw, uh);
            var mSnap = MenstruationCompat.ReadVisualSnapshot(pawn);
            float preg = 0f;
            var hediffs = pawn.health?.hediffSet?.hediffs;
            if (hediffs != null)
            {
                for (int i = 0; i < hediffs.Count; i++)
                {
                    if (hediffs[i] is Hediff_Pregnant hp && hp.Severity > preg) preg = hp.Severity;
                    else if (hediffs[i] is Hediff_BasePregnancy bp && bp.Severity > preg) preg = bp.Severity;
                }
            }
            float gAssim = LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.Genitals);
            Color tint = Color.white;
            if (gAssim >= 0.99f) tint = new Color(0.82f, 0.62f, 1f, 0.98f);
            else if (preg > 0.02f) tint = new Color(1f, 0.92f, 0.68f, 0.98f);
            else if (mSnap.Available && mSnap.IsBleeding) tint = new Color(1f, 0.72f, 0.74f, 0.98f);
            else if (mSnap.Available && mSnap.TotalCumPercent > 0.05f) tint = Color.Lerp(Color.white, new Color(1f, 0.96f, 0.80f), Mathf.Clamp01(mSnap.TotalCumPercent));
            PartVisualHealth genVh = EvaluatePartHealth(pawn, NhtPartScope.Genitals);
            tint = ApplyPartHealthTint(tint, genVh);
            GUI.color = tint;
            GUI.DrawTexture(genitalsZone, AnatomyXRayTextures.DollOrganUterusOvaries);
            GUI.color = Color.white;
            DrawHealthAlertPip(genitalsZone, genVh);
            DrawOrganWombStrip(pawn, genitalsZone);
        }

        // 2) 膀胱（女性偏左下 / 男性居中），内置 DBH + 灌注尿液金黄色填充
        float bw = bodyTorso.width * 0.25f;
        float bh = bw;
        float bx = hasVagina ? bodyTorso.center.x - bodyTorso.width * 0.22f : bodyTorso.center.x;
        float by = hasVagina ? bodyTorso.y + bodyTorso.height * 0.94f : bodyTorso.y + bodyTorso.height * 0.80f;
        bladderZone = new Rect(bx - bw * 0.5f, by - bh * 0.5f, bw, bh);
        if (!BodyPortResolver.IsPortPhysicallyPresent(pawn, UnifiedBodyPort.Urethra))
        {
            GUI.color = new Color(0.45f, 0.45f, 0.48f, 0.55f);
            if (AnatomyXRayTextures.DollOrganBladder != null) GUI.DrawTexture(bladderZone, AnatomyXRayTextures.DollOrganBladder);
            DrawCenteredTag(bladderZone, "×", Color.gray);
        }
        else
        {
            var bComp = FluidInfusionUtility.TryGet(pawn, FluidInfusionChamber.Bladder);
            float dbhUrine01 = DubsBadHygieneCompat.GetBladderNeed01(pawn);
            float total01 = Mathf.Clamp01(dbhUrine01 + (bComp != null ? bComp.TotalAmount : 0f));
            Color bTint = total01 > 0.02f ? Color.Lerp(Color.white, new Color(1f, 0.86f, 0.42f), Mathf.Clamp01(total01 * 0.9f)) : Color.white;
            if (LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.Urethra) >= 0.99f)
                bTint = Color.Lerp(bTint, new Color(0.80f, 0.60f, 1f), 0.55f);
            PartVisualHealth bVh = EvaluatePartHealth(pawn, NhtPartScope.Bladder);
            bTint = ApplyPartHealthTint(bTint, bVh);
            GUI.color = bTint;
            if (AnatomyXRayTextures.DollOrganBladder != null) GUI.DrawTexture(bladderZone, AnatomyXRayTextures.DollOrganBladder);
            GUI.color = Color.white;
            DrawHealthAlertPip(bladderZone, bVh);
            if (CatheterUtility.TryGetActiveCatheter(pawn, out bool vOpen, out _, out _, out BagHangPosition hang) && vOpen && hang != BagHangPosition.None)
                DrawCenteredTag(bladderZone, hang == BagHangPosition.HighInfuse ? "↑" : "↓", Color.cyan);
            else if (total01 >= 0.85f)
                DrawCenteredTag(bladderZone, "!", new Color(0.95f, 0.35f, 0.12f));
        }

        // 3) 直肠（右下骨盆区）
        float rw = bodyTorso.width * 0.21f;
        float rh = rw * 1.48f;
        float rx = bodyTorso.center.x + bodyTorso.width * 0.24f;
        float ry = hasVagina ? bodyTorso.y + bodyTorso.height * 0.94f : bodyTorso.y + bodyTorso.height * 0.86f;
        anusZone = new Rect(rx - rw * 0.5f, ry - rh * 0.5f, rw, rh);
        if (!BodyPortResolver.IsPortPhysicallyPresent(pawn, UnifiedBodyPort.Anus))
        {
            GUI.color = new Color(0.45f, 0.45f, 0.48f, 0.55f);
            if (AnatomyXRayTextures.DollOrganRectum != null) GUI.DrawTexture(anusZone, AnatomyXRayTextures.DollOrganRectum);
            DrawCenteredTag(anusZone, "×", Color.gray);
        }
        else
        {
            var rComp = FluidInfusionUtility.TryGet(pawn, FluidInfusionChamber.Anus);
            bool sealedPlug = FluidInfusionUtility.IsChamberSealed(pawn, FluidInfusionChamber.Anus);
            float rFill = rComp != null ? Mathf.Clamp01(rComp.TotalAmount) : 0f;
            Color rTint = rFill > 0.02f ? Color.Lerp(Color.white, new Color(0.84f, 0.72f, 0.98f), rFill * 0.85f) : Color.white;
            if (LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.Anus) >= 0.99f)
                rTint = Color.Lerp(rTint, new Color(0.76f, 0.54f, 1f), 0.55f);
            PartVisualHealth rVh = EvaluatePartHealth(pawn, NhtPartScope.Anus);
            rTint = ApplyPartHealthTint(rTint, rVh);
            GUI.color = rTint;
            if (AnatomyXRayTextures.DollOrganRectum != null) GUI.DrawTexture(anusZone, AnatomyXRayTextures.DollOrganRectum);
            GUI.color = Color.white;
            DrawHealthAlertPip(anusZone, rVh);
            if (sealedPlug)
                DrawCenteredTag(anusZone, "●", ColStatusLocked);
        }

        // 4) 睾丸 / 前列腺（男性或扶她）
        if (hasPenis && AnatomyXRayTextures.DollOrganTestes != null)
        {
            float tw = bodyTorso.width * 0.44f;
            float th = tw * 0.66f;
            float ty = hasVagina ? bodyTorso.y + bodyTorso.height * 1.05f : bodyTorso.y + bodyTorso.height * 0.96f;
            Rect tRect = new(bodyTorso.center.x - tw * 0.5f, ty - th * 0.5f, tw, th);
            PartVisualHealth tVh = EvaluatePartHealth(pawn, NhtPartScope.Genitals);
            Color tCol = GenitalStateSync.IsVasectomized(pawn) ? new Color(1f, 0.84f, 0.84f, 0.96f) : Color.white;
            GUI.color = ApplyPartHealthTint(tCol, tVh);
            GUI.DrawTexture(tRect, AnatomyXRayTextures.DollOrganTestes);
            if (GenitalStateSync.IsVasectomized(pawn))
                Widgets.DrawBoxSolid(new Rect(tRect.center.x - 10f, tRect.y + tRect.height * 0.25f, 20f, 2.5f), ColStatusLocked);
            GUI.color = Color.white;
            DrawHealthAlertPip(tRect, tVh);
            if (!hasVagina) genitalsZone = tRect;
        }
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
        float dbhUrine01 = DubsBadHygieneCompat.GetBladderNeed01(pawn);
        float infused01 = comp != null ? comp.TotalAmount : 0f;
        float total01 = Mathf.Clamp01(dbhUrine01 + infused01);
        float capMl = Mathf.Max(1f, FluidInfusionUtility.GetChamberCapacityMl(pawn, FluidInfusionChamber.Bladder));
        bool hasCath = CatheterUtility.TryGetActiveCatheter(pawn, out bool vOpen, out bool cLocked, out _, out BagHangPosition hang);
        float assim = LatexAssimilationSystem.GetPortAssimilationProgress(pawn, UnifiedBodyPort.Urethra);

        if (total01 <= 0.005f && !hasCath && assim < 0.01f) return;

        Widgets.DrawBoxSolid(rect, new Color(0.06f, 0.08f, 0.12f, 0.72f));
        float availH = Mathf.Max(0f, rect.height - 2f);
        float curY = rect.yMax - 1f;
        var bladderLayers = BladderLayerScratch;
        bladderLayers.Clear();
        if (dbhUrine01 > 0.005f)
            bladderLayers.Add((dbhUrine01, UiFlowLayout.FluidUrineColor, FluidStratificationMath.GetDensityGPerMl(FluidStratumKind.Urine), true, pawn.thingIDNumber));
        if (comp?.entries != null)
        {
            for (int i = 0; i < comp.entries.Count; i++)
            {
                var e = comp.entries[i];
                if (e == null || e.amount <= 0.0001f) continue;
                bool isSelf = e.sourceProducer == null || e.sourceProducer == pawn;
                int srcId = e.sourceProducer != null ? e.sourceProducer.thingIDNumber : pawn.thingIDNumber;
                Color col = FluidAccessSnapshot.FluidColor(e.kind, e.sourceProducer);
                if (!isSelf) col = FluidAccessSnapshot.ApplyDonorColorShift(col, srcId);
                bladderLayers.Add((e.amount, col, FluidStratificationMath.GetDensityGPerMl(FluidAccessSnapshot.ToStratumKind(e.kind, false)), isSelf, srcId));
            }
        }
        bladderLayers.Sort((a, b) => FluidStratificationMath.CompareBottomToTop(a.density, a.isSelf, a.srcId, b.density, b.isSelf, b.srcId));
        for (int i = 0; i < bladderLayers.Count; i++)
        {
            var layer = bladderLayers[i];
            float segH = Mathf.Clamp01(layer.frac) * availH;
            curY -= segH;
            if (curY < rect.y + 1f) { segH -= (rect.y + 1f) - curY; curY = rect.y + 1f; }
            if (segH > 0.4f)
                Widgets.DrawBoxSolid(new Rect(rect.x + 1f, curY, rect.width - 2f, segH), layer.col);
        }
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
        else if (capMl > 0f && total01 >= 0.85f)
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

    static void DrawChamberVerticalSegments(Rect rect, HediffComp_FluidInfusion comp, float startY = -1f)
    {
        if (comp?.entries == null || comp.entries.Count == 0) return;
        float y = startY > 0f ? startY : rect.yMax - 1f;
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
        if (_zoomMode != InPlaceZoomMode.None
            && pawn != null
            && _zoomPawnId == pawn.thingIDNumber
            && _activeZoomPanelRect.width > 1f
            && Event.current != null
            && _activeZoomPanelRect.Contains(Event.current.mousePosition))
        {
            return;
        }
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
        AppendPartHediffSummary(sb, pawn, isLeft ? NhtPartScope.LeftBreast : NhtPartScope.RightBreast);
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
        float baseFrac = comp != null ? comp.TotalAmount : 0f;
        if (chamber == FluidInfusionChamber.Bladder)
            baseFrac += DubsBadHygieneCompat.GetBladderNeed01(pawn);
        float occMl = Mathf.Clamp01(baseFrac) * capMl;
        if (capMl > 0f)
            sb.Append($": {occMl:0}/{capMl:0} mL");
        if (chamber == FluidInfusionChamber.Bladder && CatheterUtility.TryGetActiveCatheter(pawn, out bool vOpen, out _, out _, out BagHangPosition hang))
            sb.Append($" · {(vOpen ? Comp_Catheter.HangLabel(hang) : "MilkCum.NhtPumpModeOff".Translate().ToString())}");
        float assim = LatexAssimilationSystem.GetPortAssimilationProgress(pawn, port);
        if (assim > 0.01f)
            sb.Append($" · {assim:P0}");
        if (BodyPortResolver.IsPortLocked(pawn, port))
            sb.Append(" · ").Append("MilkCum.NhtTipLocked".Translate());
        NhtPartScope scope = chamber switch
        {
            FluidInfusionChamber.Bladder => NhtPartScope.Bladder,
            FluidInfusionChamber.Anus => NhtPartScope.Anus,
            _ => NhtPartScope.Genitals,
        };
        AppendPartHediffSummary(sb, pawn, scope);
        sb.AppendLine();
        sb.Append("MilkCum.NhtTipRightClick".Translate());
        return sb.ToString();
    }

    static string BuildHeadTooltip(Pawn pawn, bool blocked, bool locked, float assim)
    {
        var sb = new StringBuilder();
        sb.Append("MilkCum.NhtTipMouth".Translate());
        if (locked) sb.Append(" · ").Append("MilkCum.NhtTipLocked".Translate());
        else if (blocked) sb.Append(" · ").Append("MilkCum.NhtTipBlocked".Translate());
        if (assim > 0.01f) sb.Append($" · {assim:P0}");
        AppendPartHediffSummary(sb, pawn, NhtPartScope.Head);
        sb.AppendLine();
        sb.Append("MilkCum.NhtTipRightClick".Translate());
        return sb.ToString();
    }

    enum NhtPartScope : byte { LeftBreast, RightBreast, Genitals, Bladder, Anus, Head }

    struct PartVisualHealth
    {
        public bool Bleeding;
        public bool Injured;
        public bool InfectionOrStd;
        public bool BionicOrTech;
        public bool Exotic;
    }

    static bool HediffMatchesScope(Hediff h, NhtPartScope scope, bool checkBreastSide)
    {
        if (h == null) return false;
        string pDef = h.Part?.def?.defName;
        switch (scope)
        {
            case NhtPartScope.LeftBreast:
                if (pDef == "MilkCum_LeftBreast" || pDef == "MilkCum_LeftNipple") return true;
                if (pDef == "Chest" && h.def == MilkCumDefOf.MilkCum_Mastitis) return true;
                if (checkBreastSide && pDef == "Chest" && h is ISexPartHediff) return true;
                return false;
            case NhtPartScope.RightBreast:
                if (pDef == "MilkCum_RightBreast" || pDef == "MilkCum_RightNipple") return true;
                if (pDef == "Chest" && h.def == MilkCumDefOf.MilkCum_Mastitis) return true;
                if (checkBreastSide && pDef == "Chest" && h is ISexPartHediff) return true;
                return false;
            case NhtPartScope.Genitals:
                if (pDef == "Genitals" || pDef == "ReproductiveOrgans") return true;
                try { if (Genital_Helper.is_vagina(h) || Genital_Helper.is_penis(h)) return true; } catch { }
                return false;
            case NhtPartScope.Bladder:
                return pDef == "MilkCum_Bladder" || h.def == MilkCumDefOf.MilkCum_MilkBladder;
            case NhtPartScope.Anus:
                if (pDef == "Anus" || pDef == "MilkCum_Rectum") return true;
                try { if (Genital_Helper.is_anus(h)) return true; } catch { }
                return false;
            case NhtPartScope.Head:
                return pDef == "Head" || pDef == "Jaw" || pDef == "Neck" || pDef == "Mouth" || pDef == "Nose" || pDef == "Ear";
            default:
                return false;
        }
    }

    static bool IsBenignInternalHediff(HediffDef def)
    {
        if (def == null) return true;
        if (def == MilkCumDefOf.MilkCum_BodyFluidFacade
            || def == MilkCumDefOf.MilkCum_BreastSideLeft
            || def == MilkCumDefOf.MilkCum_BreastSideRight
            || def == MilkCumDefOf.MilkCum_GenitalTestes
            || def == MilkCumDefOf.MilkCum_GenitalPenisState
            || def == MilkCumDefOf.MilkCum_GenitalVulva
            || def == MilkCumDefOf.MilkCum_GenitalVagina
            || def == MilkCumDefOf.MilkCum_LatexAssimilationController
            || def == MilkCumDefOf.MilkCum_FluidWomb
            || def == MilkCumDefOf.MilkCum_MilkBladder
            || def == MilkCumDefOf.MilkCum_MilkStuffed)
            return true;
        string dn = def.defName;
        return dn != null && dn.StartsWith("MilkCum_LatexPart_", StringComparison.Ordinal);
    }

    static PartVisualHealth EvaluatePartHealth(Pawn pawn, NhtPartScope scope)
    {
        PartVisualHealth vh = default;
        var hediffs = pawn?.health?.hediffSet?.hediffs;
        if (hediffs == null) return vh;

        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff h = hediffs[i];
            if (h?.def == null || !HediffMatchesScope(h, scope, checkBreastSide: true)) continue;
            if (IsBenignInternalHediff(h.def)) continue;

            string dn = h.def.defName ?? string.Empty;
            if (h.Bleeding) vh.Bleeding = true;
            if (h.def == MilkCumDefOf.MilkCum_Mastitis
                || (h.def.isBad && (h.TryGetComp<HediffComp_Immunizable>() != null
                    || dn.IndexOf("Infection", StringComparison.OrdinalIgnoreCase) >= 0
                    || dn.IndexOf("STD", StringComparison.OrdinalIgnoreCase) >= 0
                    || dn.IndexOf("Herpes", StringComparison.OrdinalIgnoreCase) >= 0
                    || dn.IndexOf("Syphilis", StringComparison.OrdinalIgnoreCase) >= 0
                    || dn.IndexOf("Warts", StringComparison.OrdinalIgnoreCase) >= 0
                    || dn.IndexOf("HIV", StringComparison.OrdinalIgnoreCase) >= 0
                    || dn.IndexOf("Chlamydia", StringComparison.OrdinalIgnoreCase) >= 0
                    || dn.IndexOf("Gonorrhea", StringComparison.OrdinalIgnoreCase) >= 0)))
            {
                vh.InfectionOrStd = true;
            }
            if (h is Hediff_Injury || (h.def.isBad && (h.CurStage?.painOffset ?? 0f) > 0.01f))
                vh.Injured = true;
            if (h is Hediff_AddedPart
                || dn.IndexOf("Bionic", StringComparison.OrdinalIgnoreCase) >= 0
                || dn.IndexOf("Archotech", StringComparison.OrdinalIgnoreCase) >= 0
                || dn.IndexOf("Hydraulic", StringComparison.OrdinalIgnoreCase) >= 0
                || dn.IndexOf("Prosthetic", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                vh.BionicOrTech = true;
            }
            if (dn.IndexOf("Slime", StringComparison.OrdinalIgnoreCase) >= 0
                || dn.IndexOf("Demon", StringComparison.OrdinalIgnoreCase) >= 0
                || dn.IndexOf("Insect", StringComparison.OrdinalIgnoreCase) >= 0
                || dn.IndexOf("Mechanoid", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                vh.Exotic = true;
            }
        }
        return vh;
    }

    static Color ApplyPartHealthTint(Color baseColor, PartVisualHealth vh)
    {
        Color c = baseColor;
        if (vh.BionicOrTech) c = Color.Lerp(c, new Color(0.68f, 0.86f, 0.98f, c.a), 0.36f);
        else if (vh.Exotic) c = Color.Lerp(c, new Color(0.84f, 0.68f, 0.96f, c.a), 0.32f);
        if (vh.InfectionOrStd) c = Color.Lerp(c, new Color(0.98f, 0.78f, 0.30f, c.a), 0.44f);
        if (vh.Bleeding || vh.Injured) c = Color.Lerp(c, new Color(0.96f, 0.32f, 0.32f, c.a), vh.Bleeding ? 0.56f : 0.36f);
        c.a = baseColor.a;
        return c;
    }

    static void DrawHealthAlertPip(Rect zone, PartVisualHealth vh)
    {
        if (!vh.Bleeding && !vh.InfectionOrStd) return;
        Color col = vh.Bleeding ? new Color(0.98f, 0.16f, 0.16f, 0.96f) : new Color(0.98f, 0.74f, 0.18f, 0.96f);
        Rect pip = new(zone.xMax - 5f, zone.y + 1f, 5f, 5f);
        Widgets.DrawBoxSolid(pip, col);
        GUI.color = new Color(0f, 0f, 0f, 0.65f);
        Widgets.DrawBox(pip);
        GUI.color = Color.white;
    }

    static void AppendPartHediffSummary(StringBuilder sb, Pawn pawn, NhtPartScope scope)
    {
        var hediffs = pawn?.health?.hediffSet?.hediffs;
        if (hediffs == null) return;
        int shown = 0;
        int extra = 0;
        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff h = hediffs[i];
            if (h?.def == null || !HediffMatchesScope(h, scope, checkBreastSide: true)) continue;
            if (IsBenignInternalHediff(h.def)) continue;
            string dn = h.def.defName ?? string.Empty;
            bool interesting = h is ISexPartHediff
                || h is Hediff_Injury
                || h is Hediff_AddedPart
                || h.Bleeding
                || h.def.isBad
                || dn.IndexOf("Piercing", StringComparison.OrdinalIgnoreCase) >= 0
                || dn.IndexOf("KCD", StringComparison.OrdinalIgnoreCase) >= 0;
            if (!interesting) continue;
            if (shown < 4)
            {
                sb.AppendLine().Append("· ").Append(h.LabelCap);
                shown++;
            }
            else
            {
                extra++;
            }
        }
        if (extra > 0)
            sb.Append($" (+{extra})");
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
        var r = new Rect(chest.x, chest.y + chest.height * 0.05f, chest.width, chest.height * 0.92f);
        GUI.DrawTexture(r, tex, ScaleMode.StretchToFill);
    }

    static void DrawPump(Apparel pump, Rect chest)
    {
        if (pump?.def?.apparel == null) return;
        int level = PortablePumpVisualHelper.OrganSizeTier(pump);
        string worn = pump.def.apparel.wornGraphicPath;
        string path = PortablePumpVisualHelper.ResolvePumpGraphicPath(pump, worn, level);
        var tex = GetSouthTexCached(path);
        if (tex == null && !worn.NullOrEmpty())
            tex = GetSouthTexCached($"{worn}_Thin");
        if (tex == null) return;
        GUI.color = Color.white;
        var r = new Rect(chest.x - chest.width * 0.02f, chest.y, chest.width * 1.04f, chest.height * 1.05f);
        GUI.DrawTexture(r, tex, ScaleMode.StretchToFill);
    }

    static void DrawOuterBodyDetails(Rect bodyTorso, Pawn pawn)
    {
        AnatomyXRayTextures.EnsureInitialized();
        bool realLeaf = pawn.HasRealBreastLeafParts();
        bool isFemale = pawn.gender == Gender.Female;

        // 1) 胸部柔和下胸弧 & 乳头（基于真实可见躯干坐标）
        float maxBreastSev = 0f;
        var breasts = pawn.GetBreastList();
        if (breasts != null)
        {
            for (int i = 0; i < breasts.Count; i++)
            {
                if (breasts[i] != null && breasts[i].Severity > maxBreastSev)
                    maxBreastSev = breasts[i].Severity;
            }
        }
        bool showBreastCurve = (isFemale || maxBreastSev >= 0.25f) && AnatomyXRayTextures.DollBreastCurve != null;
        float bustY = bodyTorso.y + bodyTorso.height * 0.265f;
        float halfSpan = bodyTorso.width * 0.235f;
        float curveSz = Mathf.Clamp(Mathf.Lerp(0.24f, 0.44f, Mathf.Clamp01(maxBreastSev)) * bodyTorso.width, 16f, 44f);
        bool lactating = pawn.IsLactating();
        float nipBaseSz = showBreastCurve ? (lactating ? 7.5f : 6f) : 4.5f;

        for (int s = 0; s < 2; s++)
        {
            bool isLeft = s == 1; // 屏幕右侧 = 解剖左乳
            if (realLeaf && pawn.IsBreastSideMissing(isLeft)) continue;
            float cx = isLeft ? bodyTorso.center.x + halfSpan : bodyTorso.center.x - halfSpan;
            PartVisualHealth bVh = EvaluatePartHealth(pawn, isLeft ? NhtPartScope.LeftBreast : NhtPartScope.RightBreast);
            if (showBreastCurve)
            {
                float curveAlpha = Mathf.Lerp(0.35f, 0.90f, Mathf.Clamp01(maxBreastSev + (isFemale ? 0.22f : 0f)));
                GUI.color = ApplyPartHealthTint(new Color(1f, 1f, 1f, curveAlpha), bVh);
                GUI.DrawTexture(new Rect(cx - curveSz * 0.5f, bustY - curveSz * 0.26f, curveSz, curveSz), AnatomyXRayTextures.DollBreastCurve);
            }
            if ((!realLeaf || !pawn.IsNippleSideMissing(isLeft)) && AnatomyXRayTextures.DollNipple != null)
            {
                Color nipBase = lactating ? new Color(1f, 0.86f, 0.86f, 0.96f) : new Color(0.95f, 0.85f, 0.82f, 0.88f);
                GUI.color = ApplyPartHealthTint(nipBase, bVh);
                GUI.DrawTexture(new Rect(cx - nipBaseSz * 0.5f, bustY - nipBaseSz * 0.5f, nipBaseSz, nipBaseSz), AnatomyXRayTextures.DollNipple);
            }
            DrawHealthAlertPip(new Rect(cx - 8f, bustY - 8f, 16f, 16f), bVh);
        }
        GUI.color = Color.white;

        // 2) 孕肚 / 精液膨胀腹部弧线
        float belly01 = 0f;
        var hediffs = pawn.health?.hediffSet?.hediffs;
        if (hediffs != null)
        {
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                if (h is Hediff_Pregnant hp && hp.Severity > belly01) belly01 = hp.Severity;
                else if (h is Hediff_BasePregnancy bp && bp.Severity > belly01) belly01 = bp.Severity;
            }
        }
        if (Cumpilation.DefOfs.Cumpilation_Cumflation != null)
        {
            float cumf = pawn.health?.hediffSet?.GetFirstHediffOfDef(Cumpilation.DefOfs.Cumpilation_Cumflation)?.Severity ?? 0f;
            belly01 = Mathf.Max(belly01, cumf * 0.85f);
        }
        var wombInf = FluidInfusionUtility.TryGet(pawn, FluidInfusionChamber.Womb);
        if (wombInf != null && wombInf.TotalAmount > 0.05f)
            belly01 = Mathf.Max(belly01, Mathf.Clamp01(wombInf.TotalAmount) * 0.85f);
        if (belly01 >= 0.22f && AnatomyXRayTextures.DollSwollenBelly != null)
        {
            float bw = bodyTorso.width * Mathf.Lerp(0.54f, 0.86f, Mathf.Clamp01(belly01));
            float bh = bw * 0.66f;
            float by = bodyTorso.y + bodyTorso.height * 0.64f - bh * 0.5f;
            GUI.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.45f, 0.92f, Mathf.Clamp01(belly01)));
            GUI.DrawTexture(new Rect(bodyTorso.center.x - bw * 0.5f, by, bw, bh), AnatomyXRayTextures.DollSwollenBelly);
            GUI.color = Color.white;
        }

        // 3) 外生殖器（外阴 / 阴茎 + 睾丸）
        bool hasVagina = false, hasPenis = false;
        try
        {
            hasVagina = Genital_Helper.has_vagina(pawn);
            hasPenis = Genital_Helper.has_penis_fertile(pawn) || Genital_Helper.has_penis_infertile(pawn);
        }
        catch { }

        PartVisualHealth gVh = EvaluatePartHealth(pawn, NhtPartScope.Genitals);
        if (hasVagina && AnatomyXRayTextures.DollVulva != null)
        {
            float vw = bodyTorso.width * 0.26f;
            float vy = bodyTorso.yMax - bodyTorso.height * 0.02f - vw * 0.55f;
            Rect vRect = new(bodyTorso.center.x - vw * 0.5f, vy, vw, vw);
            GUI.color = ApplyPartHealthTint(new Color(1f, 1f, 1f, 0.90f), gVh);
            GUI.DrawTexture(vRect, AnatomyXRayTextures.DollVulva);
            DrawHealthAlertPip(vRect, gVh);
        }

        if (hasPenis && AnatomyXRayTextures.DollPenis != null)
        {
            float maxPenisSev = 0.5f;
            var allParts = Genital_Helper.get_AllPartsHediffList(pawn);
            if (allParts != null)
            {
                for (int i = 0; i < allParts.Count; i++)
                {
                    Hediff h = allParts[i];
                    if (h != null && Genital_Helper.is_penis(h) && h.Severity > maxPenisSev)
                        maxPenisSev = h.Severity;
                }
            }
            float pw = bodyTorso.width * Mathf.Lerp(0.20f, 0.36f, Mathf.Clamp01(maxPenisSev));
            float ph = pw * 1.48f;
            float baseY = bodyTorso.yMax + bodyTorso.height * 0.02f;
            bool drawTestes = true;
            try { drawTestes = Genital_Helper.has_male_bits(pawn) || Genital_Helper.has_penis_fertile(pawn); } catch { }
            if (drawTestes && AnatomyXRayTextures.DollTestes != null)
            {
                float tw = pw * 1.05f;
                float th = tw * 0.68f;
                GUI.color = ApplyPartHealthTint(new Color(1f, 1f, 1f, 0.92f), gVh);
                GUI.DrawTexture(new Rect(bodyTorso.center.x - tw * 0.5f, baseY - th * 0.45f, tw, th), AnatomyXRayTextures.DollTestes);
            }
            Rect pRect = new(bodyTorso.center.x - pw * 0.5f, baseY - ph * 0.25f, pw, ph);
            GUI.color = ApplyPartHealthTint(new Color(1f, 1f, 1f, 0.96f), gVh);
            GUI.DrawTexture(pRect, AnatomyXRayTextures.DollPenis);
            DrawHealthAlertPip(pRect, gVh);
        }
        GUI.color = Color.white;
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
                if (_zoomPawnId == pawn.thingIDNumber)
                {
                    _zoomMode = InPlaceZoomMode.None;
                    _activeZoomPanelRect = default;
                }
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

            if (_zoomPawnId != pawn.thingIDNumber)
            {
                _zoomPawnId = pawn.thingIDNumber;
                _zoomMode = InPlaceZoomMode.None;
                _activeZoomPanelRect = default;
            }

            var prevColor = GUI.color;
            var prevFont = Text.Font;
            var prevAnchor = Text.Anchor;
            try
            {
                Text.Font = GameFont.Tiny;
                string ctrlLab = "MilkCum.NhtOpenQuickCtrlBtn".Translate();
                float ctrlW = Mathf.Max(58f, Text.CalcSize(ctrlLab).x + 12f);
                if (UiFlowLayout.DrawButton(new Rect(dollRect.x + 6f, dollRect.y + 26f, ctrlW, 19f), ctrlLab, UiBtnTone.Purple))
                    NiceHealthTabQuickMenu.OpenOverview(pawn);

                if (_zoomMode == InPlaceZoomMode.None)
                    DrawTaijiMedallionIfRelevant(new Rect(dollRect.x + 6f, dollRect.y + 62f, 32f, 32f), pawn);

                float thumbSz = 42f;
                float tx = dollRect.xMax - thumbSz - 4f;
                Rect mamThumb = new(tx, dollRect.yMax - thumbSz * 2f - 10f, thumbSz, thumbSz);
                Rect pelThumb = new(tx, dollRect.yMax - thumbSz - 4f, thumbSz, thumbSz);
                DrawLiveThumb(mamThumb, pawn, isPelvic: false);
                DrawLiveThumb(pelThumb, pawn, isPelvic: true);

                if (_zoomMode != InPlaceZoomMode.None)
                {
                    float ph = Mathf.Clamp(dollRect.height - 148f, 154f, 240f);
                    Rect panel = new(dollRect.x + 2f, dollRect.y + 48f, dollRect.width - 4f, ph);
                    _activeZoomPanelRect = panel;
                    UiFlowLayout.DrawBox(panel, AnatomyXRayTextures.ColCardBg, UiFlowLayout.ColActiveBorder);

                    Rect hdr = new(panel.x + 4f, panel.y + 2f, panel.width - 8f, 20f);
                    Text.Anchor = TextAnchor.MiddleLeft;
                    GUI.color = UiFlowLayout.ColBreastTitle;
                    string pTitle = _zoomMode == InPlaceZoomMode.Mammary
                        ? (_zoomLeftBreast ? "MilkCum.PoolLeftBreast" : "MilkCum.PoolRightBreast").Translate().ToString()
                        : "MilkCum.XRayTabPelvic".Translate().ToString();
                    Widgets.Label(new Rect(hdr.x, hdr.y, hdr.width - 70f, hdr.height), pTitle);

                    float bx = hdr.xMax - 18f;
                    if (UiFlowLayout.DrawButton(new Rect(bx, hdr.y + 1f, 18f, 18f), "×", UiBtnTone.Base))
                        _zoomMode = InPlaceZoomMode.None;
                    bx -= 21f;
                    if (UiFlowLayout.DrawButton(new Rect(bx, hdr.y + 1f, 19f, 18f), "↗", UiBtnTone.Active))
                        Window_AnatomyXRay.Open(pawn, _zoomMode == InPlaceZoomMode.Mammary ? AnatomyXRayTab.Mammary : AnatomyXRayTab.Pelvic);
                    bx -= 26f;
                    if (_zoomMode == InPlaceZoomMode.Mammary)
                    {
                        if (UiFlowLayout.DrawButton(new Rect(bx, hdr.y + 1f, 24f, 18f), _zoomLeftBreast ? "L" : "R", UiBtnTone.Purple))
                            _zoomLeftBreast = !_zoomLeftBreast;
                    }
                    else
                    {
                        bool hasV = false, hasP = false;
                        try { hasV = Genital_Helper.has_vagina(pawn); hasP = Genital_Helper.has_penis_fertile(pawn) || Genital_Helper.has_penis_infertile(pawn); } catch { }
                        if (hasV && hasP)
                        {
                            if (UiFlowLayout.DrawButton(new Rect(bx, hdr.y + 1f, 24f, 18f), _zoomPreferMale ? "♂" : "♀", UiBtnTone.Purple))
                                _zoomPreferMale = !_zoomPreferMale;
                        }
                    }

                    Rect body = new(panel.x + 4f, hdr.yMax + 2f, panel.width - 8f, panel.yMax - hdr.yMax - 6f);
                    if (_zoomMode == InPlaceZoomMode.Mammary)
                        AnatomyXRayCanvas.DrawCompactMammaryPanel(body, pawn, _zoomLeftBreast);
                    else if (_zoomMode == InPlaceZoomMode.Pelvic)
                        AnatomyXRayCanvas.DrawCompactPelvicPanel(body, pawn, _zoomPreferMale);

                    if (Event.current != null && Event.current.type == EventType.MouseDown && Event.current.button == 1 && Mouse.IsOver(body))
                    {
                        Event.current.Use();
                        NiceHealthTabQuickMenu.OpenForPort(pawn, _zoomMode == InPlaceZoomMode.Mammary ? UnifiedBodyPort.Breasts : UnifiedBodyPort.Genitals);
                    }
                }
                else
                {
                    _activeZoomPanelRect = default;
                }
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

    static void DrawLiveThumb(Rect r, Pawn pawn, bool isPelvic)
    {
        bool active = isPelvic ? _zoomMode == InPlaceZoomMode.Pelvic : _zoomMode == InPlaceZoomMode.Mammary;
        UiFlowLayout.DrawBox(r, AnatomyXRayTextures.ColCardBg, active ? UiFlowLayout.ColActiveBorder : new Color(0.32f, 0.48f, 0.64f, 0.90f));
        AnatomyXRayTextures.EnsureInitialized();

        if (!isPelvic)
        {
            var milk = pawn.CompMilkCumMilkable();
            float fill01 = milk != null && pawn.IsLactating() ? Mathf.Clamp01(milk.GetCombinedFill01()) : 0f;
            if (fill01 > 0.01f)
            {
                float h = (r.height - 6f) * fill01;
                Widgets.DrawBoxSolid(new Rect(r.x + 4f, r.yMax - 3f - h, r.width - 8f, h), new Color(0.96f, 0.88f, 0.58f, 0.35f));
            }
            Texture2D tex = AnatomyXRayTextures.RealMammaryCutoutL;
            GUI.color = Color.white;
            if (tex != null) GUI.DrawTexture(r.ContractedBy(2f), tex);
        }
        else
        {
            var mSnap = MenstruationCompat.ReadVisualSnapshot(pawn);
            if (mSnap.Available)
            {
                Color cBar = mSnap.IsBleeding ? Color.red : (mSnap.IsOvulating ? Color.yellow : new Color(0.95f, 0.62f, 0.72f));
                Widgets.DrawBoxSolid(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, 2.5f), cBar);
            }
            bool hasV = false;
            try { hasV = Genital_Helper.has_vagina(pawn); } catch { }
            Texture2D tex = (XRayV2Renderer.IsAvailable ? XRayV2Renderer.GetStaticPreviewTexture(isMale: !hasV) : null)
                ?? (hasV ? AnatomyXRayTextures.RealPelvisFemaleCutout : AnatomyXRayTextures.RealPelvisMaleCutout);
            GUI.color = Color.white;
            if (tex != null) GUI.DrawTexture(r.ContractedBy(2f), tex);
        }

        if (Widgets.ButtonInvisible(r))
        {
            InPlaceZoomMode target = isPelvic ? InPlaceZoomMode.Pelvic : InPlaceZoomMode.Mammary;
            _zoomMode = (_zoomMode == target) ? InPlaceZoomMode.None : target;
        }
        TooltipHandler.TipRegion(r, (isPelvic ? "MilkCum.XRayTabPelvic" : "MilkCum.XRayTabMammary").Translate());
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
        }
        finally
        {
            GUI.matrix = prevMatrix;
            GUI.color = prevColor;
        }

        if (Widgets.ButtonInvisible(rect))
            NiceHealthTabQuickMenu.OpenContractMenu(pawn);

        string tip = "MilkCum.NhtTaijiHoverTip".Translate(
            BioTaijiResonanceSystem.ZoneLabel(zone),
            (yy >= 0f ? "+" : "") + Mathf.RoundToInt(yy),
            BioTaijiResonanceSystem.TierLabel(tier, hasSib));
        TooltipHandler.TipRegion(rect, tip);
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

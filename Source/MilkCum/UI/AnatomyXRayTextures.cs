using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace MilkCum.UI;

/// <summary>
/// 程序化抗锯齿 2D X 光切面贴图缓存 + 真实人体医学解剖 PNG 镂空贴图懒加载。
/// 采用「反相镂空遮罩」方案：腔室外像素与 <see cref="ColCardBg"/>（#10141B）精确一致。
/// </summary>
[StaticConstructorOnStartup]
internal static class AnatomyXRayTextures
{
    public static readonly Color ColCardBg = new(16f / 255f, 20f / 255f, 27f / 255f, 1.0f);
    public static readonly Color ColCavityVoid = new(8f / 255f, 11f / 255f, 16f / 255f, 1.0f);
    static readonly Color ColOutline = new(0.40f, 0.59f, 0.76f, 0.94f);
    static readonly Color ColInnerGlass = new(0.22f, 0.34f, 0.46f, 0.28f);

    static bool _initialized;
    public static readonly string[] MammaryCupTags = { "B", "C", "D", "F", "G", "H", "I", "J", "K", "L" };

    static bool _realLoaded;
    static readonly Texture2D[] _realMamCupL = new Texture2D[10];
    static readonly Texture2D[] _realMamCupR = new Texture2D[10];
    static Texture2D _realMamL, _realMamR;

    static Texture2D _realPelvisF;
    static Texture2D _realPelvisFCatheter;
    static Texture2D _realPelvisFBladderFull1;
    static Texture2D _realPelvisFBladderFull2;
    static Texture2D _realPelvisFWombInflated1;
    static Texture2D _realPelvisFWombInflated2;
    static Texture2D _realPelvisFWombInflated3;
    static Texture2D _realPelvisFRectumFull;
    static Texture2D _realPelvisFOvulation1;
    static Texture2D _realPelvisFOvulation2;
    static Texture2D _realPelvisFSexVaginal;
    static Texture2D _realPelvisFSexVaginalFlaccid;
    static Texture2D _realPelvisFSexVaginalInflated;
    static Texture2D _realPelvisFSexAnal;
    static Texture2D[] _realPelvisFSexVaginalFrames = System.Array.Empty<Texture2D>();
    static readonly Texture2D[] _realPelvisFPregW = new Texture2D[4];  // index 1..3
    static readonly Texture2D[] _realPelvisFPreg = new Texture2D[11];  // index 1..10

    static Texture2D _realPelvisM;
    static Texture2D _realPelvisMCatheter;
    static Texture2D _realPelvisMBladderFull1;
    static Texture2D _realPelvisMBladderFull2;
    static Texture2D _realPelvisMBladderFull3;
    static Texture2D _realPelvisMRectumFull;
    static Texture2D _realPelvisMErectEjac;
    static Texture2D _realPelvisMSexAnal;

    public static Texture2D RealMammaryCutoutL { get { EnsureRealTextures(); return _realMamL; } }
    public static Texture2D RealMammaryCutoutR { get { EnsureRealTextures(); return _realMamR; } }

    public static Texture2D GetRealMammaryCup(int cupIndex, bool isLeft)
    {
        EnsureRealTextures();
        if (cupIndex >= 0 && cupIndex < 10)
        {
            Texture2D t = isLeft ? _realMamCupL[cupIndex] : _realMamCupR[cupIndex];
            if (t != null) return t;
        }
        return isLeft ? _realMamL : _realMamR;
    }

    public static Texture2D RealPelvisFemaleCutout { get { EnsureRealTextures(); return _realPelvisF; } }
    public static Texture2D RealPelvisFemaleCatheter { get { EnsureRealTextures(); return _realPelvisFCatheter; } }
    public static Texture2D RealPelvisFemaleBladderFull1 { get { EnsureRealTextures(); return _realPelvisFBladderFull1; } }
    public static Texture2D RealPelvisFemaleBladderFull2 { get { EnsureRealTextures(); return _realPelvisFBladderFull2; } }
    public static Texture2D RealPelvisFemaleWombInflated1 { get { EnsureRealTextures(); return _realPelvisFWombInflated1; } }
    public static Texture2D RealPelvisFemaleWombInflated2 { get { EnsureRealTextures(); return _realPelvisFWombInflated2; } }
    public static Texture2D RealPelvisFemaleWombInflated3 { get { EnsureRealTextures(); return _realPelvisFWombInflated3; } }
    public static Texture2D RealPelvisFemaleRectumFull { get { EnsureRealTextures(); return _realPelvisFRectumFull; } }
    public static Texture2D RealPelvisFemaleOvulation1 { get { EnsureRealTextures(); return _realPelvisFOvulation1; } }
    public static Texture2D RealPelvisFemaleOvulation2 { get { EnsureRealTextures(); return _realPelvisFOvulation2; } }
    public static Texture2D RealPelvisFemaleSexVaginal { get { EnsureRealTextures(); return _realPelvisFSexVaginal; } }
    public static Texture2D RealPelvisFemaleSexVaginalFlaccid { get { EnsureRealTextures(); return _realPelvisFSexVaginalFlaccid; } }
    public static Texture2D[] RealPelvisFemaleSexVaginalFrames { get { EnsureRealTextures(); return _realPelvisFSexVaginalFrames; } }
    public static Texture2D RealPelvisFemaleSexVaginalInflated { get { EnsureRealTextures(); return _realPelvisFSexVaginalInflated; } }
    public static Texture2D RealPelvisFemaleSexAnal { get { EnsureRealTextures(); return _realPelvisFSexAnal; } }

    public static Texture2D GetRealPelvisFemalePregW(int week)
    {
        EnsureRealTextures();
        if (week < 1 || week > 3) return null;
        return _realPelvisFPregW[week];
    }

    public static Texture2D GetRealPelvisFemalePreg(int month)
    {
        EnsureRealTextures();
        if (month < 1 || month > 10) return null;
        return _realPelvisFPreg[month];
    }

    public static Texture2D RealPelvisMaleCutout { get { EnsureRealTextures(); return _realPelvisM; } }
    public static Texture2D RealPelvisMaleCatheter { get { EnsureRealTextures(); return _realPelvisMCatheter; } }
    public static Texture2D RealPelvisMaleBladderFull1 { get { EnsureRealTextures(); return _realPelvisMBladderFull1; } }
    public static Texture2D RealPelvisMaleBladderFull2 { get { EnsureRealTextures(); return _realPelvisMBladderFull2; } }
    public static Texture2D RealPelvisMaleBladderFull3 { get { EnsureRealTextures(); return _realPelvisMBladderFull3; } }
    public static Texture2D RealPelvisMaleBladderFull { get { EnsureRealTextures(); return _realPelvisMBladderFull3 ?? _realPelvisMBladderFull2 ?? _realPelvisMBladderFull1; } }
    public static Texture2D RealPelvisMaleRectumFull { get { EnsureRealTextures(); return _realPelvisMRectumFull; } }
    public static Texture2D RealPelvisMaleErectEjac { get { EnsureRealTextures(); return _realPelvisMErectEjac; } }
    public static Texture2D RealPelvisMaleSexAnal { get { EnsureRealTextures(); return _realPelvisMSexAnal; } }

    static void EnsureRealTextures()
    {
        if (_realLoaded) return;
        _realLoaded = true;
        _realMamL = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Mammary_Cutout_L", reportFailure: false);
        _realMamR = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Mammary_Cutout_R", reportFailure: false);
        for (int i = 0; i < MammaryCupTags.Length; i++)
        {
            string tag = MammaryCupTags[i];
            _realMamCupL[i] = ContentFinder<Texture2D>.Get($"UI/XRay/XRay_Mammary_Cup{tag}_Cutout_L", reportFailure: false);
            _realMamCupR[i] = ContentFinder<Texture2D>.Get($"UI/XRay/XRay_Mammary_Cup{tag}_Cutout_R", reportFailure: false);
        }

        _realPelvisF = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Pelvis_Female_Cutout", reportFailure: false);
        _realPelvisFCatheter = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Pelvis_Female_Catheter_Cutout", reportFailure: false);
        _realPelvisFBladderFull1 = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Pelvis_Female_BladderFull1_Cutout", reportFailure: false);
        _realPelvisFBladderFull2 = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Pelvis_Female_BladderFull2_Cutout", reportFailure: false);
        _realPelvisFWombInflated1 = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Pelvis_Female_WombInflated1_Cutout", reportFailure: false);
        _realPelvisFWombInflated2 = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Pelvis_Female_WombInflated2_Cutout", reportFailure: false);
        _realPelvisFWombInflated3 = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Pelvis_Female_WombInflated3_Cutout", reportFailure: false);
        _realPelvisFRectumFull = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Pelvis_Female_RectumFull_Cutout", reportFailure: false);
        _realPelvisFOvulation1 = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Pelvis_Female_Ovulation1_Cutout", reportFailure: false);
        _realPelvisFOvulation2 = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Pelvis_Female_Ovulation2_Cutout", reportFailure: false);
        _realPelvisFSexVaginal = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Pelvis_Female_SexVaginal_Cutout", reportFailure: false);
        _realPelvisFSexVaginalFlaccid = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Pelvis_Female_SexVaginal_Flaccid", reportFailure: false);
        _realPelvisFSexVaginalFrames = LoadFrameSequence("UI/XRay/Frames/SexVaginal_F");
        _realPelvisFSexVaginalInflated = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Pelvis_Female_SexVaginalInflated_Cutout", reportFailure: false);
        _realPelvisFSexAnal = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Pelvis_Female_SexAnal_Cutout", reportFailure: false);
        for (int w = 1; w <= 3; w++)
            _realPelvisFPregW[w] = ContentFinder<Texture2D>.Get($"UI/XRay/XRay_Pelvis_Female_Preg_W{w}_Cutout", reportFailure: false);
        for (int m = 1; m <= 10; m++)
            _realPelvisFPreg[m] = ContentFinder<Texture2D>.Get($"UI/XRay/XRay_Pelvis_Female_Preg_M{m}_Cutout", reportFailure: false);

        _realPelvisM = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Pelvis_Male_Cutout", reportFailure: false);
        _realPelvisMCatheter = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Pelvis_Male_Catheter_Cutout", reportFailure: false);
        _realPelvisMBladderFull1 = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Pelvis_Male_BladderFull1_Cutout", reportFailure: false);
        _realPelvisMBladderFull2 = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Pelvis_Male_BladderFull2_Cutout", reportFailure: false);
        _realPelvisMBladderFull3 = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Pelvis_Male_BladderFull3_Cutout", reportFailure: false);
        _realPelvisMRectumFull = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Pelvis_Male_RectumFull_Cutout", reportFailure: false);
        _realPelvisMErectEjac = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Pelvis_Male_ErectEjac_Cutout", reportFailure: false);
        _realPelvisMSexAnal = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Pelvis_Male_SexAnal_Cutout", reportFailure: false);
    }

    public static Texture2D BreastCutoutLeft { get; private set; }
    public static Texture2D BreastCutoutRight { get; private set; }
    public static Texture2D BreastRimLeft { get; private set; }
    public static Texture2D BreastRimRight { get; private set; }
    public static Texture2D BreastDuctsLeft { get; private set; }
    public static Texture2D BreastDuctsRight { get; private set; }
    public static Texture2D BreastNippleLeft { get; private set; }
    public static Texture2D BreastNippleRight { get; private set; }
    public static Texture2D BreastScarCapLeft { get; private set; }
    public static Texture2D BreastScarCapRight { get; private set; }

    public static Texture2D BladderCutout { get; private set; }
    public static Texture2D BladderRim { get; private set; }
    public static Texture2D UterusCutout { get; private set; }
    public static Texture2D UterusRim { get; private set; }
    public static Texture2D RectumCutout { get; private set; }
    public static Texture2D RectumRim { get; private set; }

    public static Texture2D UrethraMaleCurve { get; private set; }
    public static Texture2D UrethraFemaleStraight { get; private set; }

    public static Texture2D SoftGlow { get; private set; }
    public static Texture2D Droplet { get; private set; }
    public static Texture2D PlugSilhouette { get; private set; }
    public static Texture2D ClampRing { get; private set; }
    public static Texture2D TaijiMedallion { get; private set; }
    public static Texture2D FetusEarly { get; private set; }
    public static Texture2D FetusMid { get; private set; }
    public static Texture2D FetusLate { get; private set; }
    public static Texture2D PenetrationShaft { get; private set; }
    public static Texture2D DollBreastCup { get; private set; }
    public static Texture2D DollBreastCurve { get; private set; }
    public static Texture2D DollNipple { get; private set; }
    public static Texture2D DollVulva { get; private set; }
    public static Texture2D DollPenis { get; private set; }
    public static Texture2D DollTestes { get; private set; }
    public static Texture2D DollSwollenBelly { get; private set; }
    public static Texture2D DollOrganUterusOvaries { get; private set; }
    public static Texture2D DollOrganBladder { get; private set; }
    public static Texture2D DollOrganRectum { get; private set; }
    public static Texture2D DollOrganTestes { get; private set; }
    public static Texture2D FluidTexMilk { get; private set; }
    public static Texture2D FluidTexUrine { get; private set; }
    public static Texture2D FluidTexCum { get; private set; }
    public static Texture2D FluidTexGirlCum { get; private set; }
    public static Texture2D FluidTexBlood { get; private set; }
    public static Texture2D FluidTexLatex { get; private set; }
    public static Texture2D MeniscusSheen { get; private set; }
    public static Texture2D MeniscusSubShadow { get; private set; }
    public static Texture2D CavityInnerAo { get; private set; }
    public static Texture2D DeviceAnalPlug { get; private set; }
    public static Texture2D DeviceVaginalPlug { get; private set; }
    public static Texture2D DetailHymen { get; private set; }
    public static Texture2D DetailParasite { get; private set; }
    public static Texture2D DetailCondomBulb { get; private set; }
    public static Texture2D DetailNippleScar { get; private set; }
    public static Texture2D DetailIUD { get; private set; }
    public static Texture2D DetailOvum { get; private set; }
    public static Texture2D DetailEgg { get; private set; }
    public static Texture2D DeviceVibrator { get; private set; }
    public static Texture2D DeviceFoleyBalloon { get; private set; }
    public static Texture2D DeviceBreastPumpCupL { get; private set; }
    public static Texture2D DeviceBreastPumpCupR { get; private set; }
    public static Texture2D DeviceNippleRing { get; private set; }
    public static Texture2D DeviceNursingPad { get; private set; }
    public static Texture2D DeviceGenitalPumpCup { get; private set; }
    public static Texture2D DeviceCumPumpSleeve { get; private set; }
    public static Texture2D DeviceVaginaPumpCup { get; private set; }
    public static Texture2D RippleRing { get; private set; }

    public static void EnsureInitialized()
    {
        if (_initialized && BreastCutoutLeft != null) return;
        _initialized = true;

        BreastCutoutLeft = BuildCutout(192, 192, (u, v) => BreastSdf(u, v), 0.022f);
        BreastCutoutRight = BuildCutout(192, 192, (u, v) => BreastSdf(1f - u, v), 0.022f);
        BreastRimLeft = BuildRimGlow(192, 192, (u, v) => BreastSdf(u, v), 0.048f);
        BreastRimRight = BuildRimGlow(192, 192, (u, v) => BreastSdf(1f - u, v), 0.048f);
        BreastDuctsLeft = BuildBreastDucts(192, 192, flipX: false);
        BreastDuctsRight = BuildBreastDucts(192, 192, flipX: true);
        BreastNippleLeft = BuildBreastNipple(192, 192, flipX: false);
        BreastNippleRight = BuildBreastNipple(192, 192, flipX: true);
        BreastScarCapLeft = BuildBreastScarCap(192, 192, flipX: false);
        BreastScarCapRight = BuildBreastScarCap(192, 192, flipX: true);

        BladderCutout = BuildCutout(128, 128, BladderSdf, 0.028f);
        BladderRim = BuildRimGlow(128, 128, BladderSdf, 0.056f);

        UterusCutout = BuildCutout(144, 144, UterusSdf, 0.026f);
        UterusRim = BuildRimGlow(144, 144, UterusSdf, 0.054f);

        RectumCutout = BuildCutout(128, 144, RectumSdf, 0.026f);
        RectumRim = BuildRimGlow(128, 144, RectumSdf, 0.054f);

        UrethraMaleCurve = BuildUrethraMaleCurve(128, 128);
        UrethraFemaleStraight = BuildUrethraFemaleStraight(128, 128);

        SoftGlow = BuildSoftGlow(64);
        Droplet = BuildDroplet(24);
        PlugSilhouette = BuildPlugSilhouette(48, 64);
        ClampRing = BuildClampRing(32);
        DetailIUD = BuildDetailIUD(32);
        DetailOvum = BuildDetailOvum(32);
        DetailEgg = BuildDetailEgg(32);
        TaijiMedallion = BuildTaijiMedallion(96);
        FetusEarly = BuildFetusSprite(64, stage: 0);
        FetusMid = BuildFetusSprite(96, stage: 1);
        FetusLate = BuildFetusSprite(128, stage: 2);
        PenetrationShaft = BuildPenetrationShaft(48, 128);
        DollBreastCup = BuildDollBreastCup(48);
        DollBreastCurve = BuildDollBreastCurve(96);
        DollNipple = BuildDollNipple(32);
        DollVulva = BuildDollVulva(64);
        DollPenis = BuildDollPenis(64, 96);
        DollTestes = BuildDollTestes(64, 48);
        DollSwollenBelly = BuildDollSwollenBelly(96, 64);
        DollOrganUterusOvaries = BuildDollOrganUterusOvaries(128, 96);
        DollOrganBladder = BuildDollOrganBladder(64, 64);
        DollOrganRectum = BuildDollOrganRectum(48, 72);
        DollOrganTestes = BuildDollOrganTestes(96, 64);
        FluidTexMilk = BuildFluidTexMilk(256);
        FluidTexUrine = BuildFluidTexUrine(256);
        FluidTexCum = BuildFluidTexCum(256);
        FluidTexGirlCum = BuildFluidTexGirlCum(256);
        FluidTexBlood = BuildFluidTexBlood(256);
        FluidTexLatex = BuildFluidTexLatex(256);
        MeniscusSheen = BuildMeniscusSheen(128, 32);
        MeniscusSubShadow = BuildMeniscusSubShadow(128, 24);
        CavityInnerAo = BuildCavityInnerAo(128);
        DeviceAnalPlug = BuildDeviceAnalPlug(48, 64);
        DeviceVibrator = BuildDeviceVibrator(48, 96);
        DeviceFoleyBalloon = BuildDeviceFoleyBalloon(32);
        DeviceBreastPumpCupL = BuildDeviceBreastPumpCup(96, flipX: false);
        DeviceBreastPumpCupR = BuildDeviceBreastPumpCup(96, flipX: true);
        DeviceNippleRing = BuildDeviceNippleRing(32);
        DeviceNursingPad = BuildDeviceNursingPad(32, 48);
        DeviceGenitalPumpCup = BuildDeviceGenitalPumpCup(64);
        DeviceCumPumpSleeve = BuildDeviceCumPumpSleeve(96, 64);
        DeviceVaginaPumpCup = BuildDeviceVaginaPumpCup(72, 64);
        RippleRing = ContentFinder<Texture2D>.Get("UI/XRay/Fluids/Fluid_Ripple", reportFailure: false) ?? BuildRippleRing(48);
        FluidTexMilk = LoadFluidRepeat("UI/XRay/Fluids/Fluid_Milk") ?? FluidTexMilk;
        FluidTexUrine = LoadFluidRepeat("UI/XRay/Fluids/Fluid_Urine") ?? FluidTexUrine;
        FluidTexCum = LoadFluidRepeat("UI/XRay/Fluids/Fluid_Cum") ?? FluidTexCum;
        FluidTexGirlCum = LoadFluidRepeat("UI/XRay/Fluids/Fluid_GirlCum") ?? FluidTexGirlCum;
        FluidTexBlood = LoadFluidRepeat("UI/XRay/Fluids/Fluid_Blood") ?? FluidTexBlood;
        FluidTexLatex = LoadFluidRepeat("UI/XRay/Fluids/Fluid_Latex") ?? FluidTexLatex;
        MeniscusSheen = ContentFinder<Texture2D>.Get("UI/XRay/Fluids/Fluid_Meniscus", reportFailure: false) ?? MeniscusSheen;
        MeniscusSubShadow = ContentFinder<Texture2D>.Get("UI/XRay/Fluids/Fluid_SubShadow", reportFailure: false) ?? MeniscusSubShadow;
        CavityInnerAo = ContentFinder<Texture2D>.Get("UI/XRay/Fluids/Cavity_InnerAo", reportFailure: false) ?? CavityInnerAo;
        SoftGlow = ContentFinder<Texture2D>.Get("UI/XRay/Fluids/FX_SoftGlow", reportFailure: false) ?? SoftGlow;
        Droplet = ContentFinder<Texture2D>.Get("UI/XRay/Fluids/Fluid_Droplet", reportFailure: false) ?? Droplet;

        DeviceAnalPlug = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_AnalPlug", reportFailure: false) ?? DeviceAnalPlug;
        DeviceVaginalPlug = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_VaginalPlug", reportFailure: false) ?? DeviceAnalPlug;
        DeviceVibrator = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_Vibrator", reportFailure: false) ?? DeviceVibrator;
        DeviceFoleyBalloon = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_FoleyBalloon", reportFailure: false) ?? DeviceFoleyBalloon;
        DeviceBreastPumpCupL = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_BreastPump_L", reportFailure: false) ?? DeviceBreastPumpCupL;
        DeviceBreastPumpCupR = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_BreastPump_R", reportFailure: false) ?? DeviceBreastPumpCupR;
        DeviceNippleRing = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_NippleRing", reportFailure: false) ?? DeviceNippleRing;
        DeviceNursingPad = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_NursingPad", reportFailure: false) ?? DeviceNursingPad;
        DeviceCumPumpSleeve = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_CumPump_Sleeve", reportFailure: false) ?? DeviceCumPumpSleeve;
        DeviceVaginaPumpCup = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_VaginaPump_Cup", reportFailure: false) ?? DeviceVaginaPumpCup;
        ClampRing = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_VasectomyClamp", reportFailure: false) ?? ClampRing;
        DetailHymen = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_Hymen", reportFailure: false);
        DetailParasite = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_Parasite", reportFailure: false);
        DetailCondomBulb = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_CondomBulb", reportFailure: false);
        DetailNippleScar = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_NippleScar", reportFailure: false);
        TaijiMedallion = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/UI_TaijiMedallion", reportFailure: false) ?? TaijiMedallion;

        DollBreastCurve = ContentFinder<Texture2D>.Get("UI/XRay/Doll/Doll_BreastCurve", reportFailure: false) ?? DollBreastCurve;
        DollBreastCup = DollBreastCurve;
        DollNipple = ContentFinder<Texture2D>.Get("UI/XRay/Doll/Doll_Nipple", reportFailure: false) ?? DollNipple;
        DollVulva = ContentFinder<Texture2D>.Get("UI/XRay/Doll/Doll_Vulva", reportFailure: false) ?? DollVulva;
        DollPenis = ContentFinder<Texture2D>.Get("UI/XRay/Doll/Doll_Penis", reportFailure: false) ?? DollPenis;
        DollTestes = ContentFinder<Texture2D>.Get("UI/XRay/Doll/Doll_Testes", reportFailure: false) ?? DollTestes;
        DollSwollenBelly = ContentFinder<Texture2D>.Get("UI/XRay/Doll/Doll_SwollenBelly", reportFailure: false) ?? DollSwollenBelly;
        DollOrganUterusOvaries = ContentFinder<Texture2D>.Get("UI/XRay/Doll/Doll_Organ_UterusOvaries", reportFailure: false) ?? DollOrganUterusOvaries;
        DollOrganBladder = ContentFinder<Texture2D>.Get("UI/XRay/Doll/Doll_Organ_Bladder", reportFailure: false) ?? DollOrganBladder;
        DollOrganRectum = ContentFinder<Texture2D>.Get("UI/XRay/Doll/Doll_Organ_Rectum", reportFailure: false) ?? DollOrganRectum;
        DollOrganTestes = ContentFinder<Texture2D>.Get("UI/XRay/Doll/Doll_Organ_Testes", reportFailure: false) ?? DollOrganTestes;
    }

    static Texture2D LoadFluidRepeat(string path)
    {
        Texture2D tex = ContentFinder<Texture2D>.Get(path, reportFailure: false);
        if (tex != null)
        {
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
        }
        return tex;
    }

    static Texture2D[] LoadFrameSequence(string prefix, int maxFrames = 16)
    {
        var list = new List<Texture2D>(maxFrames);
        for (int i = 0; i < maxFrames; i++)
        {
            Texture2D tex = ContentFinder<Texture2D>.Get($"{prefix}{i:00}", reportFailure: false);
            if (tex == null) break;
            list.Add(tex);
        }
        return list.ToArray();
    }

    static Texture2D CreateTex(int w, int h, Color32[] pixels)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        tex.SetPixels32(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return tex;
    }

    delegate float SdfFunc(float u, float v);

    // u,v ∈ [0,1], v=0 底部, v=1 顶部
    static Texture2D BuildCutout(int w, int h, SdfFunc sdfFn, float borderW)
    {
        var px = new Color32[w * h];
        float aa = 1.5f / Mathf.Min(w, h);
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float d = sdfFn(u, v);
                Color c;
                if (d > borderW * 0.65f + aa)
                {
                    c = ColCardBg;
                }
                else if (d < -borderW * 0.9f - aa)
                {
                    float inner = Mathf.Clamp01(1f - (-d - borderW * 0.9f) / 0.09f);
                    c = new Color(ColInnerGlass.r, ColInnerGlass.g, ColInnerGlass.b, ColInnerGlass.a * inner * inner);
                }
                else
                {
                    float outsideT = Smoothstep(-borderW * 0.2f, borderW * 0.65f + aa, d);
                    float lineAlpha = Smoothstep(-borderW * 0.9f - aa, -borderW * 0.35f, d);
                    Color wall = Color.Lerp(ColOutline, ColCardBg, outsideT);
                    wall.a = Mathf.Lerp(lineAlpha * ColOutline.a, 1f, outsideT);
                    c = wall;
                }
                px[y * w + x] = c;
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D BuildRimGlow(int w, int h, SdfFunc sdfFn, float rimW)
    {
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float d = sdfFn(u, v);
                float dist = Mathf.Abs(d);
                float a = dist < rimW ? (1f - dist / rimW) : 0f;
                a = a * a;
                px[y * w + x] = new Color(1f, 1f, 1f, a);
            }
        }
        return CreateTex(w, h, px);
    }

    // 解剖左乳（屏幕右侧卡片）：胸壁在左侧 u≈0.14，饱满水滴穹顶向外侧右下突出至 u≈0.83, v≈0.39
    static float BreastSdf(float u, float v)
    {
        // 主椭圆体
        float dx = (u - 0.44f) / 0.36f;
        float dy = (v - 0.46f) / 0.34f;
        float mainBlob = Mathf.Sqrt(dx * dx + dy * dy) - 1f;

        // 上斜胸大肌过渡
        float dUpper = SdSegment(u, v, 0.16f, 0.80f, 0.72f, 0.52f) - 0.11f;
        float dLower = SdSegment(u, v, 0.16f, 0.20f, 0.69f, 0.34f) - 0.10f;
        float dome = SmoothMin(mainBlob * 0.32f, SmoothMin(dUpper, dLower, 0.12f), 0.10f);

        // 平滑削平内侧胸壁
        float chestWall = 0.15f - u;
        return SmoothMax(dome, chestWall, 0.045f);
    }

    static Texture2D BuildBreastDucts(int w, int h, bool flipX)
    {
        var px = new Color32[w * h];
        Vector2 apex = new(0.79f, 0.41f);
        Vector2[] starts =
        {
            new(0.24f, 0.72f),
            new(0.22f, 0.58f),
            new(0.23f, 0.44f),
            new(0.26f, 0.30f),
            new(0.36f, 0.62f),
            new(0.38f, 0.49f),
            new(0.40f, 0.36f),
            new(0.50f, 0.56f),
            new(0.52f, 0.38f),
        };
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float uRaw = (x + 0.5f) / w;
                float u = flipX ? (1f - uRaw) : uRaw;
                float dBreast = BreastSdf(u, v);
                if (dBreast > -0.025f)
                {
                    px[y * w + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float minD = 10f;
                for (int i = 0; i < starts.Length; i++)
                {
                    Vector2 s = starts[i];
                    Vector2 ctrl = new(
                        Mathf.Lerp(s.x, apex.x, 0.48f),
                        Mathf.Lerp(s.y, apex.y, 0.36f));
                    minD = Mathf.Min(minD, SdQuadBezierApprox(u, v, s, ctrl, apex));
                }

                float tube = 1f - Smoothstep(0.004f, 0.013f, minD);
                float lobeGlow = 0f;
                for (int i = 0; i < 4; i++)
                {
                    float ld = Vector2.Distance(new Vector2(u, v), starts[i]);
                    lobeGlow = Mathf.Max(lobeGlow, (1f - Smoothstep(0.015f, 0.055f, ld)) * 0.45f);
                }
                float a = Mathf.Clamp01(tube * 0.52f + lobeGlow);
                px[y * w + x] = new Color(0.86f, 0.94f, 1.0f, a);
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D BuildBreastNipple(int w, int h, bool flipX)
    {
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float uRaw = (x + 0.5f) / w;
                float u = flipX ? (1f - uRaw) : uRaw;
                float dTip = SdSegment(u, v, 0.79f, 0.41f, 0.885f, 0.395f) - 0.036f;
                float dCanal = SdSegment(u, v, 0.77f, 0.413f, 0.895f, 0.393f) - 0.007f;
                if (dTip < 0.012f)
                {
                    float body = 1f - Smoothstep(-0.008f, 0.012f, dTip);
                    float edge = 1f - Smoothstep(0.0f, 0.014f, Mathf.Abs(dTip));
                    Color c = Color.Lerp(new Color(0.72f, 0.52f, 0.56f, body * 0.92f),
                        new Color(0.95f, 0.72f, 0.76f, 0.95f), edge * 0.65f);
                    if (dCanal < 0.005f)
                        c = Color.Lerp(c, new Color(0.98f, 0.95f, 0.86f, 0.95f), 0.72f);
                    px[y * w + x] = c;
                }
                else
                {
                    px[y * w + x] = new Color32(0, 0, 0, 0);
                }
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D BuildBreastScarCap(int w, int h, bool flipX)
    {
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float uRaw = (x + 0.5f) / w;
                float u = flipX ? (1f - uRaw) : uRaw;
                float dBar = SdSegment(u, v, 0.79f, 0.35f, 0.79f, 0.47f) - 0.018f;
                float dX1 = SdSegment(u, v, 0.76f, 0.37f, 0.84f, 0.45f) - 0.010f;
                float dX2 = SdSegment(u, v, 0.76f, 0.45f, 0.84f, 0.37f) - 0.010f;
                float d = Mathf.Min(dBar, Mathf.Min(dX1, dX2));
                if (d < 0.010f)
                {
                    float a = 1f - Smoothstep(-0.004f, 0.010f, d);
                    Color c = d == dBar
                        ? new Color(0.75f, 0.16f, 0.16f, a * 0.95f)
                        : new Color(1.0f, 0.62f, 0.28f, a * 0.98f);
                    px[y * w + x] = c;
                }
                else
                {
                    px[y * w + x] = new Color32(0, 0, 0, 0);
                }
            }
        }
        return CreateTex(w, h, px);
    }

    // 膀胱：圆润倒三角/水滴囊腔
    static float BladderSdf(float u, float v)
    {
        float cx = 0.5f;
        float widthAtV = Mathf.Lerp(0.11f, 0.34f, Smoothstep(0.10f, 0.66f, v));
        float dx = (u - cx) / Mathf.Max(0.08f, widthAtV);
        float dy = (v - 0.52f) / 0.35f;
        float sac = (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * 0.26f;
        float neck = SdSegment(u, v, 0.5f, 0.10f, 0.5f, 0.28f) - 0.075f;
        return SmoothMin(sac, neck, 0.07f);
    }

    // 子宫：上宽下窄倒梨形 + 底部宫颈管
    static float UterusSdf(float u, float v)
    {
        float dx = (u - 0.5f) / 0.33f;
        float dy = (v - 0.60f) / 0.28f;
        float fundus = (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * 0.28f;
        float hornL = SdSegment(u, v, 0.50f, 0.66f, 0.22f, 0.78f) - 0.075f;
        float hornR = SdSegment(u, v, 0.50f, 0.66f, 0.78f, 0.78f) - 0.075f;
        float cervix = SdSegment(u, v, 0.50f, 0.12f, 0.50f, 0.44f) - 0.105f;
        float body = SmoothMin(fundus, SmoothMin(hornL, hornR, 0.08f), 0.08f);
        return SmoothMin(body, cervix, 0.09f);
    }

    // 直肠：温和 S 弯曲壶腹 + 下端肛管
    static float RectumSdf(float u, float v)
    {
        float d1 = SdSegment(u, v, 0.56f, 0.86f, 0.46f, 0.62f) - 0.17f;
        float d2 = SdSegment(u, v, 0.46f, 0.62f, 0.52f, 0.36f) - 0.22f;
        float d3 = SdSegment(u, v, 0.52f, 0.36f, 0.49f, 0.10f) - 0.11f;
        return SmoothMin(d1, SmoothMin(d2, d3, 0.09f), 0.09f);
    }

    static Texture2D BuildUrethraMaleCurve(int w, int h)
    {
        var px = new Color32[w * h];
        Vector2 p0 = new(0.50f, 0.96f);
        Vector2 p1 = new(0.42f, 0.56f);
        Vector2 p2 = new(0.22f, 0.46f);
        Vector2 p3 = new(0.20f, 0.10f);
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float d = Mathf.Min(
                    SdQuadBezierApprox(u, v, p0, p1, p2),
                    SdSegment(u, v, p2.x, p2.y, p3.x, p3.y));
                float outer = 1f - Smoothstep(0.036f, 0.056f, d);
                float lumen = 1f - Smoothstep(0.012f, 0.024f, d);
                Color c = Color.Lerp(new Color(0.42f, 0.72f, 0.90f, outer * 0.85f),
                    new Color(0.08f, 0.14f, 0.20f, lumen * 0.92f), lumen);
                px[y * w + x] = c;
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D BuildUrethraFemaleStraight(int w, int h)
    {
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float d = SdSegment(u, v, 0.50f, 0.96f, 0.50f, 0.34f);
                float outer = 1f - Smoothstep(0.044f, 0.064f, d);
                float lumen = 1f - Smoothstep(0.018f, 0.030f, d);
                Color c = Color.Lerp(new Color(0.42f, 0.78f, 0.94f, outer * 0.85f),
                    new Color(0.08f, 0.14f, 0.20f, lumen * 0.92f), lumen);
                px[y * w + x] = c;
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D BuildSoftGlow(int size)
    {
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            float dy = ((y + 0.5f) / size - 0.5f) * 2f;
            for (int x = 0; x < size; x++)
            {
                float dx = ((x + 0.5f) / size - 0.5f) * 2f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - r);
                a = a * a * (3f - 2f * a);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        return CreateTex(size, size, px);
    }

    static Texture2D BuildDroplet(int size)
    {
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float d = SdSegment(u, v, 0.5f, 0.34f, 0.5f, 0.70f) - Mathf.Lerp(0.24f, 0.06f, Mathf.Clamp01((v - 0.30f) / 0.45f));
                float a = 1f - Smoothstep(-0.04f, 0.06f, d);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        return CreateTex(size, size, px);
    }

    static Texture2D BuildPlugSilhouette(int w, int h)
    {
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float bulbDx = (u - 0.5f) / 0.30f;
                float bulbDy = (v - 0.62f) / 0.25f;
                float bulb = (Mathf.Sqrt(bulbDx * bulbDx + bulbDy * bulbDy) - 1f) * 0.22f;
                float stem = SdSegment(u, v, 0.5f, 0.16f, 0.5f, 0.48f) - 0.085f;
                float baseFlange = SdSegment(u, v, 0.22f, 0.14f, 0.78f, 0.14f) - 0.055f;
                float d = SmoothMin(bulb, SmoothMin(stem, baseFlange, 0.04f), 0.05f);
                float a = 1f - Smoothstep(-0.01f, 0.03f, d);
                float highlight = 1f - Smoothstep(0.0f, 0.14f, Vector2.Distance(new Vector2(u, v), new Vector2(0.42f, 0.68f)));
                Color c = Color.Lerp(new Color(0.76f, 0.36f, 0.90f, a * 0.94f),
                    new Color(0.98f, 0.86f, 1.0f, a), highlight * 0.45f);
                px[y * w + x] = c;
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D BuildClampRing(int size)
    {
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float r = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
                float ring = Mathf.Abs(r - 0.32f) - 0.09f;
                float slash = SdSegment(u, v, 0.24f, 0.24f, 0.76f, 0.76f) - 0.07f;
                float d = Mathf.Min(ring, slash);
                float a = 1f - Smoothstep(-0.02f, 0.04f, d);
                px[y * size + x] = new Color(1.0f, 0.42f, 0.32f, a * 0.96f);
            }
        }
        return CreateTex(size, size, px);
    }

    static Texture2D BuildTaijiMedallion(int size)
    {
        var px = new Color32[size * size];
        Color colYang = new(0.97f, 0.90f, 0.68f, 1f);
        Color colYin = new(0.18f, 0.14f, 0.28f, 1f);
        Color colRing = new(0.86f, 0.72f, 0.38f, 0.95f);

        for (int y = 0; y < size; y++)
        {
            float py = ((y + 0.5f) / size - 0.5f) * 2f;
            for (int x = 0; x < size; x++)
            {
                float pxC = ((x + 0.5f) / size - 0.5f) * 2f;
                float r = Mathf.Sqrt(pxC * pxC + py * py);
                if (r > 0.98f)
                {
                    px[y * size + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float outerA = 1f - Smoothstep(0.90f, 0.98f, r);
                if (r > 0.84f)
                {
                    px[y * size + x] = new Color(colRing.r, colRing.g, colRing.b, colRing.a * outerA);
                    continue;
                }

                const float R = 0.84f;
                float halfR = R * 0.5f;
                float dTop = Mathf.Sqrt(pxC * pxC + (py - halfR) * (py - halfR));
                float dBot = Mathf.Sqrt(pxC * pxC + (py + halfR) * (py + halfR));

                // 右半为阳，左半为阴；上半小圆补阳，下半小圆补阴
                bool isYang = pxC > 0f;
                if (dTop < halfR) isYang = true;
                else if (dBot < halfR) isYang = false;

                // 太极鱼眼
                if (dTop < R * 0.13f) isYang = false;
                else if (dBot < R * 0.13f) isYang = true;

                Color c = isYang ? colYang : colYin;
                float innerRim = 1f - Smoothstep(0.80f, 0.85f, r);
                c = Color.Lerp(colRing, c, innerRim);
                c.a = outerA;
                px[y * size + x] = c;
            }
        }
        return CreateTex(size, size, px);
    }

    static float SdSegment(float px, float py, float ax, float ay, float bx, float by)
    {
        float pax = px - ax;
        float pay = py - ay;
        float bax = bx - ax;
        float bay = by - ay;
        float denom = bax * bax + bay * bay;
        float h = denom > 1e-6f ? Mathf.Clamp01((pax * bax + pay * bay) / denom) : 0f;
        float dx = pax - bax * h;
        float dy = pay - bay * h;
        return Mathf.Sqrt(dx * dx + dy * dy);
    }

    static float SdQuadBezierApprox(float px, float py, Vector2 p0, Vector2 p1, Vector2 p2)
    {
        float minD = 10f;
        Vector2 prev = p0;
        const int steps = 8;
        for (int i = 1; i <= steps; i++)
        {
            float t = i / (float)steps;
            float inv = 1f - t;
            Vector2 cur = inv * inv * p0 + 2f * inv * t * p1 + t * t * p2;
            minD = Mathf.Min(minD, SdSegment(px, py, prev.x, prev.y, cur.x, cur.y));
            prev = cur;
        }
        return minD;
    }

    static float Smoothstep(float edge0, float edge1, float x)
    {
        float t = Mathf.Clamp01((x - edge0) / Mathf.Max(1e-5f, edge1 - edge0));
        return t * t * (3f - 2f * t);
    }

    static float SmoothMin(float a, float b, float k)
    {
        float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / Mathf.Max(1e-5f, k));
        return Mathf.Lerp(b, a, h) - k * h * (1f - h);
    }

    static float SmoothMax(float a, float b, float k) => -SmoothMin(-a, -b, k);

    static Texture2D BuildFetusSprite(int size, int stage)
    {
        var px = new Color32[size * size];
        Color colSac = new(0.98f, 0.88f, 0.65f, 0.24f);
        Color colBody = new(1.00f, 0.84f, 0.78f, 0.94f);
        Color colRim = new(1.00f, 0.95f, 0.88f, 0.96f);

        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float sacR = Vector2.Distance(new Vector2(u, v), new Vector2(0.50f, 0.50f));
                float sacA = (1f - Smoothstep(0.36f, 0.48f, sacR)) * colSac.a;
                Color c = new(colSac.r, colSac.g, colSac.b, sacA);

                float dBody;
                if (stage == 0)
                {
                    float dEmbryo = SdQuadBezierApprox(u, v, new(0.42f, 0.60f), new(0.58f, 0.52f), new(0.46f, 0.36f)) - 0.085f;
                    float dHead = Vector2.Distance(new Vector2(u, v), new Vector2(0.43f, 0.60f)) - 0.11f;
                    dBody = SmoothMin(dEmbryo, dHead, 0.04f);
                }
                else if (stage == 1)
                {
                    float dHead = Vector2.Distance(new Vector2(u, v), new Vector2(0.42f, 0.64f)) - 0.155f;
                    float dSpine = SdQuadBezierApprox(u, v, new(0.46f, 0.56f), new(0.68f, 0.44f), new(0.44f, 0.28f)) - 0.105f;
                    float dLimb = SdSegment(u, v, 0.46f, 0.42f, 0.34f, 0.36f) - 0.045f;
                    dBody = SmoothMin(SmoothMin(dHead, dSpine, 0.05f), dLimb, 0.04f);
                }
                else
                {
                    float dHead = Vector2.Distance(new Vector2(u, v), new Vector2(0.46f, 0.30f)) - 0.18f;
                    float dSpine = SdQuadBezierApprox(u, v, new(0.48f, 0.42f), new(0.68f, 0.58f), new(0.40f, 0.72f)) - 0.135f;
                    float dLeg = SdSegment(u, v, 0.40f, 0.72f, 0.32f, 0.54f) - 0.065f;
                    float dArm = SdSegment(u, v, 0.50f, 0.48f, 0.36f, 0.42f) - 0.052f;
                    dBody = SmoothMin(SmoothMin(dHead, dSpine, 0.05f), SmoothMin(dLeg, dArm, 0.04f), 0.04f);
                }

                if (dBody < 0.03f)
                {
                    float ba = 1f - Smoothstep(-0.015f, 0.025f, dBody);
                    float edge = 1f - Smoothstep(0f, 0.03f, Mathf.Abs(dBody));
                    Color bc = Color.Lerp(colBody, colRim, edge * 0.55f);
                    bc.a *= ba;
                    c = Color.Lerp(c, bc, bc.a);
                    c.a = Mathf.Max(sacA, bc.a);
                }
                px[y * size + x] = c;
            }
        }
        return CreateTex(size, size, px);
    }

    static Texture2D BuildPenetrationShaft(int w, int h)
    {
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float dShaft = SdSegment(u, v, 0.5f, 0.04f, 0.5f, 0.80f) - 0.24f;
                float dHead = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.82f)) - 0.27f;
                float d = SmoothMin(dShaft, dHead, 0.06f);
                if (d > 0.04f)
                {
                    px[y * w + x] = new Color32(0, 0, 0, 0);
                    continue;
                }
                float a = 1f - Smoothstep(-0.02f, 0.04f, d);
                float ridge = 1f - Smoothstep(0f, 0.07f, Mathf.Abs(v - 0.72f));
                float spec = 1f - Smoothstep(0f, 0.16f, Mathf.Abs(u - 0.36f));
                Color c = Color.Lerp(new Color(0.88f, 0.56f, 0.64f, a * 0.88f),
                    new Color(1.0f, 0.86f, 0.88f, a * 0.94f), Mathf.Clamp01(spec * 0.45f + ridge * 0.25f));
                px[y * w + x] = c;
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D BuildDollBreastCup(int size) => BuildDollBreastCurve(size);

    /// <summary>开口朝上的柔和下胸弧（无封闭顶圈，贴合 Nice Health Tab 单色线稿风格）。</summary>
    static Texture2D BuildDollBreastCurve(int size)
    {
        var px = new Color32[size * size];
        Color ink = new(0.11f, 0.11f, 0.13f, 1f);
        Color shadow = new(0.76f, 0.77f, 0.80f, 1f);
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                // 仅绘制下半弧，两端渐细收尖
                float dArc = SdQuadBezierApprox(u, v, new Vector2(0.14f, 0.56f), new Vector2(0.50f, 0.14f), new Vector2(0.86f, 0.56f));
                float taper = Smoothstep(0.10f, 0.34f, u) * (1f - Smoothstep(0.66f, 0.90f, u));
                float halfW = Mathf.Lerp(0.008f, 0.036f, taper);
                float lineA = (1f - Smoothstep(halfW * 0.45f, halfW + 0.018f, dArc)) * taper;

                // 弧内极浅柔和阴影
                float curveY = 0.56f - 0.21f * 4f * Mathf.Clamp01((u - 0.14f) / 0.72f) * (1f - Mathf.Clamp01((u - 0.14f) / 0.72f));
                float shA = 0f;
                if (v >= curveY && v <= curveY + 0.18f && u > 0.16f && u < 0.84f)
                {
                    float vt = (v - curveY) / 0.18f;
                    shA = (1f - vt) * (1f - vt) * taper * 0.26f;
                }

                float a = Mathf.Clamp01(Mathf.Max(lineA * 0.92f, shA));
                Color c = lineA > 0.05f ? Color.Lerp(shadow, ink, Mathf.Clamp01(lineA * 1.15f)) : shadow;
                c.a = a;
                px[y * size + x] = c;
            }
        }
        return CreateTex(size, size, px);
    }

    static Texture2D BuildDollNipple(int size)
    {
        var px = new Color32[size * size];
        Color areola = new(0.62f, 0.38f, 0.34f, 1f);
        Color center = new(0.45f, 0.22f, 0.20f, 1f);
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float r = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
                float outerA = (1f - Smoothstep(0.24f, 0.42f, r)) * 0.85f;
                float innerT = 1f - Smoothstep(0.08f, 0.20f, r);
                Color c = Color.Lerp(areola, center, innerT);
                c.a = Mathf.Clamp01(Mathf.Max(outerA, innerT * 0.95f));
                px[y * size + x] = c;
            }
        }
        return CreateTex(size, size, px);
    }

    static Texture2D BuildDollVulva(int size)
    {
        var px = new Color32[size * size];
        Color ink = new(0.11f, 0.11f, 0.13f, 1f);
        Color inner = new(0.84f, 0.72f, 0.74f, 1f);
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float dCleft = SdSegment(u, v, 0.50f, 0.16f, 0.50f, 0.78f);
                float dLipL = SdQuadBezierApprox(u, v, new Vector2(0.48f, 0.82f), new Vector2(0.32f, 0.48f), new Vector2(0.47f, 0.14f));
                float dLipR = SdQuadBezierApprox(u, v, new Vector2(0.52f, 0.82f), new Vector2(0.68f, 0.48f), new Vector2(0.53f, 0.14f));
                float dHood = Vector2.Distance(new Vector2(u, v), new Vector2(0.50f, 0.72f)) - 0.045f;

                float lineA = Mathf.Max(
                    1f - Smoothstep(0.014f, 0.038f, dCleft),
                    Mathf.Max(1f - Smoothstep(0.012f, 0.034f, dLipL), 1f - Smoothstep(0.012f, 0.034f, dLipR)));
                float softFill = (1f - Smoothstep(0.04f, 0.14f, dCleft)) * Smoothstep(0.12f, 0.25f, v) * (1f - Smoothstep(0.70f, 0.86f, v)) * 0.35f;
                float hoodA = (1f - Smoothstep(-0.01f, 0.02f, dHood)) * 0.45f;

                Color c = Color.Lerp(inner, ink, Mathf.Clamp01(lineA * 1.1f + hoodA * 0.3f));
                c.a = Mathf.Clamp01(Mathf.Max(lineA * 0.90f, Mathf.Max(softFill, hoodA)));
                px[y * size + x] = c;
            }
        }
        return CreateTex(size, size, px);
    }

    static Texture2D BuildDollPenis(int w, int h)
    {
        var px = new Color32[w * h];
        Color ink = new(0.11f, 0.11f, 0.13f, 1f);
        Color fill = new(0.95f, 0.95f, 0.96f, 1f);
        Color glans = new(0.84f, 0.80f, 0.82f, 1f);
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float dShaft = SdSegment(u, v, 0.50f, 0.30f, 0.50f, 0.86f) - 0.19f;
                float dHead = Vector2.Distance(new Vector2(u, v), new Vector2(0.50f, 0.25f)) - 0.21f;
                float d = SmoothMin(dShaft, dHead, 0.04f);
                if (d > 0.055f)
                {
                    px[y * w + x] = new Color32(0, 0, 0, 0);
                    continue;
                }
                float bodyA = 1f - Smoothstep(-0.015f, 0.03f, d);
                float edgeA = 1f - Smoothstep(0f, 0.048f, Mathf.Abs(d));
                // 冠状沟弧线
                float dRidge = SdQuadBezierApprox(u, v, new Vector2(0.32f, 0.36f), new Vector2(0.50f, 0.28f), new Vector2(0.68f, 0.36f));
                float ridgeA = (1f - Smoothstep(0.012f, 0.036f, dRidge)) * bodyA * 0.85f;
                float isGlans = 1f - Smoothstep(0.28f, 0.36f, v);
                Color fc = Color.Lerp(fill, glans, isGlans * 0.85f);
                Color c = Color.Lerp(fc, ink, Mathf.Clamp01(edgeA * 0.96f + ridgeA));
                c.a = Mathf.Clamp01(Mathf.Max(bodyA * 0.95f, edgeA));
                px[y * w + x] = c;
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D BuildDollTestes(int w, int h)
    {
        var px = new Color32[w * h];
        Color ink = new(0.11f, 0.11f, 0.13f, 1f);
        Color fill = new(0.92f, 0.92f, 0.94f, 1f);
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float dL = Vector2.Distance(new Vector2((u - 0.34f) / 0.24f, (v - 0.50f) / 0.34f), Vector2.zero) - 1f;
                float dR = Vector2.Distance(new Vector2((u - 0.66f) / 0.24f, (v - 0.50f) / 0.34f), Vector2.zero) - 1f;
                float d = SmoothMin(dL, dR, 0.25f) * 0.26f;
                if (d > 0.05f)
                {
                    px[y * w + x] = new Color32(0, 0, 0, 0);
                    continue;
                }
                float bodyA = 1f - Smoothstep(-0.01f, 0.03f, d);
                float edgeA = 1f - Smoothstep(0f, 0.045f, Mathf.Abs(d));
                Color c = Color.Lerp(fill, ink, edgeA * 0.92f);
                c.a = Mathf.Clamp01(Mathf.Max(bodyA * 0.92f, edgeA));
                px[y * w + x] = c;
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D BuildDollSwollenBelly(int w, int h)
    {
        var px = new Color32[w * h];
        Color ink = new(0.11f, 0.11f, 0.13f, 1f);
        Color shadow = new(0.76f, 0.78f, 0.82f, 1f);
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float dArc = SdQuadBezierApprox(u, v, new Vector2(0.16f, 0.74f), new Vector2(0.50f, 0.08f), new Vector2(0.84f, 0.74f));
                float taper = Smoothstep(0.12f, 0.36f, u) * (1f - Smoothstep(0.64f, 0.88f, u));
                float lineA = (1f - Smoothstep(0.012f, 0.042f, dArc)) * taper;
                float dOval = Vector2.Distance(new Vector2((u - 0.50f) / 0.34f, (v - 0.52f) / 0.34f), Vector2.zero) - 1f;
                float shA = (1f - Smoothstep(-0.15f, 0.10f, dOval)) * 0.16f;
                Color c = lineA > 0.05f ? Color.Lerp(shadow, ink, Mathf.Clamp01(lineA * 1.15f)) : shadow;
                c.a = Mathf.Clamp01(Mathf.Max(lineA * 0.82f, shA));
                px[y * w + x] = c;
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D BuildDollOrganUterusOvaries(int w, int h)
    {
        var px = new Color32[w * h];
        Color ink = new(0.08f, 0.08f, 0.10f, 1f);
        Color fill = new(0.97f, 0.97f, 0.98f, 1f);
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float dBody = Vector2.Distance(new Vector2((u - 0.50f) / 0.17f, (v - 0.58f) / 0.24f), Vector2.zero) - 1f;
                dBody *= 0.18f;
                float dCanal = SdSegment(u, v, 0.50f, 0.10f, 0.50f, 0.42f) - 0.068f;
                float dTubeL = SdQuadBezierApprox(u, v, new Vector2(0.39f, 0.68f), new Vector2(0.24f, 0.80f), new Vector2(0.15f, 0.58f)) - 0.036f;
                float dTubeR = SdQuadBezierApprox(u, v, new Vector2(0.61f, 0.68f), new Vector2(0.76f, 0.80f), new Vector2(0.85f, 0.58f)) - 0.036f;
                float dOvL = Vector2.Distance(new Vector2((u - 0.15f) / 0.095f, (v - 0.50f) / 0.095f), Vector2.zero) - 1f;
                dOvL *= 0.095f;
                float dOvR = Vector2.Distance(new Vector2((u - 0.85f) / 0.095f, (v - 0.50f) / 0.095f), Vector2.zero) - 1f;
                dOvR *= 0.095f;

                float d = SmoothMin(SmoothMin(dBody, dCanal, 0.05f), SmoothMin(dTubeL, dTubeR, 0.03f), 0.035f);
                d = Mathf.Min(d, Mathf.Min(dOvL, dOvR));
                if (d > 0.045f)
                {
                    px[y * w + x] = new Color32(0, 0, 0, 0);
                    continue;
                }
                float bodyA = 1f - Smoothstep(-0.012f, 0.025f, d);
                float edgeA = 1f - Smoothstep(0f, 0.036f, Mathf.Abs(d));
                Color c = Color.Lerp(fill, ink, edgeA * 0.96f);
                c.a = Mathf.Clamp01(Mathf.Max(bodyA * 0.96f, edgeA));
                px[y * w + x] = c;
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D BuildDollOrganBladder(int w, int h)
    {
        var px = new Color32[w * h];
        Color ink = new(0.08f, 0.08f, 0.10f, 1f);
        Color fill = new(0.97f, 0.97f, 0.98f, 1f);
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float dDome = Vector2.Distance(new Vector2((u - 0.50f) / 0.30f, (v - 0.56f) / 0.28f), Vector2.zero) - 1f;
                dDome *= 0.28f;
                float dNeck = SdSegment(u, v, 0.50f, 0.12f, 0.50f, 0.38f) - 0.085f;
                float d = SmoothMin(dDome, dNeck, 0.06f);
                if (d > 0.055f)
                {
                    px[y * w + x] = new Color32(0, 0, 0, 0);
                    continue;
                }
                float bodyA = 1f - Smoothstep(-0.015f, 0.030f, d);
                float edgeA = 1f - Smoothstep(0f, 0.046f, Mathf.Abs(d));
                Color c = Color.Lerp(fill, ink, edgeA * 0.96f);
                c.a = Mathf.Clamp01(Mathf.Max(bodyA * 0.96f, edgeA));
                px[y * w + x] = c;
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D BuildDollOrganRectum(int w, int h)
    {
        var px = new Color32[w * h];
        Color ink = new(0.08f, 0.08f, 0.10f, 1f);
        Color fill = new(0.97f, 0.97f, 0.98f, 1f);
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float dTube = SdQuadBezierApprox(u, v, new Vector2(0.50f, 0.10f), new Vector2(0.62f, 0.50f), new Vector2(0.46f, 0.88f)) - 0.16f;
                if (dTube > 0.055f)
                {
                    px[y * w + x] = new Color32(0, 0, 0, 0);
                    continue;
                }
                float bodyA = 1f - Smoothstep(-0.015f, 0.030f, dTube);
                float edgeA = 1f - Smoothstep(0f, 0.048f, Mathf.Abs(dTube));
                Color c = Color.Lerp(fill, ink, edgeA * 0.96f);
                c.a = Mathf.Clamp01(Mathf.Max(bodyA * 0.96f, edgeA));
                px[y * w + x] = c;
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D BuildDollOrganTestes(int w, int h)
    {
        var px = new Color32[w * h];
        Color ink = new(0.08f, 0.08f, 0.10f, 1f);
        Color fill = new(0.97f, 0.97f, 0.98f, 1f);
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float dL = Vector2.Distance(new Vector2((u - 0.32f) / 0.20f, (v - 0.44f) / 0.28f), Vector2.zero) - 1f;
                dL *= 0.22f;
                float dR = Vector2.Distance(new Vector2((u - 0.68f) / 0.20f, (v - 0.44f) / 0.28f), Vector2.zero) - 1f;
                dR *= 0.22f;
                float dPros = Vector2.Distance(new Vector2((u - 0.50f) / 0.14f, (v - 0.72f) / 0.16f), Vector2.zero) - 1f;
                dPros *= 0.15f;
                float dCordL = SdSegment(u, v, 0.32f, 0.64f, 0.44f, 0.74f) - 0.032f;
                float dCordR = SdSegment(u, v, 0.68f, 0.64f, 0.56f, 0.74f) - 0.032f;

                float d = Mathf.Min(Mathf.Min(dL, dR), SmoothMin(dPros, Mathf.Min(dCordL, dCordR), 0.03f));
                if (d > 0.05f)
                {
                    px[y * w + x] = new Color32(0, 0, 0, 0);
                    continue;
                }
                float bodyA = 1f - Smoothstep(-0.015f, 0.028f, d);
                float edgeA = 1f - Smoothstep(0f, 0.044f, Mathf.Abs(d));
                Color c = Color.Lerp(fill, ink, edgeA * 0.96f);
                c.a = Mathf.Clamp01(Mathf.Max(bodyA * 0.96f, edgeA));
                px[y * w + x] = c;
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D CreateTiledTex(int w, int h, Color32[] pixels)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Repeat,
            hideFlags = HideFlags.HideAndDontSave
        };
        tex.SetPixels32(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return tex;
    }

    static float PeriodicHash(int ix, int iy, int period, int seed)
    {
        int px = ((ix % period) + period) % period;
        int py = ((iy % period) + period) % period;
        uint n = (uint)(px * 374761393 + py * 668265263 + seed * 1442695041);
        n = (n ^ (n >> 13)) * 1274126177u;
        return ((n ^ (n >> 16)) & 0xFFFFu) / 65535f;
    }

    static float PeriodicValueNoise(float u, float v, int period, int seed)
    {
        float x = u * period;
        float y = v * period;
        int ix = Mathf.FloorToInt(x);
        int iy = Mathf.FloorToInt(y);
        float fx = x - ix;
        float fy = y - iy;
        float sx = fx * fx * (3f - 2f * fx);
        float sy = fy * fy * (3f - 2f * fy);

        float a = PeriodicHash(ix, iy, period, seed);
        float b = PeriodicHash(ix + 1, iy, period, seed);
        float c = PeriodicHash(ix, iy + 1, period, seed);
        float d = PeriodicHash(ix + 1, iy + 1, period, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
    }

    static float PeriodicFbm(float u, float v, int basePeriod, int seed, int octaves = 4)
    {
        float sum = 0f;
        float amp = 0.52f;
        float norm = 0f;
        int p = basePeriod;
        for (int i = 0; i < octaves; i++)
        {
            sum += PeriodicValueNoise(u, v, p, seed + i * 31) * amp;
            norm += amp;
            p *= 2;
            amp *= 0.5f;
        }
        return norm > 0f ? sum / norm : 0f;
    }

    static float PeriodicVoronoiEdge(float u, float v, int cells, int seed)
    {
        float x = u * cells;
        float y = v * cells;
        int ix = Mathf.FloorToInt(x);
        int iy = Mathf.FloorToInt(y);
        float fx = x - ix;
        float fy = y - iy;
        float d1 = 9f;
        float d2 = 9f;
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                float ox = PeriodicHash(ix + dx, iy + dy, cells, seed) * 0.78f + 0.11f;
                float oy = PeriodicHash(ix + dx, iy + dy, cells, seed + 17) * 0.78f + 0.11f;
                float px = dx + ox - fx;
                float py = dy + oy - fy;
                float d = Mathf.Sqrt(px * px + py * py);
                if (d < d1) { d2 = d1; d1 = d; }
                else if (d < d2) { d2 = d; }
            }
        }
        float edge = Mathf.Clamp01(1f - (d2 - d1) * 4.2f);
        return edge * edge;
    }

    /// <summary>256×256 无缝体积感乳汁纹理：丝绸奶油雾纹与柔和珠光暗流。</summary>
    static Texture2D BuildFluidTexMilk(int size)
    {
        var px = new Color32[size * size];
        Color cShadow = new(0.68f, 0.64f, 0.54f, 0.78f);
        Color cMid = new(0.88f, 0.85f, 0.76f, 0.86f);
        Color cSilk = new(0.98f, 0.96f, 0.91f, 0.93f);
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float warpX = PeriodicFbm(u, v, 3, 101, 3) - 0.5f;
                float warpY = PeriodicFbm(u + 0.37f, v + 0.61f, 3, 211, 3) - 0.5f;
                float f = PeriodicFbm(u + warpX * 0.24f, v + warpY * 0.24f, 4, 307, 4);
                float silk = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(f - 0.56f) * 3.2f), 2.2f);
                Color c = Color.Lerp(cShadow, cMid, Smoothstep(0.22f, 0.72f, f));
                c = Color.Lerp(c, cSilk, silk * 0.68f);
                px[y * size + x] = c;
            }
        }
        return CreateTiledTex(size, size, px);
    }

    /// <summary>256×256 无缝体积感尿液纹理：透视感琥珀浅金、FBM 暗流与柔和 Voronoi 焦散。</summary>
    static Texture2D BuildFluidTexUrine(int size)
    {
        var px = new Color32[size * size];
        Color cDeep = new(0.28f, 0.32f, 0.24f, 0.58f);
        Color cSub = new(0.68f, 0.58f, 0.28f, 0.66f);
        Color cCaustic = new(0.92f, 0.86f, 0.56f, 0.82f);
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float wx = (PeriodicFbm(u, v, 3, 401, 3) - 0.5f) * 0.18f;
                float wy = (PeriodicFbm(u + 0.43f, v + 0.19f, 3, 463, 3) - 0.5f) * 0.18f;
                float f = PeriodicFbm(u + wx, v + wy, 4, 521, 4);
                float caus = PeriodicVoronoiEdge(u + wx * 0.8f, v + wy * 0.8f, 5, 577);
                float wispy = caus * 0.48f + Mathf.Pow(Mathf.Clamp01(f), 1.8f) * 0.24f;
                Color c = Color.Lerp(cDeep, cSub, Smoothstep(0.18f, 0.78f, f));
                c = Color.Lerp(c, cCaustic, Mathf.Clamp01(wispy));
                px[y * size + x] = c;
            }
        }
        return CreateTiledTex(size, size, px);
    }

    /// <summary>256×256 无缝体积感精液纹理：半透珍珠白蓝底 + 浓稠拉丝云絮状 FBM 暗纹。</summary>
    static Texture2D BuildFluidTexCum(int size)
    {
        var px = new Color32[size * size];
        Color cVoidTint = new(0.46f, 0.52f, 0.58f, 0.62f);
        Color cCloud = new(0.84f, 0.86f, 0.84f, 0.82f);
        Color cStrand = new(0.98f, 0.99f, 0.97f, 0.95f);
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float wx = (PeriodicFbm(u, v, 3, 613, 3) - 0.5f) * 0.30f;
                float wy = (PeriodicFbm(u + 0.29f, v + 0.73f, 3, 677, 3) - 0.5f) * 0.30f;
                float f = PeriodicFbm(u + wx, v + wy, 3, 733, 4);
                float ridge = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(f - 0.52f) * 3.8f), 2.5f);
                Color c = Color.Lerp(cVoidTint, cCloud, Smoothstep(0.26f, 0.74f, f));
                c = Color.Lerp(c, cStrand, ridge * 0.82f);
                px[y * size + x] = c;
            }
        }
        return CreateTiledTex(size, size, px);
    }

    /// <summary>256×256 无缝体积感潮吹液纹理：晶莹淡粉水雾与细柔水光折射。</summary>
    static Texture2D BuildFluidTexGirlCum(int size)
    {
        var px = new Color32[size * size];
        Color cDeep = new(0.40f, 0.42f, 0.52f, 0.40f);
        Color cMist = new(0.76f, 0.74f, 0.86f, 0.54f);
        Color cSpec = new(0.95f, 0.93f, 0.99f, 0.72f);
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float wx = (PeriodicFbm(u, v, 4, 809, 3) - 0.5f) * 0.20f;
                float wy = (PeriodicFbm(u + 0.51f, v + 0.13f, 4, 853, 3) - 0.5f) * 0.20f;
                float f = PeriodicFbm(u + wx, v + wy, 4, 887, 4);
                float caus = PeriodicVoronoiEdge(u + wx, v + wy, 6, 919);
                Color c = Color.Lerp(cDeep, cMist, Smoothstep(0.22f, 0.78f, f));
                c = Color.Lerp(c, cSpec, Mathf.Clamp01(caus * 0.55f));
                px[y * size + x] = c;
            }
        }
        return CreateTiledTex(size, size, px);
    }

    /// <summary>256×256 无缝体积感经血纹理：深绛半透丝绒与细微凝血暗丝。</summary>
    static Texture2D BuildFluidTexBlood(int size)
    {
        var px = new Color32[size * size];
        Color cClot = new(0.26f, 0.04f, 0.07f, 0.86f);
        Color cMid = new(0.58f, 0.11f, 0.16f, 0.80f);
        Color cVelvet = new(0.82f, 0.24f, 0.28f, 0.86f);
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float wx = (PeriodicFbm(u, v, 3, 947, 3) - 0.5f) * 0.26f;
                float wy = (PeriodicFbm(u + 0.67f, v + 0.23f, 3, 991, 3) - 0.5f) * 0.26f;
                float f = PeriodicFbm(u + wx, v + wy, 4, 1021, 4);
                float sheen = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(f - 0.62f) * 3.5f), 2.4f);
                Color c = Color.Lerp(cClot, cMid, Smoothstep(0.20f, 0.76f, f));
                c = Color.Lerp(c, cVelvet, sheen * 0.55f);
                px[y * size + x] = c;
            }
        }
        return CreateTiledTex(size, size, px);
    }

    /// <summary>256×256 无缝体积感活性乳胶纹理：深曜紫液态金属与高光流带。</summary>
    static Texture2D BuildFluidTexLatex(int size)
    {
        var px = new Color32[size * size];
        Color cDark = new(0.14f, 0.07f, 0.24f, 0.90f);
        Color cMid = new(0.46f, 0.22f, 0.74f, 0.88f);
        Color cChrome = new(0.88f, 0.78f, 0.98f, 0.98f);
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float wx = (PeriodicFbm(u, v, 3, 1069, 3) - 0.5f) * 0.28f;
                float wy = (PeriodicFbm(u + 0.17f, v + 0.83f, 3, 1103, 3) - 0.5f) * 0.28f;
                float f = PeriodicFbm(u + wx, v + wy, 3, 1151, 4);
                float spec = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(f - 0.58f) * 4.4f), 2.6f);
                Color c = Color.Lerp(cDark, cMid, Smoothstep(0.24f, 0.72f, f));
                c = Color.Lerp(c, cChrome, spec * 0.82f);
                px[y * size + x] = c;
            }
        }
        return CreateTiledTex(size, size, px);
    }

    /// <summary>3D 弯月液面高光带（锐利上唇反光 + 柔和椭圆液面透视光泽）。</summary>
    static Texture2D BuildMeniscusSheen(int w, int h)
    {
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h; // 0=底, 1=顶
            float lip = Mathf.Exp(-Mathf.Pow((v - 0.68f) / 0.14f, 2f));
            float plane = Mathf.Exp(-Mathf.Pow((v - 0.42f) / 0.34f, 2f)) * 0.34f;
            float vy = Mathf.Clamp01(lip + plane);
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float vx = 0.72f + 0.28f * Mathf.Sin(u * Mathf.PI);
                px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(vy * vx));
            }
        }
        return CreateTex(w, h, px);
    }

    /// <summary>弯月液面正下方暗阴影过渡（营造液体表面厚度与折射景深）。</summary>
    static Texture2D BuildMeniscusSubShadow(int w, int h)
    {
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h; // 0=底(透明), 1=顶(暗阴影紧贴液面下沿)
            float a = Smoothstep(0.05f, 0.96f, v) * 0.52f;
            for (int x = 0; x < w; x++)
                px[y * w + x] = new Color(6f / 255f, 10f / 255f, 16f / 255f, a);
        }
        return CreateTex(w, h, px);
    }

    /// <summary>腔体内壁环境光遮蔽（AO）：中心透亮，边缘与底部自然压暗，呈现 3D 腔体厚度。</summary>
    static Texture2D BuildCavityInnerAo(int size)
    {
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size; // 0=底部, 1=顶部
            float ny = (v - 0.5f) * 2f;
            float gravityDark = (1f - Smoothstep(0.0f, 0.52f, v)) * 0.36f;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float nx = (u - 0.5f) * 2f;
                float r = Mathf.Sqrt(nx * nx * 0.92f + ny * ny * 0.84f);
                float wallAo = Smoothstep(0.45f, 1.02f, r) * 0.56f;
                float a = Mathf.Clamp01(Mathf.Max(wallAo, gravityDark * 0.85f + wallAo * 0.35f));
                px[y * size + x] = new Color(5f / 255f, 9f / 255f, 15f / 255f, a);
            }
        }
        return CreateTex(size, size, px);
    }

    static Texture2D BuildDeviceAnalPlug(int w, int h)
    {
        var px = new Color32[w * h];
        Color glass = new(0.68f, 0.80f, 0.94f, 0.34f);
        Color rim = new(0.84f, 0.92f, 1.00f, 0.92f);
        Color core = new(0.42f, 0.56f, 0.72f, 0.55f);
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float dBase = SdSegment(u, v, 0.16f, 0.14f, 0.84f, 0.14f) - 0.055f;
                float dNeck = SdSegment(u, v, 0.50f, 0.16f, 0.50f, 0.34f) - 0.085f;
                float radAtV = Mathf.Lerp(0.28f, 0.04f, Smoothstep(0.32f, 0.88f, v));
                float dBulb = Vector2.Distance(new Vector2((u - 0.50f) / Mathf.Max(0.06f, radAtV), (v - 0.56f) / 0.31f), Vector2.zero) - 1f;
                dBulb *= 0.22f;
                float d = SmoothMin(SmoothMin(dBase, dNeck, 0.04f), dBulb, 0.05f);
                if (d > 0.04f) { px[y * w + x] = new Color32(0, 0, 0, 0); continue; }
                float bodyA = 1f - Smoothstep(-0.01f, 0.03f, d);
                float edgeA = 1f - Smoothstep(0f, 0.038f, Mathf.Abs(d));
                float spec = (1f - Smoothstep(0f, 0.08f, Mathf.Abs(u - 0.40f))) * bodyA * 0.42f;
                Color c = Color.Lerp(Color.Lerp(glass, core, Mathf.Clamp01(0.5f - v * 0.4f)), rim, Mathf.Clamp01(edgeA + spec));
                c.a = Mathf.Clamp01(Mathf.Max(bodyA * 0.72f, edgeA * 0.94f));
                px[y * w + x] = c;
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D BuildDeviceVibrator(int w, int h)
    {
        var px = new Color32[w * h];
        Color body = new(0.82f, 0.48f, 0.74f, 0.52f);
        Color rim = new(1.00f, 0.80f, 0.96f, 0.95f);
        Color motor = new(0.92f, 0.96f, 1.00f, 0.75f);
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float dShaft = SdSegment(u, v, 0.50f, 0.14f, 0.50f, 0.82f) - 0.21f;
                float dBase = SdSegment(u, v, 0.24f, 0.12f, 0.76f, 0.12f) - 0.055f;
                float d = SmoothMin(dShaft, dBase, 0.03f);
                if (d > 0.04f) { px[y * w + x] = new Color32(0, 0, 0, 0); continue; }
                float bodyA = 1f - Smoothstep(-0.015f, 0.03f, d);
                float edgeA = 1f - Smoothstep(0f, 0.04f, Mathf.Abs(d));
                float coil = (Mathf.Sin(v * 34f) > 0.65f && v > 0.24f && v < 0.76f && Mathf.Abs(u - 0.5f) < 0.12f) ? 0.55f : 0f;
                float spec = (1f - Smoothstep(0f, 0.09f, Mathf.Abs(u - 0.39f))) * bodyA * 0.40f;
                Color c = Color.Lerp(body, motor, coil);
                c = Color.Lerp(c, rim, Mathf.Clamp01(edgeA + spec));
                c.a = Mathf.Clamp01(Mathf.Max(bodyA * 0.78f, edgeA * 0.95f));
                px[y * w + x] = c;
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D BuildDeviceFoleyBalloon(int size)
    {
        var px = new Color32[size * size];
        Color fill = new(0.28f, 0.88f, 1.00f, 0.34f);
        Color rim = new(0.66f, 0.96f, 1.00f, 0.95f);
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float r = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
                if (r > 0.46f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }
                float innerA = 1f - Smoothstep(0.32f, 0.40f, r);
                float edgeA = 1f - Smoothstep(0f, 0.075f, Mathf.Abs(r - 0.38f));
                float spec = 1f - Smoothstep(0.05f, 0.16f, Vector2.Distance(new Vector2(u, v), new Vector2(0.38f, 0.62f)));
                Color c = Color.Lerp(fill, rim, Mathf.Clamp01(edgeA + spec * 0.55f));
                c.a = Mathf.Clamp01(Mathf.Max(innerA * 0.42f, edgeA * 0.94f));
                px[y * size + x] = c;
            }
        }
        return CreateTex(size, size, px);
    }

    static Texture2D BuildDeviceBreastPumpCup(int size, bool flipX)
    {
        var px = new Color32[size * size];
        Color glass = new(0.64f, 0.88f, 1.00f, 0.24f);
        Color rim = new(0.76f, 0.94f, 1.00f, 0.92f);
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float uRaw = (x + 0.5f) / size;
                float u = flipX ? (1f - uRaw) : uRaw;
                // 左侧喇叭口贴合乳房 → 右侧负压筒 → 底部导流管接口
                float coneHalfH = Mathf.Lerp(0.34f, 0.11f, Smoothstep(0.08f, 0.52f, u));
                float dCone = (u >= 0.08f && u <= 0.52f) ? (Mathf.Abs(v - 0.50f) - coneHalfH) : 1f;
                float dStem = SdSegment(u, v, 0.48f, 0.50f, 0.86f, 0.50f) - 0.11f;
                float dDropTube = SdSegment(u, v, 0.72f, 0.44f, 0.72f, 0.12f) - 0.045f;
                float d = SmoothMin(SmoothMin(dCone, dStem, 0.03f), dDropTube, 0.025f);
                if (d > 0.035f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }
                float bodyA = 1f - Smoothstep(-0.01f, 0.025f, d);
                float edgeA = 1f - Smoothstep(0f, 0.032f, Mathf.Abs(d));
                float flange = (Mathf.Abs(u - 0.10f) < 0.028f && Mathf.Abs(v - 0.50f) < 0.36f) ? 0.9f : 0f;
                Color c = Color.Lerp(glass, rim, Mathf.Clamp01(edgeA * 0.92f + flange));
                c.a = Mathf.Clamp01(Mathf.Max(bodyA * 0.34f, Mathf.Max(edgeA * 0.92f, flange * 0.85f)));
                px[y * size + x] = c;
            }
        }
        return CreateTex(size, size, px);
    }

    static Texture2D BuildDeviceNippleRing(int size)
    {
        var px = new Color32[size * size];
        Color metal = new(0.88f, 0.92f, 0.98f, 0.96f);
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float r = Vector2.Distance(new Vector2(u, v), new Vector2(0.50f, 0.46f));
                float ringA = 1f - Smoothstep(0.055f, 0.105f, Mathf.Abs(r - 0.30f));
                px[y * size + x] = new Color(metal.r, metal.g, metal.b, ringA * metal.a);
            }
        }
        return CreateTex(size, size, px);
    }

    static Texture2D BuildDeviceNursingPad(int w, int h)
    {
        var px = new Color32[w * h];
        Color pad = new(0.95f, 0.95f, 0.92f, 0.72f);
        Color edge = new(0.72f, 0.82f, 0.92f, 0.85f);
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float dArc = SdQuadBezierApprox(u, v, new Vector2(0.32f, 0.14f), new Vector2(0.76f, 0.50f), new Vector2(0.32f, 0.86f)) - 0.14f;
                if (dArc > 0.05f) { px[y * w + x] = new Color32(0, 0, 0, 0); continue; }
                float bodyA = 1f - Smoothstep(-0.02f, 0.04f, dArc);
                float edgeA = 1f - Smoothstep(0f, 0.05f, Mathf.Abs(dArc));
                Color c = Color.Lerp(pad, edge, edgeA * 0.75f);
                c.a = Mathf.Clamp01(Mathf.Max(bodyA * 0.75f, edgeA * 0.88f));
                px[y * w + x] = c;
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D BuildDeviceGenitalPumpCup(int size)
    {
        var px = new Color32[size * size];
        Color glass = new(0.62f, 0.88f, 1.00f, 0.25f);
        Color rim = new(0.78f, 0.95f, 1.00f, 0.92f);
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float dDome = Vector2.Distance(new Vector2((u - 0.50f) / 0.34f, (v - 0.54f) / 0.30f), Vector2.zero) - 1f;
                dDome *= 0.28f;
                float dTube = SdSegment(u, v, 0.50f, 0.28f, 0.50f, 0.08f) - 0.06f;
                float d = SmoothMin(dDome, dTube, 0.03f);
                if (d > 0.04f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }
                float bodyA = 1f - Smoothstep(-0.015f, 0.03f, d);
                float edgeA = 1f - Smoothstep(0f, 0.038f, Mathf.Abs(d));
                Color c = Color.Lerp(glass, rim, edgeA);
                c.a = Mathf.Clamp01(Mathf.Max(bodyA * 0.32f, edgeA * 0.92f));
                px[y * size + x] = c;
            }
        }
        return CreateTex(size, size, px);
    }

    static Texture2D BuildDeviceCumPumpSleeve(int w, int h)
    {
        var px = new Color32[w * h];
        Color glass = new(0.60f, 0.88f, 1.00f, 0.24f);
        Color rim = new(0.80f, 0.96f, 1.00f, 0.94f);
        Color seal = new(0.45f, 0.72f, 0.88f, 0.88f);
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                // 水平负压吸精套筒：右侧硅胶密封圈贴合阴茎根部，左侧同轴导尿管孔，左下方排精口
                float dBody = SdSegment(u, v, 0.20f, 0.54f, 0.84f, 0.54f) - 0.26f;
                float dBaseRing = SdSegment(u, v, 0.84f, 0.26f, 0.84f, 0.82f) - 0.048f;
                float dTipPort = SdSegment(u, v, 0.08f, 0.54f, 0.20f, 0.54f) - 0.075f;
                float dDrain = SdSegment(u, v, 0.28f, 0.30f, 0.28f, 0.10f) - 0.055f;
                float d = SmoothMin(SmoothMin(dBody, dBaseRing, 0.025f), SmoothMin(dTipPort, dDrain, 0.02f), 0.02f);
                if (d > 0.035f) { px[y * w + x] = new Color32(0, 0, 0, 0); continue; }
                float bodyA = 1f - Smoothstep(-0.012f, 0.025f, d);
                float edgeA = 1f - Smoothstep(0f, 0.034f, Mathf.Abs(d));
                float isSeal = dBaseRing < 0.015f ? 0.85f : 0f;
                float spec = (1f - Smoothstep(0f, 0.09f, Mathf.Abs(v - 0.70f))) * bodyA * 0.40f;
                Color c = Color.Lerp(glass, seal, isSeal * 0.75f);
                c = Color.Lerp(c, rim, Mathf.Clamp01(edgeA + spec));
                c.a = Mathf.Clamp01(Mathf.Max(bodyA * 0.34f, Mathf.Max(edgeA * 0.94f, isSeal * 0.85f)));
                px[y * w + x] = c;
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D BuildDeviceVaginaPumpCup(int w, int h)
    {
        var px = new Color32[w * h];
        Color glass = new(0.68f, 0.86f, 1.00f, 0.24f);
        Color rim = new(0.84f, 0.95f, 1.00f, 0.94f);
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                // 贴合外阴的半透明椭圆负压罩（上方保留前缘导尿管避让口，下方后侧抽吸导流管）
                float dCup = Vector2.Distance(new Vector2((u - 0.52f) / 0.34f, (v - 0.62f) / 0.26f), Vector2.zero) - 1f;
                dCup *= 0.24f;
                float dFlange = SdSegment(u, v, 0.20f, 0.80f, 0.84f, 0.80f) - 0.040f;
                float dStem = SdSegment(u, v, 0.56f, 0.40f, 0.62f, 0.12f) - 0.060f;
                float d = SmoothMin(SmoothMin(dCup, dFlange, 0.03f), dStem, 0.025f);
                if (d > 0.038f) { px[y * w + x] = new Color32(0, 0, 0, 0); continue; }
                float bodyA = 1f - Smoothstep(-0.012f, 0.026f, d);
                float edgeA = 1f - Smoothstep(0f, 0.034f, Mathf.Abs(d));
                Color c = Color.Lerp(glass, rim, edgeA);
                c.a = Mathf.Clamp01(Mathf.Max(bodyA * 0.34f, edgeA * 0.94f));
                px[y * w + x] = c;
            }
        }
        return CreateTex(w, h, px);
    }

    static Texture2D BuildRippleRing(int size)
    {
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float r = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
                float a = 1f - Smoothstep(0.03f, 0.09f, Mathf.Abs(r - 0.38f));
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        return CreateTex(size, size, px);
    }

    static Texture2D BuildDetailIUD(int size)
    {
        var px = new Color32[size * size];
        Color stemCol = new(0.84f, 0.90f, 0.96f, 0.95f);
        Color copperCol = new(0.88f, 0.54f, 0.28f, 0.98f);
        Color stringCol = new(0.75f, 0.88f, 1.00f, 0.65f);
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float dTop = SdSegment(u, v, 0.20f, 0.78f, 0.80f, 0.78f) - 0.055f;
                float dStem = SdSegment(u, v, 0.50f, 0.28f, 0.50f, 0.78f) - 0.048f;
                float dString = SdSegment(u, v, 0.50f, 0.08f, 0.50f, 0.28f) - 0.018f;
                float dBallL = Vector2.Distance(new Vector2(u, v), new Vector2(0.20f, 0.78f)) - 0.068f;
                float dBallR = Vector2.Distance(new Vector2(u, v), new Vector2(0.80f, 0.78f)) - 0.068f;
                float dBody = Mathf.Min(Mathf.Min(dTop, dStem), Mathf.Min(dBallL, dBallR));

                if (dBody <= 0.03f)
                {
                    float a = 1f - Smoothstep(-0.01f, 0.03f, dBody);
                    bool coilBand = dStem < 0.015f && v > 0.36f && v < 0.68f && (Mathf.FloorToInt(v * 28f) % 2 == 0);
                    Color c = coilBand ? copperCol : stemCol;
                    c.a *= a;
                    px[y * size + x] = c;
                }
                else if (dString <= 0.02f)
                {
                    float a = 1f - Smoothstep(-0.008f, 0.02f, dString);
                    Color c = stringCol;
                    c.a *= a;
                    px[y * size + x] = c;
                }
                else
                {
                    px[y * size + x] = new Color32(0, 0, 0, 0);
                }
            }
        }
        return CreateTex(size, size, px);
    }

    static Texture2D BuildDetailOvum(int size)
    {
        var px = new Color32[size * size];
        Color haloCol = new(1.00f, 0.90f, 0.55f, 0.50f);
        Color bodyCol = new(1.00f, 0.96f, 0.76f, 0.88f);
        Color nucleusCol = new(1.00f, 0.82f, 0.34f, 0.98f);
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float r = Vector2.Distance(new Vector2(u, v), new Vector2(0.50f, 0.50f));
                float rNuc = Vector2.Distance(new Vector2(u, v), new Vector2(0.46f, 0.54f));
                if (r > 0.48f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }
                float haloA = 1f - Smoothstep(0.26f, 0.48f, r);
                float bodyA = 1f - Smoothstep(0.24f, 0.32f, r);
                float nucA = 1f - Smoothstep(0.08f, 0.14f, rNuc);
                Color c = Color.Lerp(haloCol, bodyCol, bodyA);
                c = Color.Lerp(c, nucleusCol, nucA);
                c.a = Mathf.Clamp01(Mathf.Max(haloA * 0.45f, Mathf.Max(bodyA * 0.88f, nucA)));
                px[y * size + x] = c;
            }
        }
        return CreateTex(size, size, px);
    }

    static Texture2D BuildDetailEgg(int size)
    {
        var px = new Color32[size * size];
        Color shellCol = new(0.84f, 0.95f, 0.62f, 0.92f);
        Color coreCol = new(0.54f, 0.80f, 0.36f, 0.86f);
        Color hiCol = new(1.00f, 1.00f, 0.90f, 0.92f);
        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float rx = (u - 0.50f) / 0.30f;
                float ry = (v - 0.50f) / 0.40f;
                float r = Mathf.Sqrt(rx * rx + ry * ry);
                if (r > 1.08f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }
                float bodyA = 1f - Smoothstep(0.88f, 1.05f, r);
                float rimA = 1f - Smoothstep(0.0f, 0.22f, Mathf.Abs(r - 0.92f));
                float rHi = Vector2.Distance(new Vector2(u, v), new Vector2(0.40f, 0.64f));
                float hiA = (1f - Smoothstep(0.03f, 0.14f, rHi)) * 0.7f;
                Color c = Color.Lerp(coreCol, shellCol, Mathf.Clamp01(r * 0.75f + rimA * 0.5f));
                c = Color.Lerp(c, hiCol, hiA);
                c.a = Mathf.Clamp01(Mathf.Max(bodyA * 0.86f, rimA * 0.94f));
                px[y * size + x] = c;
            }
        }
        return CreateTex(size, size, px);
    }
}

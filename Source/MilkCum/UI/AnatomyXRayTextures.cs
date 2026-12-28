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
    static Texture2D _realMamBionicL, _realMamBionicR;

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

    // 月经系统全功能医学图谱资产（0 软桥复用）
    static readonly Texture2D[] _menstOvary = new Texture2D[3];
    static Texture2D _menstEggOvum;
    static readonly Texture2D[] _menstEggFertilizing = new Texture2D[3];
    static readonly Texture2D[] _menstEggFertilized = new Texture2D[3];
    static Texture2D _menstEggImplanted;
    static Texture2D _menstWombBleedingOverlay;
    static readonly Texture2D[] _menstInsectEgged = new Texture2D[4];

    // 多胎 / 临产 / 非人胚胎医学图谱资产
    static Texture2D _fetusTwinsEarly, _fetusTwinsMid, _fetusTwinsLate;
    static Texture2D _fetusLaborEngaged;
    static Texture2D _fetusCanine, _fetusFeline, _fetusBovine, _fetusInsect, _fetusMechanoid, _fetusSlime;

    public static Texture2D RealMammaryBionicL { get { EnsureRealTextures(); return _realMamBionicL; } }
    public static Texture2D RealMammaryBionicR { get { EnsureRealTextures(); return _realMamBionicR; } }
    public static Texture2D GetMenstOvary(int stage) { EnsureRealTextures(); return (stage >= 0 && stage < _menstOvary.Length) ? _menstOvary[stage] : null; }
    public static Texture2D MenstEggOvum { get { EnsureRealTextures(); return _menstEggOvum; } }
    public static Texture2D GetMenstEggFertilizing(int frame) { EnsureRealTextures(); return (frame >= 0 && frame < _menstEggFertilizing.Length) ? _menstEggFertilizing[frame] : null; }
    public static Texture2D GetMenstEggFertilized(int stage) { EnsureRealTextures(); return (stage >= 0 && stage < _menstEggFertilized.Length) ? _menstEggFertilized[stage] : null; }
    public static Texture2D MenstEggImplanted { get { EnsureRealTextures(); return _menstEggImplanted; } }
    public static Texture2D MenstWombBleedingOverlay { get { EnsureRealTextures(); return _menstWombBleedingOverlay; } }
    public static Texture2D GetMenstInsectEgged(int stage) { EnsureRealTextures(); return (stage >= 0 && stage < _menstInsectEgged.Length) ? _menstInsectEgged[stage] : null; }
    public static Texture2D FetusTwinsEarly { get { EnsureRealTextures(); return _fetusTwinsEarly; } }
    public static Texture2D FetusTwinsMid { get { EnsureRealTextures(); return _fetusTwinsMid; } }
    public static Texture2D FetusTwinsLate { get { EnsureRealTextures(); return _fetusTwinsLate; } }
    public static Texture2D FetusLaborEngaged { get { EnsureRealTextures(); return _fetusLaborEngaged; } }
    public static Texture2D FetusCanine { get { EnsureRealTextures(); return _fetusCanine; } }
    public static Texture2D FetusFeline { get { EnsureRealTextures(); return _fetusFeline; } }
    public static Texture2D FetusBovine { get { EnsureRealTextures(); return _fetusBovine; } }
    public static Texture2D FetusInsect { get { EnsureRealTextures(); return _fetusInsect; } }
    public static Texture2D FetusMechanoid { get { EnsureRealTextures(); return _fetusMechanoid; } }
    public static Texture2D FetusSlime { get { EnsureRealTextures(); return _fetusSlime; } }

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

        _realMamBionicL = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Mammary_Bionic_Cutout_L", reportFailure: false);
        _realMamBionicR = ContentFinder<Texture2D>.Get("UI/XRay/XRay_Mammary_Bionic_Cutout_R", reportFailure: false);

        for (int i = 0; i < 3; i++)
        {
            _menstOvary[i] = ContentFinder<Texture2D>.Get($"UI/XRay/Menstruation/Ovary_{i:00}", reportFailure: false);
            _menstEggFertilizing[i] = ContentFinder<Texture2D>.Get($"UI/XRay/Menstruation/Egg_Fertilizing_{i:00}", reportFailure: false);
            _menstEggFertilized[i] = ContentFinder<Texture2D>.Get($"UI/XRay/Menstruation/Egg_Fertilized_{i:00}", reportFailure: false);
        }
        _menstEggOvum = ContentFinder<Texture2D>.Get("UI/XRay/Menstruation/Egg_Ovum", reportFailure: false);
        _menstEggImplanted = ContentFinder<Texture2D>.Get("UI/XRay/Menstruation/Egg_Implanted", reportFailure: false);
        _menstWombBleedingOverlay = ContentFinder<Texture2D>.Get("UI/XRay/Menstruation/Womb_Bleeding_Overlay", reportFailure: false);
        for (int i = 0; i < 4; i++)
            _menstInsectEgged[i] = ContentFinder<Texture2D>.Get($"UI/XRay/Menstruation/Insect_Egged_{i:00}", reportFailure: false);

        _fetusTwinsEarly = ContentFinder<Texture2D>.Get("UI/XRay/Fetus/Fetus_Twins_Early", reportFailure: false);
        _fetusTwinsMid = ContentFinder<Texture2D>.Get("UI/XRay/Fetus/Fetus_Twins_Mid", reportFailure: false);
        _fetusTwinsLate = ContentFinder<Texture2D>.Get("UI/XRay/Fetus/Fetus_Twins_Late", reportFailure: false);
        _fetusLaborEngaged = ContentFinder<Texture2D>.Get("UI/XRay/Fetus/Fetus_Labor_Engaged", reportFailure: false);
        _fetusCanine = ContentFinder<Texture2D>.Get("UI/XRay/Fetus/Fetus_Canine", reportFailure: false);
        _fetusFeline = ContentFinder<Texture2D>.Get("UI/XRay/Fetus/Fetus_Feline", reportFailure: false);
        _fetusBovine = ContentFinder<Texture2D>.Get("UI/XRay/Fetus/Fetus_Bovine", reportFailure: false);
        _fetusInsect = ContentFinder<Texture2D>.Get("UI/XRay/Fetus/Fetus_Insect", reportFailure: false);
        _fetusMechanoid = ContentFinder<Texture2D>.Get("UI/XRay/Fetus/Fetus_Mechanoid", reportFailure: false);
        _fetusSlime = ContentFinder<Texture2D>.Get("UI/XRay/Fetus/Fetus_Slime", reportFailure: false);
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
    public static Texture2D ClampRing { get; private set; }
    public static Texture2D TaijiMedallion { get; private set; }
    public static Texture2D FetusEarly { get; private set; }
    public static Texture2D FetusMid { get; private set; }
    public static Texture2D FetusLate { get; private set; }
    public static Texture2D PenetrationShaft { get; private set; }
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
    public static Texture2D DeviceVibrator { get; private set; }
    public static Texture2D DeviceFoleyBalloon { get; private set; }
    public static Texture2D DeviceBreastPumpCupL { get; private set; }
    public static Texture2D DeviceBreastPumpCupR { get; private set; }
    public static Texture2D DeviceNippleRing { get; private set; }
    public static Texture2D DeviceNursingPad { get; private set; }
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
        FetusEarly = BuildFetusSprite(64, stage: 0);
        FetusMid = BuildFetusSprite(96, stage: 1);
        FetusLate = BuildFetusSprite(128, stage: 2);
        PenetrationShaft = BuildPenetrationShaft(48, 128);
        FluidTexMilk = BuildFluidTexMilk(256);
        FluidTexUrine = BuildFluidTexUrine(256);
        FluidTexCum = BuildFluidTexCum(256);
        FluidTexGirlCum = BuildFluidTexGirlCum(256);
        FluidTexBlood = BuildFluidTexBlood(256);
        FluidTexLatex = BuildFluidTexLatex(256);
        MeniscusSheen = BuildMeniscusSheen(128, 32);
        MeniscusSubShadow = BuildMeniscusSubShadow(128, 24);
        CavityInnerAo = BuildCavityInnerAo(128);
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

        // Overlays 仅加载真实 PNG（无程序画兜底；缺图保持 null）
        DeviceAnalPlug = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_AnalPlug", reportFailure: false);
        DeviceVaginalPlug = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_VaginalPlug", reportFailure: false);
        DeviceVibrator = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_Vibrator", reportFailure: false);
        DeviceFoleyBalloon = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_FoleyBalloon", reportFailure: false);
        DeviceBreastPumpCupL = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_BreastPump_L", reportFailure: false);
        DeviceBreastPumpCupR = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_BreastPump_R", reportFailure: false);
        DeviceNippleRing = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_NippleRing", reportFailure: false);
        DeviceNursingPad = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_NursingPad", reportFailure: false);
        DeviceCumPumpSleeve = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_CumPump_Sleeve", reportFailure: false);
        DeviceVaginaPumpCup = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_VaginaPump_Cup", reportFailure: false);
        ClampRing = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_VasectomyClamp", reportFailure: false);
        DetailHymen = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_Hymen", reportFailure: false);
        DetailParasite = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_Parasite", reportFailure: false);
        DetailCondomBulb = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_CondomBulb", reportFailure: false);
        DetailNippleScar = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/Overlay_NippleScar", reportFailure: false);
        TaijiMedallion = ContentFinder<Texture2D>.Get("UI/XRay/Overlays/UI_TaijiMedallion", reportFailure: false);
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
}

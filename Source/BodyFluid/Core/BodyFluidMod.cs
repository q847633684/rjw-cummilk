using UnityEngine;
using Verse;
using RimWorld;
using HarmonyLib;
using System.Reflection;
using BodyFluid.Data;
using BodyFluid.Lactation;
using BodyFluid.Fluids;
using BodyFluid.Latex;
using BodyFluid.Bond;
using BodyFluid.Gear;

namespace BodyFluid.Core;
public class BodyFluidMod : Mod
{
    internal static BodyFluidSettings Settings;
    public static Harmony Harmony;
    public static ModContentPack bodyFluidMod;
    public BodyFluidMod(ModContentPack content)
        : base(content)
    {
        bodyFluidMod = content;
        Harmony = new Harmony("tiantian.rimworld.mod.bodyfluids");
        // 尽早伪装旧 packageId，供其它 mod 的 StaticConstructorOnStartup / IsActive 检测
        Patch_PackageIdAlias.ApplyEarly(Harmony);
        try
        {
            Settings = base.GetSettings<BodyFluidSettings>();
        }
        catch (System.InvalidCastException)
        {
            Verse.Log.Warning("[BodyFluid] Saved settings type was invalid or from an older version, using defaults.");
            Settings = new BodyFluidSettings();
            // 让基类也使用当前实例，以便保存时写入正确对象
            try
            {
                var field = typeof(Mod).GetField("settings", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                field?.SetValue(this, Settings);
            }
            catch { /* 忽略反射失败 */ }
        }
    }

    public override void DoSettingsWindowContents(Rect inRect)
    {
        if (Settings == null) return;
        try
        {
            Settings.DoWindowContents(inRect);
        }
        catch (System.Exception ex)
        {
            Verse.Log.Error($"[BodyFluid] Settings error: {ex}");
            Widgets.Label(inRect, "BodyFluid.ModName.SettingsLoadError".Translate("BodyFluid.ModName".Translate(), "BodyFluid.SettingsLoadError".Translate()));
        }
    }
    public override void WriteSettings()
    {
        Settings?.CommitUiBuffers();
        Settings?.RefreshAciPreceptsIfVisible();
        // Update 内部已保护 PawnsFinder.AllMaps；主菜单也要刷 CompProperties / TriggerSettingsChanged
        try
        {
            Settings?.UpdateBodyFluidSettings();
        }
        catch (System.Exception ex)
        {
            Log.Warning($"[BodyFluid] UpdateBodyFluidSettings on WriteSettings: {ex.Message}");
        }
        BodyFluidSettings.ForgetSettingsEditBaseline();
        base.WriteSettings();
    }

    public override string SettingsCategory()
    {
        string name = "BodyFluid.ModName".Translate();
        if (string.IsNullOrEmpty(name) || name == "BodyFluid.ModName")
            name = "Body Fluids";
        return name;
    }

}

using UnityEngine;
using Verse;
using RimWorld;
using HarmonyLib;
using System.Reflection;
using MilkCum.Milk.HarmonyPatches;

namespace MilkCum.Core;
public class MilkCumMod : Mod
{
    internal static MilkCumSettings Settings;
    public static Harmony Harmony;
    public static ModContentPack milkCumMod;
    public MilkCumMod(ModContentPack content)
        : base(content)
    {
        milkCumMod = content;
        Harmony = new Harmony("com.akaster.rimworld.mod.milkcum");
        // 尽早伪装旧 packageId，供其它 mod 的 StaticConstructorOnStartup / IsActive 检测
        PackageIdAliasPatch.ApplyEarly(Harmony);
        try
        {
            Settings = base.GetSettings<MilkCumSettings>();
        }
        catch (System.InvalidCastException)
        {
            Verse.Log.Warning("[MilkCum] Saved settings type was invalid or from an older version, using defaults.");
            Settings = new MilkCumSettings();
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
            Verse.Log.Error($"[MilkCum] Settings error: {ex}");
            Widgets.Label(inRect, "MilkCum.ModName.SettingsLoadError".Translate("MilkCum.ModName".Translate(), "MilkCum.SettingsLoadError".Translate()));
        }
    }
    public override void WriteSettings()
    {
        Settings?.CommitUiBuffers();
        Settings?.RefreshAciPreceptsIfVisible();
        // Update 内部已保护 PawnsFinder.AllMaps；主菜单也要刷 CompProperties / TriggerSettingsChanged
        try
        {
            Settings?.UpdateMilkCumSettings();
        }
        catch (System.Exception ex)
        {
            Log.Warning($"[MilkCum] UpdateMilkCumSettings on WriteSettings: {ex.Message}");
        }
        MilkCumSettings.ForgetSettingsEditBaseline();
        base.WriteSettings();
    }

    public override string SettingsCategory()
    {
        string name = "MilkCum.ModName".Translate();
        if (string.IsNullOrEmpty(name) || name == "MilkCum.ModName")
            name = "MilkCum";
        return name;
    }

}

using UnityEngine;
using Verse;
using RimWorld;
using HarmonyLib;
using System.Reflection;
using MilkCum.Milk.HarmonyPatches;

namespace MilkCum.Core;
public class EqualMilkingMod : Mod
{
    internal static EqualMilkingSettings Settings;
    public static Harmony Harmony;
    public static ModContentPack equalMilkingMod;
    public EqualMilkingMod(ModContentPack content)
        : base(content)
    {
        equalMilkingMod = content;
        Harmony = new Harmony("com.akaster.rimworld.mod.milkcum");
        // 尽早伪装旧 packageId，供其它 mod 的 StaticConstructorOnStartup / IsActive 检测
        PackageIdAliasPatch.ApplyEarly(Harmony);
        try
        {
            Settings = base.GetSettings<EqualMilkingSettings>();
        }
        catch (System.InvalidCastException)
        {
            Verse.Log.Warning("[Equal Milking] Saved settings type was invalid or from an older version, using defaults.");
            Settings = new EqualMilkingSettings();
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
            Verse.Log.Error($"[Equal Milking] Settings error: {ex}");
            Widgets.Label(inRect, "Equal_Milking".Translate() + ": " + "EM.SettingsLoadError".Translate());
        }
    }
    public override void WriteSettings()
    {
        Settings?.CommitUiBuffers();
        // Update 内部已保护 PawnsFinder.AllMaps；主菜单也要刷 CompProperties / TriggerSettingsChanged
        try
        {
            Settings?.UpdateEqualMilkingSettings();
        }
        catch (System.Exception ex)
        {
            Log.Warning($"[MilkCum] UpdateEqualMilkingSettings on WriteSettings: {ex.Message}");
        }
        EqualMilkingSettings.ForgetSettingsEditBaseline();
        base.WriteSettings();
    }

    public override string SettingsCategory()
    {
        // 与 About.xml / EM.ModName 一致，避免 lang 里旧「平等产奶」覆盖设置列表名
        string name = "EM.ModName".Translate();
        if (string.IsNullOrEmpty(name) || name == "EM.ModName")
            name = "Equal_Milking".Translate();
        return name;
    }

}

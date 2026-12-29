using System;
using System.Collections.Generic;
using BodyFluid.ACI.Core.Mod;
using BodyFluid.ACI.Core.Utilities;
using RimWorld;
using Verse;

namespace BodyFluid.ACI.Systems.Ideology;

public static class PreceptVisibilityManager
{
    private static readonly string[] KinSeekingPrecepts = new string[4] { "ACI_Kin_Seeking_Rare", "ACI_Kin_Seeking_Uncommon", "ACI_Kin_Seeking_Common", "ACI_Kin_Seeking_Favored" };

    private static readonly string[] KinshipPreferencePrecepts = new string[5] { "ACI_Kinship_Preference_Open", "ACI_Kinship_Preference_Close", "ACI_Kinship_Preference_Distant", "ACI_Kinship_Preference_Equal", "ACI_Kinship_Preference_Generational" };

    private static readonly string[] AllModPrecepts;

    private static bool _hasInitialized;

    public static void Refresh()
    {
        if (!_hasInitialized)
        {
            _hasInitialized = true;
            return;
        }
        ACIModSettings aCIModSettings = ACIMod.Settings;
        if (aCIModSettings == null)
        {
            return;
        }
        try
        {
            if (!aCIModSettings.enableInbredGene && !aCIModSettings.enableStrongBloodGene)
            {
                HideAllModPrecepts();
                return;
            }
            UpdatePrecepts(KinSeekingPrecepts, ModsConfig.IdeologyActive && (aCIModSettings.enableInbredGene || aCIModSettings.enableStrongBloodGene));
            UpdatePrecepts(KinshipPreferencePrecepts, ModsConfig.IdeologyActive && (aCIModSettings.enableInbredGene || aCIModSettings.enableStrongBloodGene));
        }
        catch (Exception ex)
        {
            LogUtility.LogException("Error in PreceptVisibilityManager.Refresh: ", ex);
        }
    }

    private static void HideAllModPrecepts()
    {
        UpdatePrecepts(AllModPrecepts, visible: false);
    }

    private static void UpdatePrecepts(IEnumerable<string> preceptNames, bool visible)
    {
        foreach (string preceptName in preceptNames)
        {
            PreceptDef preceptDef = DefUtility.GetPreceptDef(preceptName);
            if (preceptDef != null)
            {
                preceptDef.generated = visible;
                preceptDef.visible = visible;
            }
        }
    }

    public static void Initialize()
    {
        if (!_hasInitialized)
        {
            _hasInitialized = true;
            Refresh();
        }
    }

    static PreceptVisibilityManager()
    {
        string[] kinSeekingPrecepts = KinSeekingPrecepts;
        string[] kinshipPreferencePrecepts = KinshipPreferencePrecepts;
        int num = 0;
        string[] array = new string[kinSeekingPrecepts.Length + kinshipPreferencePrecepts.Length];
        string[] array2 = kinSeekingPrecepts;
        foreach (string text in array2)
        {
            array[num] = text;
            num++;
        }
        array2 = kinshipPreferencePrecepts;
        foreach (string text in array2)
        {
            array[num] = text;
            num++;
        }
        AllModPrecepts = array;
    }
}

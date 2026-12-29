using Verse;

namespace BodyFluid.ACI.Patches.Harmony;

public class ModCompatibilityDetector
{
    private static bool? _psychologyActive;

    private static bool? _rationalRomanceActive;

    private static bool? _romanceExpandedActive;

    private static bool? _conservativeMode;

    public bool IsPsychologyActive
    {
        get
        {
            bool valueOrDefault = _psychologyActive == true;
            if (!_psychologyActive.HasValue)
            {
                valueOrDefault = ModsConfig.IsActive("psychology.team.psychology");
                _psychologyActive = valueOrDefault;
            }
            return _psychologyActive.Value;
        }
    }

    public bool IsRationalRomanceActive
    {
        get
        {
            bool valueOrDefault = _rationalRomanceActive == true;
            if (!_rationalRomanceActive.HasValue)
            {
                valueOrDefault = ModsConfig.IsActive("dubwise.dubsbadromanticthoughts") || ModsConfig.IsActive("rationale.rationalromance");
                _rationalRomanceActive = valueOrDefault;
            }
            return _rationalRomanceActive.Value;
        }
    }

    public bool IsRomanceExpandedActive
    {
        get
        {
            bool valueOrDefault = _romanceExpandedActive == true;
            if (!_romanceExpandedActive.HasValue)
            {
                valueOrDefault = ModsConfig.IsActive("vanillaexpanded.romance");
                _romanceExpandedActive = valueOrDefault;
            }
            return _romanceExpandedActive.Value;
        }
    }

    public bool IsConservativeModeActive()
    {
        if (_conservativeMode.HasValue)
        {
            return _conservativeMode.Value;
        }
        _conservativeMode = IsPsychologyActive || IsRationalRomanceActive || IsRomanceExpandedActive;
        return _conservativeMode.Value;
    }
}

using System;

namespace BodyFluid.ACI.Core.Utilities;

/// <summary>血统世代纯计算。非血亲父母为 0；血亲为 clamp(max(母, 父) + 1, 1, 3)。</summary>
public static class BloodlineGenerationMath
{
    public static int NextGeneration(bool parentsRelatedByBlood, int motherGeneration, int fatherGeneration)
    {
        if (!parentsRelatedByBlood) return 0;
        int next = Math.Max(motherGeneration, fatherGeneration) + 1;
        if (next < 1) return 1;
        if (next > 3) return 3;
        return next;
    }
}

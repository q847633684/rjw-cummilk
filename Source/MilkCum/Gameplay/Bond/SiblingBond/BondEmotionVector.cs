using UnityEngine;
using Verse;

namespace MilkCum.Milk.SiblingBond;

public sealed class BondEmotionVector : IExposable
{
    public float trust;
    public float attachment;
    public float resentment;

    public const float Max = 100f;

    public void ExposeData()
    {
        Scribe_Values.Look(ref trust, "trust", 40f);
        Scribe_Values.Look(ref attachment, "attachment", 40f);
        Scribe_Values.Look(ref resentment, "resentment", 0f);
    }

    public void Nudge(float dTrust, float dAttach, float dResent)
    {
        trust = Clamp(trust + dTrust);
        attachment = Clamp(attachment + dAttach);
        resentment = Clamp(resentment + dResent);
    }

    public void DecaySlowly()
    {
        resentment = Mathf.MoveTowards(resentment, 0f, 0.15f);
        trust = Mathf.MoveTowards(trust, 50f, 0.08f);
    }

    static float Clamp(float v) => Mathf.Clamp(v, 0f, Max);
}
using System;
using Verse;

namespace KCDsPiercings
{
    [Flags]
    public enum NipplePierceSide
    {
        None = 0,
        Left = 1,
        Right = 2,
        Both = Left | Right,
    }

    public class PiercingNippleSideExtension : DefModExtension
    {
        public NipplePierceSide side = NipplePierceSide.Both;
    }
}
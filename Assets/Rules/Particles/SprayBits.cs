using System;

namespace Overdue.Particles
{
    /// <summary>What a spray does and looks like beside its numbers. Bits that are not here say nothing.</summary>
    [Flags]
    internal enum SprayBits : uint
    {
        None = 0,

        /// <summary>Its particles get larger as their alpha gets less.</summary>
        GrowsAsItFades = 0x4,

        /// <summary>A strip along the way that a particle has come.</summary>
        IsStrip = 0x10,

        /// <summary>It only makes brighter what is behind it.</summary>
        Adds = 0x20,

        /// <summary>The first colour goes over to the second.</summary>
        ChangesColor = 0x40,

        /// <summary>Its particles grow evenly from nothing.</summary>
        Grows = 0x100,

        /// <summary>Its particles get smaller as their alpha gets less.</summary>
        Shrinks = 0x200,

        /// <summary>Each picture is turned by some quarters.</summary>
        HasQuarters = 0x400,

        /// <summary>All squares turn alike.</summary>
        Rolls = 0x800,

        /// <summary>More and more is it pulled down.</summary>
        Sinks = 0x1000,

        Rises = 0x2000,

        /// <summary>Its patches have all their alpha to the end.</summary>
        IsOpaque = 0x4000,

        /// <summary>It flies as fast all the time, instead of faster and faster.</summary>
        GoesEvenly = 0x10000,

        /// <summary>Its way goes by chance only along Z.</summary>
        IsSureAcross = 0x100000,

        /// <summary>It loses its alpha ten times as fast, by what chance has left of the loss.</summary>
        FadesFast = 0x800000,

        /// <summary>Its way goes by chance only along X and Y. It also lies flat, if no other shape counts.</summary>
        IsSureUpAndFlat = 0x2000000,

        /// <summary>It goes ten times as far.</summary>
        IsFast = 0x4000000,

        /// <summary>It flies all ways by chance.</summary>
        Scatters = 0x8000000,

        /// <summary>
        /// With <see cref="Scatters"/> all comes out at once. Without it, what falls is gone at the bottom of its box.
        /// </summary>
        BurstsOrEndsBelow = 0x10000000,
    }
}

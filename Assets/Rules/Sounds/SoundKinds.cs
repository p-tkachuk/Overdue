using System;
using Overdue.Showing;

namespace Overdue.Sounds
{
    /// <summary>Which of the player's volumes a sound goes by when who asks does not say it.</summary>
    internal static class SoundKinds
    {
        // What stands in a name, and the kind it says. The first that fits counts.
        private static readonly (string Part, SoundKind Kind)[] PARTS =
        {
            ("music/", SoundKind.Full),
            ("dialog/", SoundKind.Voice),
            (".mp3", SoundKind.Full),
            ("cine/", SoundKind.Ambient),
        };

        public static SoundKind Of(in SoundCue cue)
        {
            if (cue.Kind != null)
            {
                return cue.Kind.Value;
            }

            if (cue.Source != null || cue.Place != null)
            {
                return SoundKind.Ambient;
            }

            string name = cue.Name.Replace('\\', '/');
            foreach ((string part, SoundKind kind) in PARTS)
            {
                if (name.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return kind;
                }
            }

            return SoundKind.Interface;
        }
    }
}

using System;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Sounds
{
    /// <summary>What the player has chosen: how loud each kind of sound is, and whether steps are heard.</summary>
    internal sealed class Volumes
    {
        private const string MASTER = "msound_mastervolume";
        private const string STEPS = "cl_footsteps";
        private const string FIRST_VOLUME = "0.5";
        private const string NO_STEPS = "0";

        // The kinds that have a variable of their own.
        private static readonly (SoundKind Kind, string Name)[] VARIABLES =
        {
            (SoundKind.Ambient, "msound_ambientvolume"),
            (SoundKind.Interface, "msound_interfacevolume"),
            (SoundKind.Voice, "msound_dialogvolume"),
            (SoundKind.Music, "msound_musicvolume"),
        };

        private readonly ISettings settings;
        private readonly float[] volumes = new float[Enum.GetValues(typeof(SoundKind)).Length];

        // The count of changes for which the numbers here are right; null at first.
        private int? readAt;

        public Volumes(ISettings settings)
        {
            this.settings = settings;
            settings.Add(MASTER, FIRST_VOLUME);
            settings.Add(STEPS, NO_STEPS);
            foreach ((SoundKind _, string name) in VARIABLES)
            {
                settings.Add(name, FIRST_VOLUME);
            }
        }

        public bool HasSteps { get; private set; }

        /// <summary>How loud a kind is, with the volume for everything in it.</summary>
        public float Of(SoundKind kind) => volumes[(int)kind];

        /// <summary>Looks at the variables, if one has changed.</summary>
        public void Frame()
        {
            if (readAt == settings.Changes)
            {
                return;
            }

            readAt = settings.Changes;
            HasSteps = settings.Number(STEPS) != 0f;
            Array.Fill(volumes, Shares.Of(settings.Number(MASTER)));
            foreach ((SoundKind kind, string name) in VARIABLES)
            {
                volumes[(int)kind] *= Shares.Of(settings.Number(name));
            }
        }
    }
}

using System.Collections.Generic;
using Overdue.Files;
using Overdue.Levels;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Sounds
{
    /// <summary>The voices that are heard now, with the mouths that move to them.</summary>
    public sealed class VoiceSystem : IVoices
    {
        // The variable of who wants to read only, and what it is then.
        private const string ONLY_READS = "subtitles";
        private const float YES = 1f;
        private const string NO = "0";

        private readonly ISounds sounds;
        private readonly IFaces faces;
        private readonly ISettings settings;
        private readonly Clock clock;
        private readonly VoiceFiles files;
        private readonly List<SpokenVoice> voices = new List<SpokenVoice>();
        private int lastNumber;

        public VoiceSystem(IGameFiles files, ISounds sounds, IFaces faces, ISettings settings, Clock clock)
        {
            this.sounds = sounds;
            this.faces = faces;
            this.settings = settings;
            this.clock = clock;
            this.files = new VoiceFiles(files);
            settings.Add(ONLY_READS, NO);
        }

        /// <inheritdoc/>
        public void Ahead(string scene)
        {
            VoiceText text = files.Find(scene);
            if (text != null)
            {
                sounds.Ahead(text.Sound);
            }
        }

        /// <inheritdoc/>
        public int Speak(string scene, IReadOnlyList<Entity> faces)
        {
            VoiceText text = files.Find(scene);
            if (text == null)
            {
                return 0;
            }

            var mouths = new List<Mouth>();
            for (int actor = 0; faces != null && actor < faces.Count; actor++)
            {
                Lips lips = faces[actor] == null ? null : text.LipsOf(actor);
                if (lips != null)
                {
                    mouths.Add(new Mouth(this.faces, faces[actor], lips));
                }
            }

            int sound = Begin(text);
            if (sound == 0 && mouths.Count == 0)
            {
                return 0;
            }

            voices.Add(new SpokenVoice(++lastNumber, sound, mouths));
            return lastNumber;
        }

        /// <inheritdoc/>
        public void End(int number)
        {
            int index = voices.FindIndex(voice => voice.Number == number);
            if (index >= 0)
            {
                End(voices[index]);
                voices.RemoveAt(index);
            }
        }

        /// <inheritdoc/>
        public void Frame(Halt halt)
        {
            if (halt != Halt.Nothing)
            {
                return;
            }

            for (int index = voices.Count - 1; index >= 0; index--)
            {
                SpokenVoice voice = voices[index];
                voice.Pass(clock.RealSeconds);
                if (voice.AreMouthsDone && (voice.Sound == 0 || !sounds.IsHeard(voice.Sound)))
                {
                    voices.RemoveAt(index);
                }
            }
        }

        /// <inheritdoc/>
        public void Leave()
        {
            foreach (SpokenVoice voice in voices)
            {
                End(voice);
            }

            voices.Clear();
            files.Forget();
        }

        private int Begin(VoiceText text)
        {
            float volume = settings.Number(ONLY_READS) == YES ? 0f : 1f;
            int sound = Begin(text.Sound, volume);
            return sound != 0 || text.OtherSound == null ? sound : Begin(text.OtherSound, volume);
        }

        private int Begin(string name, float volume) =>
            sounds.Play(SoundCue.Everywhere(name, volume, false, SoundKind.Voice));

        private void End(SpokenVoice voice)
        {
            if (voice.Sound != 0)
            {
                sounds.End(voice.Sound);
            }

            voice.ShutMouths();
        }
    }
}

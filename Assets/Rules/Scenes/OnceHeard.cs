using System.Collections.Generic;
using Overdue.Sounds;

namespace Overdue.Scenes
{
    /// <summary>
    /// The voices and the sounds that a scene has begun and that come to an end by themselves. When the scene is
    /// skipped they end with it.
    /// </summary>
    internal sealed class OnceHeard
    {
        private readonly List<int> sounds = new List<int>();
        private readonly List<int> voices = new List<int>();

        public void AddSound(int number) => sounds.Add(number);

        public void AddVoice(int number) => voices.Add(number);

        public void End(ISounds ofSounds, IVoices ofVoices)
        {
            sounds.ForEach(number => ofSounds.End(number));
            voices.ForEach(ofVoices.End);
            sounds.Clear();
            voices.Clear();
        }
    }
}

using System;
using Overdue.Asking;
using Overdue.Levels;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Sounds
{
    /// <summary>
    /// The commands with which dialogs and the console ask for sounds, and for the music of the levels.
    /// </summary>
    public sealed class SoundCommands
    {
        private const string NOBODY = "*";
        private const float USUAL_VOLUME = 0.5f;
        private const float USUAL_ATTENUATION = 2f;
        private const float TENTHS = 10f;

        // The arguments of the commands that begin a sound. The file is the first of all commands.
        private const int WHO = 1;
        private const int VOLUME = 2;
        private const int ATTENUATION = 3;
        private const int ANSWER = 4;

        private readonly ISounds sounds;
        private readonly IMusic music;
        private readonly Func<Level> level;
        private readonly SoundsAtSomebody begun;

        // The level of the last frame.
        private Level before;

        public SoundCommands(ISounds sounds, IMusic music, Heard heard, Clock clock, Func<Level> level)
        {
            this.sounds = sounds;
            this.music = music;
            this.level = level;
            begun = new SoundsAtSomebody(sounds, heard, clock);
        }

        /// <summary>Adds the commands of dialogs to one table, and those of the console to the other.</summary>
        public void Add(ICommands dialogs, ICommands console)
        {
            dialogs.Add("playsound", call => Begin(call, false));
            dialogs.Add("loopsound", call => Begin(call, true));
            dialogs.Add("stopsound", End);
            dialogs.Add("stopsound_byedict", EndAtSomebody);
            dialogs.Add("stopsoundid", call => sounds.End(NumberOf(call, 0)));
            dialogs.Add("ape_stopallsounds", call => sounds.EndAll());
            dialogs.Add("cachesound", Ahead);
            dialogs.Add("setdoppler", call => begun.HearComing(NumberOf(call, 0)));
            dialogs.Add("playlevelmusic", PlayMusic);
            dialogs.Add("pauselevelmusic", call => music.Pause());
            dialogs.Add("resumelevelmusic", call => music.Resume());
            console.Add("msound_playfile", PlayFile);
            console.Add("msound_stopfile", End);
        }

        /// <summary>One frame. Asked by Play before that of <see cref="ISounds"/>.</summary>
        public void Frame()
        {
            Level now = level();
            if (now != before)
            {
                // Nothing of a level that was left is kept any longer.
                before = now;
                begun.ForgetOver();
            }

            begun.Frame();
        }

        private static bool HasFile(ICall call) => call.Count > 0 && !string.IsNullOrEmpty(call.Text(0));

        // A number of an entity or a sound; 0 when the argument is none, or higher than any can be.
        private static int NumberOf(ICall call, int index)
        {
            double number = index < call.Count ? call.Number(index) : 0.0;
            return number >= 1.0 && number <= int.MaxValue ? (int)number : 0;
        }

        private void Begin(ICall call, bool isLooped)
        {
            int number = HasFile(call) ? Begin(call, call.Text(0), isLooped) : 0;
            if (call.Count > ANSWER)
            {
                call.Answer(ANSWER, number);
            }
        }

        private int Begin(ICall call, string file, bool isLooped)
        {
            if (call.Count <= WHO)
            {
                return sounds.Play(SoundCue.Everywhere(file, 1f, isLooped));
            }

            float volume = call.Count > VOLUME ? (float)call.Number(VOLUME) : USUAL_VOLUME;
            if (call.Text(WHO) == NOBODY)
            {
                return sounds.Play(SoundCue.Everywhere(file, volume, isLooped));
            }

            Entity who = Find(call, WHO);
            float attenuation = call.Count > ATTENUATION ? (float)call.Number(ATTENUATION) : USUAL_ATTENUATION;
            return who == null ? 0 : begun.Begin(new SoundCue(file, who, volume, attenuation, 0, isLooped));
        }

        private void End(ICall call)
        {
            if (HasFile(call))
            {
                float tenths = call.Count > 1 ? (float)call.Number(1) : 0f;
                sounds.End(call.Text(0), tenths > 0f ? tenths / TENTHS : 0f);
            }
        }

        private void EndAtSomebody(ICall call)
        {
            Entity who = HasFile(call) && call.Count > WHO ? Find(call, WHO) : null;
            if (who != null)
            {
                begun.End(call.Text(0), who);
            }
        }

        private void Ahead(ICall call)
        {
            if (HasFile(call))
            {
                sounds.Ahead(call.Text(0));
            }
        }

        private void PlayMusic(ICall call)
        {
            if (call.Count > 0)
            {
                music.Play(call.Text(0), call.Count > 1 ? (float)call.Number(1) : 1f);
            }
        }

        private void PlayFile(ICall call)
        {
            if (HasFile(call) && call.Count == 1)
            {
                sounds.Play(SoundCue.Everywhere(call.Text(0)));
            }
        }

        // By a number of 1 and more, or else by the first name that somebody has.
        private Entity Find(ICall call, int index)
        {
            Level now = level();
            string name = call.Text(index);
            if (now == null || string.IsNullOrEmpty(name))
            {
                return null;
            }

            if (call.Number(index) >= 1.0)
            {
                int number = NumberOf(call, index);
                return number == 0 ? null : now.Find(number);
            }

            return FirstWith(now, "targetname", name) ?? FirstWith(now, "sequence", name);
        }

        private static Entity FirstWith(Level level, string key, string value)
        {
            foreach (Entity entity in level.Entities)
            {
                if (entity.Words != null && entity.Words.TryGetValue(key, out string word)
                    && string.Equals(word, value, StringComparison.OrdinalIgnoreCase))
                {
                    return entity;
                }
            }

            return null;
        }
    }
}

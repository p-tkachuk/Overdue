using System;
using Overdue.Cutscenes;
using Overdue.Levels;
using Overdue.Showing;
using Overdue.Sounds;

namespace Overdue.Scenes
{
    /// <summary>The commands of scripts for sounds and music.</summary>
    internal sealed class SoundCommands
    {
        // Where the arguments of a sound of somebody stand, behind its file.
        private const int CHANNEL = 1;
        private const int IS_NOW = 2;
        private const int VOLUME = 3;
        private const int REACH = 4;

        private const int FIRST_CHANNEL = 1;
        private const int LAST_CHANNEL = 4;

        private const float USUAL_VOLUME = 0.5f;
        private const float USUAL_REACH = 1.5f;
        private const float MOST_REACH = 4f;

        // For one that says something else than there is.
        private const float OTHER_REACH = 1f;

        // Where the arguments of a change of a sound stand, behind the channel or the file.
        private const int FROM = 1;
        private const int TO = 2;
        private const int TIME = 3;

        private const string PAIN = "pain";
        private const string DEATH = "death";

        // Those who can be in the party are heard as they are in a battle.
        private const string OF_PARTY = "character_";
        private const string IN_BATTLE = "_com";

        private const float FULL_VOLUME = 127f;

        private readonly SoundTurns turns;
        private readonly ISounds sounds;
        private readonly IMusic music;

        public SoundCommands(SoundTurns turns, ISounds sounds, IMusic music)
        {
            this.turns = turns;
            this.sounds = sounds;
            this.music = music;
        }

        public void AddTo(CommandBook book)
        {
            book.AddForSomebody("soundonce", (run, grip, command) => Play(run, grip.Entity, command, false));
            book.AddForSomebody("soundloop", (run, grip, command) => Play(run, grip.Entity, command, true));
            book.AddForSomebody("soundclear", (run, grip, command) => Clear(grip.Entity, command));
            book.AddForSomebody("soundfade", (run, grip, command) => Change(grip.Entity, command, sounds.Fade));
            book.AddForSomebody("soundpitch", (run, grip, command) => Change(grip.Entity, command, sounds.Bend));
            book.AddForSomebody("soundpain", (run, grip, command) => PlayOfClass(run, grip.Entity, PAIN));
            book.AddForSomebody("sounddeath", (run, grip, command) => PlayOfClass(run, grip.Entity, DEATH));

            book.Add("soundcenter", (run, command) => PlayEverywhere(run, command, false));
            book.Add("soundcenterloop", (run, command) => PlayEverywhere(run, command, true));
            book.Add("soundcenterstop", (run, command) => sounds.End(command.Text(0)));
            book.Add("soundcenterfade", (run, command) => Change(sounds.Find(command.Text(0)), command, sounds.Fade));
            book.Add("masterfade", (run, command) =>
                sounds.Dim(command.Real(0) / FULL_VOLUME, command.SecondsAt(1)));
            book.Add("pauselevelmusic", (run, command) => music.Pause());
            book.Add("resumelevelmusic", (run, command) => music.Resume());
        }

        private static bool IsChannel(int number) => number >= FIRST_CHANNEL && number <= LAST_CHANNEL;

        private void Play(ScriptRun run, Entity whose, ICutsceneCommand command, bool isLooped)
        {
            int channel = command.Whole(CHANNEL);
            float volume = command.Real(VOLUME);
            float reach = command.Has(REACH) ? command.Real(REACH) : USUAL_REACH;
            var cue = new SoundCue(
                command.Text(0), whose, volume > 0f && volume <= 1f ? volume : USUAL_VOLUME,
                reach >= 0f && reach <= MOST_REACH ? reach : OTHER_REACH,
                IsChannel(channel) ? channel : FIRST_CHANNEL, isLooped);
            if (command.Whole(IS_NOW) != 0)
            {
                turns.Begin(cue, run);
            }
            else
            {
                turns.Await(cue, run);
            }
        }

        private void PlayOfClass(ScriptRun run, Entity whose, string what)
        {
            string name = Finder.ClassOf(whose);
            if (name != null)
            {
                name += name.StartsWith(OF_PARTY, StringComparison.OrdinalIgnoreCase) ? IN_BATTLE : "";
                turns.Begin(
                    new SoundCue(
                        $"battle/{name}/{name}_{what}.wav", whose, USUAL_VOLUME, OTHER_REACH, FIRST_CHANNEL), run);
            }
        }

        private void Clear(Entity whose, ICutsceneCommand command)
        {
            int channel = command.Has(0) ? command.Whole(0) : FIRST_CHANNEL;
            if (IsChannel(channel))
            {
                turns.Clear(whose, channel);
            }
        }

        private void PlayEverywhere(ScriptRun run, ICutsceneCommand command, bool isLooped)
        {
            if (isLooped || !run.IsSkipped)
            {
                int number = sounds.Play(
                    SoundCue.Everywhere(command.Text(0), command.Has(1) ? command.Real(1) : 1f, isLooped));
                if (!isLooped)
                {
                    run.Once?.AddSound(number);
                }
            }
        }

        private void Change(Entity whose, ICutsceneCommand command, Action<int, float, float, float> change)
        {
            int channel = command.Whole(0);
            if (IsChannel(channel))
            {
                Change(sounds.Find(whose, channel), command, change);
            }
        }

        private static void Change(int number, ICutsceneCommand command, Action<int, float, float, float> change)
        {
            if (number != 0)
            {
                change(number, command.Real(FROM), command.Real(TO), command.SecondsAt(TIME));
            }
        }
    }
}

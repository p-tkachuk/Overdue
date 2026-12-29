using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Cutscenes;
using Overdue.Sounds;

namespace Overdue.Scenes
{
    /// <summary>
    /// Has the music of the level wait while a scene is played that brings its own, and come back after one that
    /// silences it and forgets it. The game has no such thing: it is there for the player who has chosen it.
    /// </summary>
    internal sealed class SceneMusic
    {
        private const string PAUSES = "pauselevelmusic";
        private const string RESUMES = "resumelevelmusic";

        // The commands that play something everywhere, and the folder in which the game has its music.
        private const string PLAYS = "soundcenter";
        private const string LOOPS = "soundcenterloop";
        private const string MUSIC = "music";

        private static readonly char[] SLASHES = { '/', '\\' };

        // Those that are played without music though their commands do not say so, or say it late.
        private static readonly string[] WITHOUT =
        {
            "limbus_scene86", "battle/monster_sentinel/mystech2_sentinel_intro",
        };

        // Those behind which the level goes on, with its music silenced by them or for them. That others do not give
        // it back means nothing: the level is left, another track begins, or a later scene does it.
        private static readonly string[] FORGETFUL = { "rowdys_scene91", "mystech2_intro" };

        private readonly Surroundings around;

        // The scenes under which the music waits. It comes back behind the last one of them.
        private readonly List<ScriptRun> waiting = new List<ScriptRun>();

        // Whether one of them silences it by itself and forgets it: then it comes back whoever has silenced it.
        private bool isForgotten;

        // What the music said of its pauses when a scene had it wait here.
        private int pauses;

        public SceneMusic(Surroundings around)
        {
            this.around = around;
        }

        private IMusic Music => around.Effects.Music;

        /// <summary>A script is about to begin.</summary>
        /// <param name="commands">All that it has.</param>
        public void Begin(ScriptRun run, IReadOnlyList<ICutsceneCommand> commands)
        {
            if (!around.Choices.MendsSceneMusic || run.Order.IsAmbient)
            {
                return;
            }

            if (Is(run, FORGETFUL))
            {
                isForgotten = true;
                waiting.Add(run);
            }
            else if ((Is(run, WITHOUT) || HasOnlyItsOwn(commands)) && TrySilence())
            {
                // One that silences the music itself, but late, does not do it for somebody else.
                isForgotten |= commands.Any(one => one.Name == PAUSES);
                waiting.Add(run);
            }
        }

        /// <summary>A script is about to take over from another one.</summary>
        public void HandOver(ScriptRun run, ScriptRun next, IReadOnlyList<ICutsceneCommand> commands)
        {
            int index = waiting.IndexOf(run);
            if (index >= 0)
            {
                waiting[index] = next;
            }
            else
            {
                Begin(next, commands);
            }
        }

        /// <summary>A script is over, or was stopped.</summary>
        public void End(ScriptRun run)
        {
            if (!waiting.Remove(run) || waiting.Count > 0)
            {
                return;
            }

            // Whoever else has silenced it meanwhile gives it back himself. So does a battle that begins with a scene
            // and takes the music too.
            bool isOurs = isForgotten || Music.Pauses == pauses;
            isForgotten = false;
            if (isOurs && around.Fight == null)
            {
                Music.Resume();
            }
        }

        /// <summary>The level is left, and its scenes with it.</summary>
        public void Leave()
        {
            if (waiting.Count > 0)
            {
                waiting.Clear();
                isForgotten = false;
                Music.Resume();
            }
        }

        // Has the music wait for a scene. False when there is none, and when it waits for somebody else already: then
        // nothing has to come back.
        private bool TrySilence()
        {
            if (Music.IsPaused)
            {
                return waiting.Count > 0;
            }

            Music.Pause();
            pauses = Music.Pauses;
            return Music.IsPaused;
        }

        // One that says anything about the music of the level knows what it does.
        private static bool HasOnlyItsOwn(IReadOnlyList<ICutsceneCommand> commands) =>
            commands.Any(IsMusic) && !commands.Any(one => one.Name == PAUSES || one.Name == RESUMES);

        private static bool IsMusic(ICutsceneCommand command)
        {
            if (command.Name != PLAYS && command.Name != LOOPS)
            {
                return false;
            }

            string name = command.Text(0).TrimStart(SLASHES);
            return name.IndexOfAny(SLASHES) == MUSIC.Length
                && name.StartsWith(MUSIC, StringComparison.OrdinalIgnoreCase);
        }

        private static bool Is(ScriptRun run, string[] names) =>
            Array.Exists(names, name => run.IsNamed(name));
    }
}

using System;
using Overdue.Files;
using Overdue.Levels;
using Overdue.Scenes;
using Overdue.Settings;

namespace Overdue.Battles
{
    /// <summary>Plays the scripts by which spells and effects are shown, and knows which of them are there.</summary>
    internal sealed class SpellScripts
    {
        /// <summary>The folder of all scripts of spells but those that somebody has for himself.</summary>
        public const string FOLDER = "mystech/";

        private const string OWN_FOLDER = "battle/";
        private const string OWN_FOLDER_MARK = "mystech_2nd_override";

        private const string FILE_FOLDER = "scripts/", FILE_ENDING = ".s";
        private const char LAST_TRIED = '0';

        // These lie between the letters and the figures, and no file can have one in its name.
        private const string NEVER_IN_NAMES = "<>:?\\|";

        // One script makes somebody of this class where the others ask for the one who casts.
        private const string STAND_IN = "character_boots_com";

        private readonly IScenes scenes;
        private readonly IGameFiles files;
        private readonly Choices choices;

        public SpellScripts(IScenes scenes, IGameFiles files, Choices choices)
        {
            this.scenes = scenes;
            this.files = files;
            this.choices = choices;
        }

        /// <summary>Where the scripts are that are played on somebody: some have their own.</summary>
        public static string FolderOf(Fighter who) =>
            who.Record.Number(OWN_FOLDER_MARK) != 0f ? OWN_FOLDER + SpellFacts.ClassOf(who) + "/" : FOLDER;

        /// <summary>
        /// The script of a name, or else the nearest one that is there and has a lower last character: a weaker spell
        /// of the same kind, mostly.
        /// </summary>
        /// <returns>Null when there is none.</returns>
        public string Nearest(string name)
        {
            string stem = name.Substring(0, name.Length - 1);
            for (char last = name[name.Length - 1]; ; last--)
            {
                if (NEVER_IN_NAMES.IndexOf(last) < 0 && IsThere(stem + last))
                {
                    return stem + last;
                }

                if (last <= LAST_TRIED)
                {
                    return null;
                }
            }
        }

        /// <summary>Plays a scene that has the view.</summary>
        /// <param name="ended">
        /// Is run when it has ended, and before this returns when it cannot be played; not when it is stopped.
        /// </param>
        /// <returns>Null when it cannot be played.</returns>
        public IScene PlayWithView(string name, Entity from, Entity to, Action ended) =>
            scenes.Play(new SceneOrder(name)
            {
                GlidesBack = true, Source = from, Target = to, StandIn = choices.MendsBattles ? STAND_IN : null,
                Then = ended,
            });

        /// <summary>Plays a script beside the game.</summary>
        /// <param name="ended">As for one with the view; null when nobody waits for it.</param>
        public void PlayBeside(string name, Entity from, Entity to, Action ended = null) =>
            scenes.Play(new SceneOrder(name) { IsAmbient = true, Source = from, Target = to, Then = ended });

        /// <summary>Plays a script on somebody, round and round until it is stopped.</summary>
        /// <returns>Null when it cannot be played.</returns>
        public IScene PlayLoop(string name, Entity on) =>
            scenes.Play(new SceneOrder(name) { IsAmbient = true, Loops = true, Source = on, Target = on });

        private bool IsThere(string name) => files.TryRead(FILE_FOLDER + name + FILE_ENDING, out _);
    }
}

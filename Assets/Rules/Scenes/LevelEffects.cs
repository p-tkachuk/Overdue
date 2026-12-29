using System.Collections.Generic;
using Overdue.Cutscenes;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Scenes
{
    /// <summary>
    /// What scripts and dialogs let one hear and see for a moment in one level. Each kind is kept by a class of its
    /// own, which writes its share of a frame; this one knows in which order, as some go by what others have written.
    /// Nothing of it belongs to a script: it goes on when the script is over.
    /// </summary>
    internal sealed class LevelEffects
    {
        private readonly Surroundings around;
        private readonly Level level;
        private readonly Clock clock;
        private readonly EffectParts parts;
        private readonly Trembles trembles;
        private readonly Fades fades;
        private readonly ViewQuake quake;
        private readonly SoundTurns turns;
        private readonly BeamPaints paints;
        private readonly ReadingAhead readingAhead;

        /// <param name="veil">It is the same one in the next level.</param>
        /// <param name="letterbox">So is this.</param>
        public LevelEffects(Surroundings around, Level level, Veil veil, Letterbox letterbox)
        {
            this.around = around;
            this.level = level;
            Veil = veil;
            clock = around.Clock;
            parts = around.Effects;
            var spots = new Spots(parts.Models, parts.ModelNames);
            Hands = new Hands(level, clock, spots);
            Lamps = new Lamps(level, clock);
            trembles = new Trembles(level, parts.Dice);
            fades = new Fades(level, clock);
            quake = new ViewQuake(around.Cutscenes, clock, parts.Dice);
            turns = new SoundTurns(level, parts.Sounds);
            paints = new BeamPaints(parts.Pictures, parts.Texts);
            Beams = new Beams(level, clock, spots, paints, parts.Dice);
            readingAhead = new ReadingAhead(around.Cutscenes, parts, paints);
            Music = new SceneMusic(around);
            Letterbox = letterbox;
        }

        public Veil Veil { get; }

        public Letterbox Letterbox { get; }

        public Hands Hands { get; }

        public Lamps Lamps { get; }

        public Beams Beams { get; }

        /// <summary>What scenes do with the music of the level beside their commands.</summary>
        public SceneMusic Music { get; }

        public void AddTo(CommandBook book, Casting casting, Finder finder)
        {
            new SoundCommands(turns, parts.Sounds, parts.Music).AddTo(book);
            new FaceCommands(parts.Voices, parts.Faces, finder).AddTo(book);
            new SmokeCommands(parts.Particles).AddTo(book);
            new LookCommands(fades, level, clock).AddTo(book);
            new LightCommands(level, Lamps, casting, parts.ModelLights).AddTo(book);
            new ViewCommands(Veil, quake, trembles, around.Views).AddTo(book);
            new TieCommands(around.Cutscenes, casting, Beams, Hands).AddTo(book);
        }

        /// <summary>The level is taken up: it comes out of the black, and all is as loud as ever.</summary>
        public void Begin()
        {
            Veil.ComeOutOfBlack();
            parts.Sounds.Dim(1f, 0f);
            paints.AheadForDialogs();
        }

        /// <summary>
        /// A tick begins, or scripts do something between two of them: everybody is where scripts have him, and what is
        /// over by now is at its end.
        /// </summary>
        public void Settle()
        {
            Hands.TakeOut();
            fades.Tick();
        }

        /// <summary>Has all read that a script will ask for.</summary>
        /// <returns>All commands that it has.</returns>
        public IReadOnlyList<ICutsceneCommand> ReadAhead(ICutscene script) => readingAhead.Read(script);

        /// <summary>
        /// A scene begins, in which the party is seen whatever they looked like before. Only what is just going over
        /// goes on.
        /// </summary>
        public void ShowParty()
        {
            ShowWhole(level.Leader);
            foreach (Entity companion in level.Companions)
            {
                ShowWhole(companion);
            }
        }

        /// <summary>A script is over, or was stopped.</summary>
        public void ScriptEnded() => quake.Stop();

        /// <summary>
        /// A script goes round. What streams out of those whom it has ends, or it would become more each time.
        /// </summary>
        public void EndSmoke(Cast cast, Casting casting)
        {
            for (int actor = 0; actor < cast.Count; actor++)
            {
                if (casting.GripOf(cast, actor) is Grip grip)
                {
                    parts.Particles.Stop(grip.Entity);
                }
            }
        }

        /// <summary>
        /// Scenes will be skipped. All that goes over is at its end, and what these scenes have begun is not heard any
        /// more, but for loops.
        /// </summary>
        public void BeginSkip(IEnumerable<OnceHeard> scenes)
        {
            Settle();
            fades.EndAll();
            Veil.End();
            foreach (OnceHeard scene in scenes)
            {
                turns.Skip(scene);
                scene.End(parts.Sounds, parts.Voices);
            }
        }

        /// <summary>One frame, after everybody has moved and shows what he shows.</summary>
        public void Show(Shown shown)
        {
            // Nobody shakes and nothing new is heard while the time stands still. The others go by the clock.
            if (clock.Seconds > 0f)
            {
                turns.Show();
                trembles.Show();
            }

            // A thing goes where its holder is seen, lights and beams where the thing is, and beams face the eye.
            Hands.Show();
            fades.Show();
            Lamps.Show();
            quake.Show(shown);
            Beams.Show(shown);
            Veil.Show(shown);
            Letterbox.Show(shown);
        }

        private static void ShowWhole(Entity entity)
        {
            if (entity != null)
            {
                entity.Look.Blend = Blend.Covers;
                entity.Look.Alpha = 1f;
            }
        }
    }
}

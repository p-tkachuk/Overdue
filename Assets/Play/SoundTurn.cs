using System;
using Overdue.Animations;
using Overdue.Asking;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Sounds;
using Overdue.Timing;

namespace Overdue.Play
{
    /// <summary>
    /// The share of a frame that is about what is heard: the sounds of the level, music, and voices with the faces that
    /// move to them.
    /// </summary>
    internal sealed class SoundTurn
    {
        // A battle's track is there at once, as the short one of a victory would be over otherwise.
        private const float SECONDS_TO_COME_IN_BATTLE = 0f;
        private const float SECONDS_TO_GO_IN_BATTLE = 1.5f;

        private readonly Holds holds;
        private readonly Func<bool> isStill;
        private readonly Choices choices;
        private readonly SoundCommands commands;
        private readonly Heard heard;
        private readonly ISoundOutput output;

        // Whether the music that plays is from before a save that goes on now.
        private bool isOfBefore;

        /// <param name="level">Gives the one being played; null for none.</param>
        /// <param name="output">Null as long as nobody listens.</param>
        /// <param name="isStill">Whether there is a pause.</param>
        /// <param name="choices">What the player has chosen in the start menu.</param>
        public SoundTurn(
            Parts parts, Clock clock, Holds holds, Heard heard, Func<Level> level, ISoundOutput output,
            Func<bool> isStill, Choices choices)
        {
            this.choices = choices;
            this.holds = holds;
            this.isStill = isStill;
            this.heard = heard;
            this.output = output;
            Sounds = new SoundSystem(
                parts.Sounds, parts.Files, parts.Settings, clock, parts.Dice, heard, choices);
            Music = new MusicPlace(Sounds, clock);
            BattleMusic = new MusicPlace(Sounds, clock, SECONDS_TO_COME_IN_BATTLE, SECONDS_TO_GO_IN_BATTLE);
            Faces = new FaceSystem(clock);
            Voices = new VoiceSystem(parts.Files, Sounds, Faces, parts.Settings, clock);
            commands = new SoundCommands(Sounds, Music, heard, clock, level);
            commands.Add(parts.DialogCommands, parts.ConsoleCommands);
        }

        public ISounds Sounds { get; }

        /// <summary>The place that plays the music of the levels.</summary>
        public IMusic Music { get; }

        /// <summary>The place that plays the music of the battles.</summary>
        public IMusic BattleMusic { get; }

        public IVoices Voices { get; }

        public IFaces Faces { get; }

        // A menu and a tool stop the game, and what is heard of it; a pause stops everything.
        private Halt Halt =>
            isStill() ? Halt.All : holds.Of(Things.Time) >= Holder.Menu ? Halt.Game : Halt.Nothing;

        /// <summary>The story of a save goes on, in the level that comes next.</summary>
        public void TakeUp() => isOfBefore = true;

        public void Enter(Level level, IAnimationsRun animations)
        {
            Sounds.Enter(level, animations);

            // From map to map a track goes on where the next one has none. That of another story does not.
            if (isOfBefore && choices.PlaysWholeCinematics && string.IsNullOrEmpty(level.Music))
            {
                Music.End();
            }

            isOfBefore = false;
            Music.Enter(level);
        }

        public void Leave()
        {
            Voices.Leave();
            Faces.Leave();
            Music.Leave();
            Sounds.Leave();
            output?.Drop();
        }

        /// <summary>What is seen of it. To be asked before the level is drawn.</summary>
        public void MoveFaces()
        {
            Voices.Frame(Halt);
            Faces.Frame(Halt);
        }

        /// <summary>What is heard. Asked last, as it is heard from where the picture is seen from.</summary>
        /// <param name="isEarThere">False in the frame in which a level comes in, as nobody has looked at it.</param>
        public void Frame(in Eye ear, bool isEarThere)
        {
            Halt halt = Halt;
            Music.Frame(halt);
            BattleMusic.Frame(halt);
            commands.Frame();
            Sounds.Frame(ear, halt, isEarThere);
            output?.Play(heard);
        }
    }
}

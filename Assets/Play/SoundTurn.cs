using System;
using Overdue.Animations;
using Overdue.Asking;
using Overdue.Levels;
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
        private readonly IMusic music;
        private readonly IMusic battleMusic;
        private readonly IVoices voices;
        private readonly IFaces faces;
        private readonly SoundCommands commands;
        private readonly Heard heard;
        private readonly ISoundOutput output;

        /// <param name="level">Gives the one being played; null for none.</param>
        /// <param name="output">Null as long as nobody listens.</param>
        public SoundTurn(Parts parts, Clock clock, Heard heard, Func<Level> level, ISoundOutput output)
        {
            this.heard = heard;
            this.output = output;
            Sounds = new SoundSystem(parts.Sounds, parts.Files, parts.Settings, clock, parts.Dice, heard);
            music = new MusicPlace(Sounds, clock);
            battleMusic = new MusicPlace(Sounds, clock);
            faces = new FaceSystem(clock);
            voices = new VoiceSystem(parts.Files, Sounds, faces, parts.Settings, clock);
            commands = new SoundCommands(Sounds, music, heard, clock, level);
            commands.Add(parts.DialogCommands, parts.ConsoleCommands);
        }

        public ISounds Sounds { get; }

        public void Enter(Level level, IAnimationsRun animations)
        {
            Sounds.Enter(level, animations);
            music.Enter(level);
        }

        public void Leave()
        {
            voices.Leave();
            faces.Leave();
            music.Leave();
            Sounds.Leave();
            output?.Drop();
        }

        /// <summary>What is seen of it. To be asked before the level is drawn.</summary>
        public void MoveFaces(Halt halt)
        {
            voices.Frame(halt);
            faces.Frame(halt);
        }

        /// <summary>What is heard. Asked last, as it is heard from where the picture is seen from.</summary>
        public void Frame(in Eye ear, Halt halt)
        {
            music.Frame(halt);
            battleMusic.Frame(halt);
            commands.Frame();
            Sounds.Frame(ear, halt);
            output?.Play(heard);
        }
    }
}

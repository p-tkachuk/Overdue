using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Cutscenes
{
    /// <summary>The way in to the cutscene system: hands each request to the part that knows about it.</summary>
    public sealed class CutsceneSystem : ICutscenes
    {
        public ICutscene Read(byte[] file) => ScriptReader.Read(file);

        public IReadOnlyList<ICutsceneCommand> Split(int actor, string text, ICollection<string> warnings)
        {
            var commands = new List<ICutsceneCommand>();
            CommandText.Split(actor, text, commands, warnings);
            return commands;
        }

        public bool TryGetAnimation(ICutsceneCommand command, out AnimationRequest animation) =>
            AnimationCommands.TryRead(command, out animation);

        public IGlide Glide(View from, View to, Vector3 placeRate, Vector3 lookRate) =>
            new Glide(from, to, placeRate, lookRate);

        public IQuake Quake() => new Quake();

        public IBeam Beam(IReadOnlyList<string> arguments) => BeamReader.FromScript(arguments);

        public IBeam DialogBeam(IReadOnlyList<string> words) => BeamReader.FromDialog(words);

        public Vector3 AnglesOf(Vector3 direction) => Directions.AnglesOf(direction);

        public Vector3 DirectionOf(Vector3 angles) => Directions.DirectionOf(angles);
    }
}

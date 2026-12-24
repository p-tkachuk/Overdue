using System.Collections.Generic;

namespace Overdue.Cutscenes
{
    internal sealed class CutsceneCommand : ICutsceneCommand
    {
        public CutsceneCommand(int actor, string name, IReadOnlyList<string> arguments)
        {
            Actor = actor;
            Name = name;
            Arguments = arguments;
        }

        public int Actor { get; }

        public string Name { get; }

        public IReadOnlyList<string> Arguments { get; }

        public string Text(int index) => index >= 0 && index < Arguments.Count ? Arguments[index] : "";

        public int Whole(int index) => NumberText.Whole(Text(index));

        public float Real(int index) => (float)NumberText.Real(Text(index));

        public long Code(int index) => NumberText.Code(Text(index));
    }
}

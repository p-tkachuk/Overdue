using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Asking;
using Overdue.Files;
using Overdue.Flow;
using Overdue.Levels;
using Overdue.Menus;
using Overdue.Painting;
using Overdue.Pictures;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The frame of the menus, as far as the page may ask it.</summary>
    internal sealed class KitDesk : IMenuDesk
    {
        public KitDesk(KitBoard board)
        {
            Board = board;
        }

        public Story Story { get; } = new Story();

        public KitBoard Board { get; }

        /// <summary>What is said in place of the help, with its seconds: "Text 2"; null for nothing.</summary>
        public string Notice { get; private set; }

        IControlBoard IMenuDesk.Board => Board;

        public SaveHindrance WhyNotSave => throw new NotSupportedException();

        public void Say(string text, float seconds) => Notice = seconds > 0f ? $"{text} {seconds}" : null;

        public void Ask(Question question) => throw new NotSupportedException();

        public void Catch(Action<string> caught) => throw new NotSupportedException();

        public void Close(Action then) => throw new NotSupportedException();
    }

    /// <summary>Each text is its name, with the values behind it: "Party", "KeepGear(Hat)".</summary>
    internal sealed class KitTexts : IGameTexts
    {
        public IReadOnlyList<string> Differing => Array.Empty<string>();

        public string Text(string name, params object[] values) =>
            values == null || values.Length == 0 ? name : $"{name}({string.Join(", ", values)})";

        public bool HasText(string name) => true;

        public byte[] Table(string name) => throw new NotSupportedException();
    }

    /// <summary>
    /// Keeps the names of the sounds, "okay", "select_yes", "movesel3", "chng_good" and "error", and the entries of
    /// dialogs that run.
    /// </summary>
    internal sealed class KitMachine : IMachine, IRequests
    {
        private readonly List<string> heard = new List<string>();

        /// <summary>Is asked as an entry runs.</summary>
        public Action<string> Runs { get; set; }

        /// <summary>What was heard since this was asked last, by the alphabet.</summary>
        public string Heard()
        {
            heard.Sort(StringComparer.Ordinal);
            string all = string.Join(" ", heard);
            heard.Clear();
            return all;
        }

        public void Play(SoundCue cue)
        {
            bool isRight = cue.Place == null && cue.Source == null && !cue.IsLooped && cue.Volume == 1f
                && cue.Kind == SoundKind.Interface && cue.Name.StartsWith("ui/gen/ui_gen_")
                && cue.Name.EndsWith(".wav");
            string name = cue.Name.Replace("ui/gen/ui_gen_", string.Empty).Replace(".wav", string.Empty);
            heard.Add(isRight ? name : "wrong " + name);
        }

        public void RunEntry(string entry) => Runs(entry);

        public void MovePointer(Vector2 place) => throw new NotSupportedException();

        public void Photograph(int width, int height, Action<Picture> taken) => throw new NotSupportedException();

        public void Quit() => throw new NotSupportedException();

        public void Hush(Entity source) => throw new NotSupportedException();

        public void RunLine(string line) => throw new NotSupportedException();

        public void Go(string mapName, string start) => throw new NotSupportedException();

        public void Fight(string battle) => throw new NotSupportedException();

        public void Talk(Entity with, string entry) => throw new NotSupportedException();

        public void PickUp(Entity thing) => throw new NotSupportedException();

        public void Say(string message) => throw new NotSupportedException();

        public void Throw(Vector3 speed) => throw new NotSupportedException();
    }
}

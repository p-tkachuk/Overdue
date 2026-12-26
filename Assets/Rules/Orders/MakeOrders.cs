using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Asking;
using Overdue.Levels;

namespace Overdue.Orders
{
    /// <summary>The command that brings somebody into the level, under its two names.</summary>
    internal sealed class MakeOrders
    {
        // Where the line has its words; before them is the variable for the answer.
        private const int CLASS = 1;
        private const int TARGET = 2;
        private const int SEQUENCE = 3;
        private const int PLACE = 4;

        private const string SCALES_ANEW = "1";

        private readonly ILevels levels;

        public MakeOrders(ILevels levels) => this.levels = levels;

        public void AddTo(OrderBook book)
        {
            book.Add("AI_SpawnEntity", Make);
            book.Add("SpawnEntity2", Make);
        }

        private void Make(EnteredLevel level, ICall call)
        {
            Entity there = PlaceOf(level, call);
            Entity made = levels.Make(
                level.Level, WordsOf(call), there?.Place ?? Vector3.Zero, there?.Angles ?? Vector3.Zero,
                level.Level.Space);
            if (made == null)
            {
                level.Mistakes.Tell(call, "can make nobody of the class", call.Text(CLASS));
                return;
            }

            made.Keep();
            level.Newcomers.Add(made);
            call.AnswerWho(0, made);
        }

        private static Entity PlaceOf(EnteredLevel level, ICall call)
        {
            string name = call.Text(PLACE);
            Entity place = level.Finder.ByTargetname(name);
            if (place == null && name.Length > 0)
            {
                level.Mistakes.Tell(call, "finds no place of the name", name);
            }

            return place;
        }

        private static Dictionary<string, string> WordsOf(ICall call)
        {
            var words = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                [EntityWords.CLASS] = call.Text(CLASS),
                [EntityWords.SCALING] = SCALES_ANEW,
            };

            // An empty one is not the same as none: a class can have one of its own.
            AddIfThere(words, EntityWords.TARGET, call, TARGET);
            AddIfThere(words, EntityWords.SEQUENCE, call, SEQUENCE);
            return words;
        }

        private static void AddIfThere(Dictionary<string, string> words, string key, ICall call, int index)
        {
            if (index < call.Count)
            {
                words[key] = call.Text(index);
            }
        }
    }
}

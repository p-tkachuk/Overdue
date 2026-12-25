using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What the tests of the third piece have in common: something is made in a level that came from a save.</summary>
    internal abstract class NewTestBase : WriteTestBase
    {
        /// <summary>What an entity has where it names none.</summary>
        protected const int NOBODY = 16777215;

        /// <summary>In which tick the level is, and the seconds of the tick behind it.</summary>
        protected const int NOW = 500;

        protected const float NEXT = (float)((NOW + 1) * 0.1);

        /// <summary>The block of an entity with the number 2 and these words, each a key and its value.</summary>
        protected UnpackedSave.SavedNumbers Made(params string[] words) => Made(_ => { }, words);

        /// <param name="change">What is done to it before the level is written.</param>
        protected UnpackedSave.SavedNumbers Made(Action<Entity> change, params string[] words) =>
            Written(level => change(Add(level, words))).Entity(2);

        /// <summary>Puts something new into a level, with the kind of its class if it has one.</summary>
        protected Entity Add(Level level, params string[] words)
        {
            Dictionary<string, string> own = Enumerable.Range(0, words.Length / 2).ToDictionary(
                index => words[index * 2], index => words[index * 2 + 1], StringComparer.OrdinalIgnoreCase);
            return level.Add(own, Parts.Kinds.Find(own["classname"]));
        }
    }
}

using System;
using System.Collections.Generic;
using Overdue.Pictures;

namespace Overdue.Stories
{
    /// <summary>
    /// The photographs of the party, in twelve places that are counted from 0. The player fills and empties them with
    /// the photo camera, and dialogs ask what is in them. Written by the part Skills, and by Flow for those of a save:
    /// they lie beside its file, and not in it.
    /// </summary>
    public sealed class Photographs
    {
        /// <summary>How many places there are.</summary>
        public const int COUNT = 12;

        private readonly Photograph[] places = new Photograph[COUNT];

        /// <summary>Null for an empty place.</summary>
        /// <exception cref="IndexOutOfRangeException">There is no such place.</exception>
        public Photograph this[int place]
        {
            get => places[place];
            set => places[place] = value;
        }
    }

    /// <summary>A photograph: what the player sees of it, and what the dialogs know of it. It never changes.</summary>
    public sealed class Photograph
    {
        public Photograph(Picture picture, IReadOnlyList<Photographed> seen)
        {
            Picture = picture;
            Seen = seen;
        }

        public Picture Picture { get; }

        /// <summary>Who and what is seen in it, in the order of the entities' numbers.</summary>
        public IReadOnlyList<Photographed> Seen { get; }
    }

    /// <summary>An entity that is seen in a photograph: three of its words, as they were when it was taken.</summary>
    public readonly struct Photographed
    {
        public Photographed(string className, string targetName, string sequence)
        {
            ClassName = className;
            TargetName = targetName;
            Sequence = sequence;
        }

        /// <summary>Its word "classname"; null when it has none, as for the others.</summary>
        public string ClassName { get; }

        /// <summary>Its word "targetname".</summary>
        public string TargetName { get; }

        /// <summary>Its word "sequence": the entry of the dialogs by which most of them are asked for.</summary>
        public string Sequence { get; }
    }
}

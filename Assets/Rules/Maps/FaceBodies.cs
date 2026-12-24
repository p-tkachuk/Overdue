using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Overdue.Basics;

namespace Overdue.Maps
{
    /// <summary>To which body each face of a map belongs, and what the bodies are.</summary>
    internal sealed class FaceBodies
    {
        private const string CLASS = "classname";
        private const string BUTTON = "func_button";

        // A thing names its body by this and the body's number.
        private const string MODEL = "model";
        private const string BODY_MARK = "*";

        private readonly int[] bodies;
        private readonly HashSet<int> buttons = new HashSet<int>();

        /// <exception cref="InvalidDataException">Two bodies have the same face.</exception>
        public FaceBodies(MapFile map)
        {
            bodies = new int[map.Faces.Length];
            FormatGuard.Require(
                map.Bodies.Sum(body => (long)body.FaceCount) <= bodies.Length, "The map's bodies share faces.");
            for (int number = 0; number < map.Bodies.Length; number++)
            {
                Array.Fill(bodies, number, map.Bodies[number].FirstFace, map.Bodies[number].FaceCount);
            }

            foreach (IReadOnlyDictionary<string, string> thing in map.Things)
            {
                if (thing.TryGetValue(CLASS, out string name) && name == BUTTON
                    && thing.TryGetValue(MODEL, out string model)
                    && model.StartsWith(BODY_MARK, StringComparison.Ordinal)
                    && int.TryParse(
                        model.Substring(BODY_MARK.Length), NumberStyles.None, CultureInfo.InvariantCulture,
                        out int button))
                {
                    buttons.Add(button);
                }
            }
        }

        /// <summary>The body of a face; the world for one that belongs to none.</summary>
        public int BodyOf(int face) => bodies[face];

        public BodyKind KindOf(int body) => body == 0 ? BodyKind.World
            : buttons.Contains(body) ? BodyKind.Button
            : BodyKind.Other;
    }
}

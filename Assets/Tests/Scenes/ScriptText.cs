using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;

namespace Overdue.Tests
{
    /// <summary>
    /// Writes a script as the game's files have it. Actors are counted from 0, times from the script's start, and all
    /// are whole tenths of a second.
    /// </summary>
    internal sealed class ScriptText
    {
        private const int PATHS_OF_AN_ACTOR = 5;
        private const int SCENES = 4;
        private const int LAST_ACTOR = 69;

        private readonly StringBuilder text = new StringBuilder();

        // The scene's own paths come after those of all actors.
        private int next = 350;

        public ScriptText(int id = 0, string title = "Made up")
        {
            text.Append(FormattableString.Invariant($"cineid:{id}\nscript:{title}:18:1\nblock:Main:00000000\n"));
        }

        /// <summary>An actor that stands somewhere.</summary>
        public ScriptText Stands(int actor, Vector3 place) => Goes(actor, (0f, place, Vector3.Zero));

        /// <summary>An actor that goes straight and evenly from one place to another.</summary>
        public ScriptText Walks(int actor, Vector3 from, Vector3 to, float seconds)
        {
            Vector3 rate = (to - from) / seconds;
            return Goes(actor, (0f, from, rate), (seconds, to, rate));
        }

        /// <summary>An actor's places, each with when he is there and how fast he goes then.</summary>
        public ScriptText Goes(int actor, params (float At, Vector3 Place, Vector3 Rate)[] nodes) =>
            Path(actor * PATHS_OF_AN_ACTOR, 2, 0, nodes.Select(node => node.At),
                nodes.Select(node => $"{Three(node.Place)}:{Three(node.Rate)}:0:#"));

        /// <summary>The same for places that are written as seen from two bodies.</summary>
        public ScriptText StandsBetween(int actor, Vector3 place, int side) =>
            Path(actor * PATHS_OF_AN_ACTOR, 2, 0, new[] { 0f }, new[] { $"{Three(place)}:0 0 0:{side}:#" });

        /// <summary>The roll of an actor, all the time.</summary>
        public ScriptText Rolls(int actor, float degrees) =>
            Path(actor * PATHS_OF_AN_ACTOR + 1, 3, 0, new[] { 0f }, new[] { $"{Number(degrees)}:0:#" });

        /// <summary>An actor looks at another, all the time.</summary>
        public ScriptText LooksAt(int actor, int other) =>
            Path(actor * PATHS_OF_AN_ACTOR + 2, 6, 0, new[] { 0f }, new[] { $"{other}:#" });

        public ScriptText Orders(int actor, params (float At, string Commands)[] nodes) =>
            Path(actor * PATHS_OF_AN_ACTOR + 3, 4, 0, nodes.Select(node => node.At),
                nodes.Select(node => node.Commands));

        /// <summary>The size of an actor, all the time.</summary>
        public ScriptText Sized(int actor, Vector3 size) => Grows(actor, (0f, size));

        /// <summary>An actor's sizes, each with when he has it.</summary>
        public ScriptText Grows(int actor, params (float At, Vector3 Size)[] nodes) =>
            Path(actor * PATHS_OF_AN_ACTOR + 4, 8, 0, nodes.Select(node => node.At),
                nodes.Select(node => $"{Three(node.Size)}:0 0 0:#"));

        /// <summary>Commands for no actor.</summary>
        public ScriptText Orders(params (float At, string Commands)[] nodes) =>
            Path(next++, 4, SCENES, nodes.Select(node => node.At), nodes.Select(node => node.Commands));

        /// <summary>Which actor is the camera from when on.</summary>
        public ScriptText Camera(params (float At, int Actor)[] nodes) =>
            Path(next++, 6, SCENES, nodes.Select(node => node.At), nodes.Select(node => $"{node.Actor}:#"));

        /// <summary>The camera's angle of view, all the time.</summary>
        public ScriptText Field(float degrees) => Field(degrees, 0f, 0f);

        /// <summary>The same when it changes evenly from the start on.</summary>
        public ScriptText Field(float degrees, float rate, float seconds) =>
            Path(next++, 7, SCENES, seconds > 0f ? new[] { 0f, seconds } : new[] { 0f },
                new[] { degrees, degrees + rate * seconds }.Select(field => $"{Number(field)}:{Number(rate)}:#"));

        /// <summary>The script goes on at least until then, by an actor who has nothing else to do.</summary>
        public ScriptText Lasts(float seconds) => Orders(LAST_ACTOR, (seconds, "#"));

        public byte[] ToBytes() => Encoding.ASCII.GetBytes(text.ToString());

        private ScriptText Path(int number, int type, int flags, IEnumerable<float> times, IEnumerable<string> nodes)
        {
            text.Append(FormattableString.Invariant($"  path:{number}:P:{type}:{flags:x8}:0:0:ff808080:1\n"));
            float before = 0f;
            foreach ((float at, string node) in times.Zip(nodes, (at, node) => (at, node)))
            {
                text.Append($"    node:{type}:00000000:{Number(at - before)}:{node}\n");
                before = at;
            }

            return this;
        }

        private static string Three(Vector3 vector) => $"{Number(vector.X)} {Number(vector.Y)} {Number(vector.Z)}";

        private static string Number(float number) => number.ToString("0.####", CultureInfo.InvariantCulture);
    }
}

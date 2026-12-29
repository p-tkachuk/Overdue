using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text;

namespace Overdue.Cutscenes
{
    /// <summary>Reads a script file line by line.</summary>
    internal sealed class ScriptReader
    {
        private const int LAST_ID = 998;
        private const int NEWEST_VERSION = 18;

        /// <summary>From this version on nobody is 70, which is no actor either way.</summary>
        private const int FIRST_VERSION_WITH_ALL_ACTORS = 17;
        private const int OLD_NOBODY = 50;

        private readonly ScriptHeading heading = new ScriptHeading { Version = NEWEST_VERSION };

        /// <summary>The first block's paths, which are what plays.</summary>
        private ScriptPaths played;

        /// <summary>The paths of the block being read; null before any.</summary>
        private ScriptPaths block;

        /// <summary>The type of the path being read, and what takes its nodes; null before any.</summary>
        private PathType pathType;
        private Action<int, ScriptLine> addNode;

        private ScriptReader()
        {
        }

        /// <param name="commandText">Splits the commands while the script is played.</param>
        /// <exception cref="InvalidDataException">The file is one that has to be refused.</exception>
        public static Cutscene Read(byte[] file, CommandText commandText)
        {
            var reader = new ScriptReader();
            foreach (string line in LinesOf(file))
            {
                reader.ReadLine(new ScriptLine(line));
            }

            return new Cutscene(reader.heading, reader.played ?? new ScriptPaths(), commandText);
        }

        private static IEnumerable<string> LinesOf(byte[] file)
        {
            // In Latin-1 a byte is the character of the same number.
            var text = new StringBuilder(file.Length);
            foreach (byte character in file)
            {
                text.Append((char)character);
            }

            foreach (string line in text.ToString().Split('\n'))
            {
                yield return line.EndsWith('\r') ? line.Substring(0, line.Length - 1) : line;
            }
        }

        // A comment's word begins with # and is none of these.
        private void ReadLine(ScriptLine line)
        {
            switch (line.Word)
            {
                case "cineid":
                    ReadId(line);
                    break;
                case "interrupt":
                    heading.HasInterrupt = true;
                    break;
                case "script":
                    ReadTitle(line);
                    break;
                case "block":
                    block = new ScriptPaths();
                    played ??= block;
                    break;
                case "path":
                    ReadPath(line);
                    break;
                case "node":
                    ReadNode(line);
                    break;
            }
        }

        private void ReadId(ScriptLine line)
        {
            int id = line.NextWhole();
            bool isKnown = id >= 0 && id <= LAST_ID;
            heading.Id = isKnown ? id : 0;
            if (!isKnown)
            {
                heading.Warnings.Add($"The script's number {id} is not from 0 to {LAST_ID}.");
            }
        }

        private void ReadTitle(ScriptLine line)
        {
            heading.Title = line.NextText();
            heading.Version = line.NextWhole();
        }

        private void ReadPath(ScriptLine line)
        {
            if (block == null)
            {
                throw new InvalidDataException("A path stands before any block.");
            }

            int number = line.NextWhole();
            line.NextText(); // The name is not needed.
            pathType = (PathType)line.NextWhole();
            long flags = line.NextFlags();
            int offset = line.NextTicks();
            int owner = PathNumbers.OwnerOf(number, pathType, flags, heading.Version);
            if (owner == CutsceneLimits.SCENE)
            {
                BeginScenePath(offset);
            }
            else
            {
                BeginActorPath(block.Actors[owner], offset);
            }
        }

        private void BeginScenePath(int offset)
        {
            switch (pathType)
            {
                case PathType.Orders:
                    block.Orders = Begin(offset, line => line.Rest());
                    break;
                case PathType.AngleOfView:
                    block.AngleOfView = Begin(offset, ReadNumber);
                    break;
                case PathType.Choice:
                    block.Camera = Begin(offset, ReadChoice);
                    break;
            }
        }

        private void BeginActorPath(ActorPaths actor, int offset)
        {
            switch (pathType)
            {
                case PathType.Place:
                    actor.Place = Begin(offset, ReadPlace);
                    break;
                case PathType.Roll:
                    actor.Roll = Begin(offset, ReadNumber);
                    break;
                case PathType.Choice:
                    actor.Look = Begin(offset, ReadChoice);
                    break;
                case PathType.Orders:
                    actor.Orders = Begin(offset, line => line.Rest());
                    break;
                case PathType.Size:
                    actor.Size = Begin(offset, line => new CurveNode(line.NextVector(), line.NextVector()));
                    break;
            }
        }

        /// <summary>A new path, to which the node lines that follow add their nodes.</summary>
        private Timeline<T> Begin<T>(int offset, Func<ScriptLine, T> read)
        {
            var path = new Timeline<T>(offset);
            addNode = (ticks, line) => path.Add(ticks, read(line));
            return path;
        }

        private void ReadNode(ScriptLine line)
        {
            if (addNode == null)
            {
                throw new InvalidDataException("A node stands before any path.");
            }

            // A node is read as one of its path's type, whatever its own: a path drives one thing.
            int type = line.NextWhole();
            if (!Enum.IsDefined(typeof(PathType), type))
            {
                throw new InvalidDataException($"There is no node of type {type}.");
            }

            line.NextFlags(); // They are not needed.
            addNode(line.NextTicks(), line);
        }

        private static CurveNode ReadPlace(ScriptLine line)
        {
            Vector3 place = line.NextVector();
            Vector3 rate = line.NextVector();
            int side = line.NextWhole();
            return side == CurveNode.MAP ? new CurveNode(place, rate) : CurveNode.Beside(side, place, rate);
        }

        private static CurveNode ReadNumber(ScriptLine line) =>
            new CurveNode(new Vector3(line.NextReal(), 0f, 0f), new Vector3(line.NextReal(), 0f, 0f));

        private int ReadChoice(ScriptLine line)
        {
            int actor = line.NextWhole();
            bool isOldNobody = actor == OLD_NOBODY && heading.Version < FIRST_VERSION_WITH_ALL_ACTORS;
            return isOldNobody ? ChoiceRun.NOBODY : actor;
        }
    }
}

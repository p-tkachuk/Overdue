using System.Collections.Generic;
using System.IO;

namespace Overdue.Models
{
    /// <summary>A text that names a model's file and says how the model looks.</summary>
    internal sealed class ModelText
    {
        public ModelText(string shape, IReadOnlyList<Profile> profiles)
        {
            Shape = shape;
            Profiles = profiles;
        }

        /// <summary>The path of the model's file.</summary>
        public string Shape { get; }

        /// <summary>The looks in the order of the text.</summary>
        public IReadOnlyList<Profile> Profiles { get; }
    }

    /// <summary>A look as a text has it.</summary>
    internal sealed class Profile
    {
        public Profile(string name, string condition, IReadOnlyList<Skin> skins)
        {
            Name = name;
            Condition = condition;
            Skins = skins;
        }

        public string Name { get; }

        /// <summary>When it is the one to be taken; null when the text does not say.</summary>
        public string Condition { get; }

        /// <summary>At least one. There can be fewer than the model has surfaces, or more.</summary>
        public IReadOnlyList<Skin> Skins { get; }
    }

    /// <summary>Reads such a text line by line.</summary>
    internal sealed class ModelTextReader
    {
        private const string OPEN = "{";
        private const string CLOSED = "}";
        private const string NAME_WITHOUT_ONE = "DFLT";
        private const int NUMBERS_OF_A_HEAD = 3;

        private readonly IEnumerator<TextLine> lines;

        private ModelTextReader(IEnumerator<TextLine> lines)
        {
            this.lines = lines;
        }

        /// <param name="text">What stands behind the four letters that such a file begins with.</param>
        /// <exception cref="InvalidDataException">It says something that cannot be there.</exception>
        public static ModelText Read(string text)
        {
            using IEnumerator<TextLine> lines = TextLine.Of(text).GetEnumerator();
            return new ModelTextReader(lines).ReadAll();
        }

        private ModelText ReadAll()
        {
            string shape = null;
            var profiles = new List<Profile>();
            while (lines.MoveNext())
            {
                TextLine line = lines.Current;
                switch (line.First)
                {
                    case "basemodel":
                        shape = line.Path();
                        break;
                    case "headtri":
                        line.Require(NUMBERS_OF_A_HEAD);
                        break;
                    case "profile":
                        profiles.Add(ReadProfile(line));
                        break;
                    default:
                        throw line.Damage();
                }
            }

            return new ModelText(shape ?? throw new InvalidDataException("A model's text names no model."), profiles);
        }

        private Profile ReadProfile(TextLine head)
        {
            string name = head.Words.Count > 1 ? head.Word() : NAME_WITHOUT_ONE;
            string condition = null;
            var skins = new List<Skin>();
            foreach (TextLine line in Inside(head))
            {
                switch (line.First)
                {
                    case "evaluate":
                        condition = line.Rest();
                        break;
                    case "skin":
                        skins.Add(ReadSkin(line));
                        break;
                    default:
                        throw line.Damage();
                }
            }

            return skins.Count > 0 ? new Profile(name, condition, skins) : throw head.Damage();
        }

        private Skin ReadSkin(TextLine head)
        {
            head.Require(0);
            bool? isSorted = null;
            var passes = new List<Pass>();
            foreach (TextLine line in Inside(head))
            {
                switch (line.First)
                {
                    case "sort":
                        isSorted = line.Word() switch
                        {
                            "opaque" => false,
                            "blend" => true,
                            _ => throw line.Damage(),
                        };
                        break;
                    case "pass":
                        passes.Add(ReadPass(line));
                        break;
                    default:
                        throw line.Damage();
                }
            }

            return passes.Count > 0 ? Skins.Of(passes, isSorted) : throw head.Damage();
        }

        private Pass ReadPass(TextLine head)
        {
            head.Require(0);
            var said = new PassLines();
            foreach (TextLine line in Inside(head))
            {
                said.Add(line);
            }

            return said.ToPass() ?? throw head.Damage();
        }

        // The lines between the brackets behind a line. The end of the text closes all that is open.
        private IEnumerable<TextLine> Inside(TextLine head)
        {
            if (!lines.MoveNext() || !IsBracket(lines.Current, OPEN))
            {
                throw head.Damage();
            }

            while (lines.MoveNext() && !IsBracket(lines.Current, CLOSED))
            {
                yield return lines.Current;
            }
        }

        private static bool IsBracket(TextLine line, string bracket) => line.First == bracket && line.Words.Count == 1;
    }
}

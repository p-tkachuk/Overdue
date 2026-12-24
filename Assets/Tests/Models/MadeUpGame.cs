using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>An installed game with nothing in it but what a test puts there, and a table of normals.</summary>
    internal sealed class MadeUpGame
    {
        public const string PATH = "models/town/clerk.md2";
        public const string TEXT_PATH = "models/faces/clerk.mda";
        public const string BONES_PATH = "models/town/crane.ctc";

        private const int NORMALS = 2048;

        // It has no divisor in common with the number of normals.
        private const int STRIDE = 805;

        public MadeUpGame()
        {
            Tables.All["ModelNormals"] = MadeUpModel.Written(to =>
            {
                // Not in the order of their numbers.
                for (int index = 0; index < NORMALS; index++)
                {
                    Vector3 normal = Normal(index * STRIDE % NORMALS);
                    to.Write(normal.X);
                    to.Write(normal.Y);
                    to.Write(normal.Z);
                }
            });
        }

        public MadeUpFiles Files { get; } = new MadeUpFiles();

        public MadeUpTables Tables { get; } = new MadeUpTables();

        public AlphaPictures Pictures { get; } = new AlphaPictures();

        public IModels Models => ModelsUnderTest.Create(Files, Tables, Pictures);

        /// <summary>The normal of a number: they go round the X axis from its lower end to the upper one.</summary>
        public static Vector3 Normal(int number)
        {
            double x = -1 + (number + 0.5) * 2 / NORMALS;
            double around = number * 2.4;
            double rest = Math.Sqrt(1 - x * x);
            return new Vector3((float)x, (float)(rest * Math.Cos(around)), (float)(rest * Math.Sin(around)));
        }

        /// <summary>
        /// Runs something as on a computer whose language writes 0,5 and not 0.5, and puts back what was there.
        /// </summary>
        public static void WithDecimalCommas(Action run)
        {
            CultureInfo before = CultureInfo.CurrentCulture;
            var commas = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            commas.NumberFormat.NumberDecimalSeparator = ",";
            commas.NumberFormat.NumberGroupSeparator = ".";
            CultureInfo.CurrentCulture = commas;
            try
            {
                run();
            }
            finally
            {
                CultureInfo.CurrentCulture = before;
            }
        }

        public IModel Read(MadeUpModel model)
        {
            Files.All[PATH] = model.ToFile();
            return Models.Read(PATH);
        }

        public IModel Read(MadeUpBones model)
        {
            Files.All[BONES_PATH] = model.ToFile();
            return Models.Read(BONES_PATH);
        }

        /// <summary>Reads a text about a model that has the given number of surfaces, each a triangle.</summary>
        public IModel ReadText(string text, int surfaces = 1)
        {
            MadeUpModel model = MadeUpModel.Triangle();
            while (model.Surfaces.Count < surfaces)
            {
                model.Surfaces.Add(new MadeUpSurface("more.bmp").Strip((0, 0, 0), (1, 1, 0), (2, 0, 1)));
            }

            Files.All[PATH] = model.ToFile();
            Files.All[TEXT_PATH] = Encoding.ASCII.GetBytes($"MDA1\r\nbasemodel {PATH}\r\n{text.Replace("\n", "\r\n")}");
            return Models.Read(TEXT_PATH);
        }

        public static Vector3[] PlacesOf(IModel model, Moment moment)
        {
            var places = new Vector3[model.PlaceCount];
            model.Pose(moment, places, Span<Vector3>.Empty);
            return places;
        }

        /// <summary>Its places with channels of its face open.</summary>
        public static Vector3[] PlacesOf(IModel model, Moment moment, params (int Channel, float Open)[] open)
        {
            Vector3[] places = PlacesOf(model, moment);
            var channels = new float[FaceChannel.COUNT];
            foreach ((int channel, float far) in open)
            {
                channels[channel] = far;
            }

            model.MoveFace(moment, channels, places);
            return places;
        }

        public static Vector3[] NormalsOf(IModel model, Moment moment)
        {
            var normals = new Vector3[model.PlaceCount];
            model.Pose(moment, new Vector3[model.PlaceCount], normals);
            return normals;
        }

        /// <summary>
        /// The triangles of a surface by the numbers of their places, each beginning with its lowest.
        /// </summary>
        public static string[] TrianglesOf(ModelSurface surface) => Enumerable.Range(0, surface.Triangles.Count / 3)
            .Select(triangle => Enumerable.Range(0, 3)
                .Select(corner => surface.Corners[surface.Triangles[triangle * 3 + corner]].Place).ToArray())
            .Select(places =>
            {
                int first = Array.IndexOf(places, places.Min());
                return $"{places[first]} {places[(first + 1) % 3]} {places[(first + 2) % 3]}";
            }).ToArray();
    }
}

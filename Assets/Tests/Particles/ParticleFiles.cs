using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using Overdue.Files;
using Overdue.Models;
using Overdue.Pictures;

namespace Overdue.Tests
{
    /// <summary>The files of a test, by their paths, and how often each was read.</summary>
    internal sealed class ParticleFiles : IGameFiles
    {
        private readonly Dictionary<string, byte[]> files =
            new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);

        private readonly List<string> read = new List<string>();

        public string Folder => throw new NotSupportedException("Nobody needs to know where the files are.");

        /// <summary>A script by its name, such as "town/chimney".</summary>
        /// <param name="lines">Its lines behind the first.</param>
        public void AddScript(string name, params string[] lines) =>
            AddText($"particles/{name}.apd", "APD1\r\n" + string.Join("\r\n", lines) + "\r\n");

        public void AddText(string path, string text) =>
            files[path] = Encoding.GetEncoding("ISO-8859-1").GetBytes(text);

        public int TimesRead(string path)
        {
            lock (read)
            {
                return read.Count(one => string.Equals(one, path, StringComparison.OrdinalIgnoreCase));
            }
        }

        public bool TryRead(string path, out byte[] file)
        {
            string plain = path.Replace('\\', '/');
            lock (read)
            {
                read.Add(plain);
            }

            return files.TryGetValue(plain, out file);
        }

        public bool TryFind(string path, out string place) => throw new NotSupportedException();

        public IReadOnlyList<string> List(string folder, string ending) => throw new NotSupportedException();

        public IReadOnlyList<string> Folders(string folder) => throw new NotSupportedException();
    }

    /// <summary>
    /// The pictures of a test: every name has one, but for those that are taken away. It also has the table with the
    /// names of those that sprays show.
    /// </summary>
    internal sealed class ParticlePictures : IKept<Picture>, IGameTexts
    {
        private readonly Dictionary<string, Picture> pictures =
            new Dictionary<string, Picture>(StringComparer.OrdinalIgnoreCase);

        public bool IsReady => true;

        public bool IsRead(string path) => true;

        /// <summary>The names of those that were asked for ahead.</summary>
        public List<string> AskedAhead { get; } = new List<string>();

        /// <summary>The table's names.</summary>
        public string[] Sprites { get; set; } = { "drops/dot.tga", "drops/ring.bmp", "drops/many/star00.tga" };

        public IReadOnlyList<string> Differing => Array.Empty<string>();

        /// <summary>The picture of a name. It is always the same one.</summary>
        public Picture this[string name]
        {
            get
            {
                lock (pictures)
                {
                    if (!pictures.TryGetValue(name, out Picture picture))
                    {
                        picture = new Picture(1, 1, new byte[Picture.PIXEL_SIZE], false);
                        pictures.Add(name, picture);
                    }

                    return picture;
                }
            }
        }

        public string NameOf(Picture picture)
        {
            lock (pictures)
            {
                return pictures.First(pair => pair.Value == picture).Key;
            }
        }

        public void Remove(string name)
        {
            lock (pictures)
            {
                pictures[name] = null;
            }
        }

        public Picture Get(string path) => this[path.Replace('\\', '/')];

        public void Ahead(string path)
        {
            lock (pictures)
            {
                AskedAhead.Add(path);
            }
        }

        public byte[] Table(string name) => name == "SpritePictures"
            ? Encoding.GetEncoding("ISO-8859-1").GetBytes(
                string.Concat(Sprites.Select((one, index) => one + new string('\0', 1 + index))))
            : throw new ArgumentException($"There is no table {name}.");

        public string Text(string name, params object[] values) => throw new NotSupportedException();

        public bool HasText(string name) => throw new NotSupportedException();
    }

    /// <summary>
    /// A model with spots on it, each a triangle around a place and turned to a side. In the frame with the number
    /// n all of it is n units higher.
    /// </summary>
    internal sealed class SpottedModel : IModel
    {
        private const float DEGREE = (float)(Math.PI / 180.0);

        private readonly List<(string Name, Vector3 Place, Vector3 Out)> spots =
            new List<(string, Vector3, Vector3)>();

        public int FrameCount => 10;

        public IReadOnlyList<Sequence> Sequences => Array.Empty<Sequence>();

        public IReadOnlyList<ModelSurface> Surfaces => throw Nothing();

        public int PlaceCount => throw Nothing();

        public IReadOnlyList<string> LookNames => throw Nothing();

        public long Size => 0;

        public bool HasFace => false;

        public SpottedModel With(string name, Vector3 place, Vector3 direction)
        {
            spots.Add((name, place, Vector3.Normalize(direction)));
            return this;
        }

        public bool TryFindSpot(string name, out int spot)
        {
            spot = spots.FindIndex(one => string.Equals(one.Name, name, StringComparison.OrdinalIgnoreCase));
            return spot >= 0;
        }

        public Spot SpotAt(int spot, Moment moment, in Standing standing)
        {
            (string _, Vector3 place, Vector3 direction) = spots[spot];
            float height = moment.Frame + (moment.Next - moment.Frame) * moment.Share;
            Vector3 middle = place + new Vector3(0f, 0f, height);
            Vector3 side = Vector3.Normalize(Vector3.Cross(
                direction, Math.Abs(direction.Z) > 0.9f ? Vector3.UnitX : Vector3.UnitZ));
            Vector3 other = Vector3.Cross(direction, side);
            Vector3 first = middle + side * 3f, second = middle - side * 1.5f - other * 2f;
            Vector3 third = middle - side * 1.5f + other * 2f;
            var made = new Spot(standing.InMap(first), standing.InMap(second), standing.InMap(third));
            return Vector3.Dot(new Spot(first, second, third).Out, direction) > 0f
                ? made : new Spot(made.First, made.Third, made.Second);
        }

        /// <summary>The offset is not turned here, and one that is scaled as a whole is twice as large.</summary>
        public Standing Stand(in Stance stance, Moment moment) => new Standing(
            stance.Scale * (stance.ScalesWhole ? 2f : 1f),
            Quaternion.CreateFromAxisAngle(Vector3.UnitZ, stance.Angles.Y * DEGREE), stance.Place + stance.Offset);

        public ModelLook Look(string name, Func<string, bool> holds) => throw Nothing();

        public void Pose(Moment moment, Span<Vector3> places, Span<Vector3> normals) => throw Nothing();

        public void MoveFace(Moment moment, ReadOnlySpan<float> channels, Span<Vector3> places) => throw Nothing();

        public Box BoxOf(int frame) => throw Nothing();

        private static Exception Nothing() => new NotSupportedException("Only the spots are asked for here.");
    }

    /// <summary>The models of a test by their paths.</summary>
    internal sealed class SpottedModels : IKept<IModel>, IModels
    {
        private readonly Dictionary<string, IModel> models = new Dictionary<string, IModel>();

        public bool IsReady => true;

        public bool IsRead(string path) => true;

        public void Add(string path, IModel model) => models[path] = model;

        public IModel Get(string path) => models.TryGetValue(path, out IModel model) ? model : null;

        public void Ahead(string path)
        {
        }

        public ModelName Name(string written)
        {
            string[] parts = written.Split('!');
            return new ModelName(parts[0], parts.Length > 1 ? parts[1] : null);
        }

        public IModel Read(string path) => throw new NotSupportedException("They are read already.");
    }
}

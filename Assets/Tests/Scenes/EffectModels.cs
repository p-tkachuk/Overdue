using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;
using Overdue.Chance;
using Overdue.Files;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Pictures;
using Overdue.Scenes;

namespace Overdue.Tests
{
    /// <summary>The parts that scenes ask for what is heard and seen, made up.</summary>
    internal sealed class EffectKit
    {
        public EffectKit()
        {
            Sounds = new NotedSounds(Notes);
            Pictures = new EffectPictures(Notes);
            Parts = new EffectParts
            {
                Sounds = Sounds,
                Music = new NotedMusic(Notes),
                Voices = new NotedVoices(Notes),
                Faces = new NotedFaces(Notes),
                Particles = new NotedParticles(Notes),
                ModelLights = new EffectLights(),
                Models = Models,
                ModelNames = Models,
                Pictures = Pictures,
                Texts = new EffectTexts(),
                Dice = new Dice(1),
            };
        }

        public EffectNotes Notes { get; } = new EffectNotes();

        public NotedSounds Sounds { get; }

        public EffectModelFiles Models { get; } = new EffectModelFiles();

        public EffectPictures Pictures { get; }

        public EffectParts Parts { get; }
    }

    /// <summary>
    /// A model of spots alone, each with its three corners. All of them are higher by one for each frame of the model.
    /// </summary>
    internal sealed class EffectModel : IModel
    {
        private const float DEGREE = (float)(Math.PI / 180.0);
        private readonly List<(string Name, Spot Spot)> spots = new List<(string, Spot)>();

        public int FrameCount => 10;

        public IReadOnlyList<Sequence> Sequences => Array.Empty<Sequence>();

        public IReadOnlyList<ModelSurface> Surfaces => throw Nothing();

        public int PlaceCount => throw Nothing();

        public IReadOnlyList<string> LookNames => throw Nothing();

        public long Size => 0;

        public bool HasFace => false;

        public EffectModel With(string name, Vector3 first, Vector3 second, Vector3 third)
        {
            spots.Add((name, new Spot(first, second, third)));
            return this;
        }

        public bool TryFindSpot(string name, out int spot)
        {
            spot = name.StartsWith("#", StringComparison.Ordinal)
                ? int.Parse(name.Substring(1), CultureInfo.InvariantCulture)
                : spots.FindIndex(one => string.Equals(one.Name, name, StringComparison.OrdinalIgnoreCase));
            return spot >= 0 && spot < spots.Count;
        }

        public Spot SpotAt(int spot, Moment moment, in Standing standing)
        {
            Vector3 up = Vector3.UnitZ * (moment.Frame + (moment.Next - moment.Frame) * moment.Share);
            Spot at = spots[spot].Spot;
            return new Spot(
                standing.InMap(at.First + up), standing.InMap(at.Second + up), standing.InMap(at.Third + up));
        }

        /// <summary>One that is scaled as a whole is twice as large here.</summary>
        public Standing Stand(in Stance stance, Moment moment)
        {
            Quaternion roll = Quaternion.CreateFromAxisAngle(Vector3.UnitX, 0f - stance.Angles.Z * DEGREE);
            Quaternion pitch = Quaternion.CreateFromAxisAngle(Vector3.UnitY, stance.Angles.X * DEGREE);
            Quaternion yaw = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, stance.Angles.Y * DEGREE);
            return new Standing(
                stance.Scale * (stance.ScalesWhole ? 2f : 1f), yaw * pitch * roll, stance.Place + stance.Offset);
        }

        public ModelLook Look(string name, Func<string, bool> holds) => throw Nothing();

        public void Pose(Moment moment, Span<Vector3> places, Span<Vector3> normals) => throw Nothing();

        public void MoveFace(Moment moment, ReadOnlySpan<float> channels, Span<Vector3> places) => throw Nothing();

        public Box BoxOf(int frame) => throw Nothing();

        private static Exception Nothing() => new NotSupportedException("Only the spots are asked for here.");
    }

    /// <summary>The models by their files; a name can have a look behind an exclamation mark.</summary>
    internal sealed class EffectModelFiles : IKept<IModel>, IModels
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

        /// <summary>Where a spot of somebody is now, if he stands still.</summary>
        public Spot SpotOf(Entity entity, string name)
        {
            IModel model = Get(Name(entity.Look.Model).Path);
            model.TryFindSpot(name, out int spot);
            Look look = entity.Look;
            var stance = new Stance(entity.Place, entity.Angles, look.Scale, look.Offset, look.ScalesWhole);
            return model.SpotAt(spot, look.Moment, model.Stand(stance, look.Moment));
        }
    }

    /// <summary>The three pictures that there are.</summary>
    internal sealed class EffectPictures : IKept<Picture>
    {
        private readonly EffectNotes notes;
        private readonly Dictionary<string, Picture> pictures = new[] { "dot", "ray", "bolt" }
            .ToDictionary(name => name, name => new Picture(16, 8, new byte[16 * 8 * 4], true));

        public EffectPictures(EffectNotes notes) => this.notes = notes;

        public bool IsReady => true;

        public bool IsRead(string path) => true;

        public Picture Get(string path) => pictures.TryGetValue(path, out Picture picture) ? picture : null;

        public void Ahead(string path) => notes.Ahead.Add(path);
    }

    internal sealed class EffectTexts : IGameTexts
    {
        public IReadOnlyList<string> Differing => Array.Empty<string>();

        public string Text(string name, params object[] values) => throw new NotSupportedException();

        public bool HasText(string name) => throw new NotSupportedException();

        public byte[] Table(string name) => name == "SpritePictures"
            ? Encoding.ASCII.GetBytes("dot\0\0\0ray\0bolt\0\0missing\0") : Array.Empty<byte>();
    }

    /// <summary>
    /// A lamp has the colour in "rgb", and its direction is the three angles as they are written, easy to check.
    /// </summary>
    internal sealed class EffectLights : IModelLights
    {
        public Lamp LampOf(IReadOnlyDictionary<string, string> world) =>
            new Lamp(Three(world, "rgb", "9 9 9"), Three(world, "angles", "8 8 8"));

        public Lighting LightingOf(IReadOnlyDictionary<string, string> thing, Lamp lamp) =>
            throw new NotSupportedException();

        public ModelLight On(Vector3 atPlace, in Stance stance, in Lighting lighting) =>
            throw new NotSupportedException();

        public void Shade(
            in ModelLight light, PassLight part, ReadOnlySpan<Vector3> normals, Span<Vector3> colors) =>
            throw new NotSupportedException();

        private static Vector3 Three(IReadOnlyDictionary<string, string> words, string key, string usual)
        {
            float[] all = (words.TryGetValue(key, out string word) ? word : usual).Split(' ')
                .Select(one => float.TryParse(
                    one, NumberStyles.Float, CultureInfo.InvariantCulture, out float number) ? number : 0f).ToArray();
            return new Vector3(all[0], all[1], all[2]);
        }
    }
}

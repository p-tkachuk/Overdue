using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Files;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>A model that has nothing but sequences, one after the other from its first frame on.</summary>
    internal sealed class MadeUpSequences : IModel
    {
        private readonly List<Sequence> sequences = new List<Sequence>();

        /// <param name="counts">Each one's name and how many frames it has.</param>
        public MadeUpSequences(params (string Name, int Count)[] counts)
        {
            foreach ((string name, int count) in counts)
            {
                sequences.Add(new Sequence(name, FrameCount, count));
                FrameCount += count;
            }
        }

        public IReadOnlyList<Sequence> Sequences => sequences;

        public int FrameCount { get; }

        public IReadOnlyList<ModelSurface> Surfaces => throw Nothing();

        public int PlaceCount => throw Nothing();

        public IReadOnlyList<string> LookNames => throw Nothing();

        public long Size => 0;

        public bool HasFace => false;

        public Sequence this[string name] => sequences.Single(sequence => sequence.Name == name);

        /// <summary>The name of the sequence that a frame is in.</summary>
        public string NameAt(int frame) =>
            sequences.Single(sequence => frame >= sequence.First && frame < sequence.First + sequence.Count).Name;

        public ModelLook Look(string name, Func<string, bool> holds) => throw Nothing();

        public void Pose(Moment moment, Span<Vector3> places, Span<Vector3> normals) => throw Nothing();

        public void MoveFace(Moment moment, ReadOnlySpan<float> channels, Span<Vector3> places) => throw Nothing();

        public Box BoxOf(int frame) => throw Nothing();

        public bool TryFindSpot(string name, out int spot) => throw Nothing();

        public Spot SpotAt(int spot, Moment moment, in Standing standing) => throw Nothing();

        public Standing Stand(in Stance stance, Moment moment) => throw Nothing();

        private static Exception Nothing() => new NotSupportedException("Only the sequences are asked for here.");
    }

    /// <summary>The models of a test by their paths, and how often one was asked for.</summary>
    internal sealed class MadeUpModels : IKept<IModel>, IModels
    {
        private readonly Dictionary<string, IModel> models = new Dictionary<string, IModel>();

        public int Asked { get; private set; }

        public bool IsReady => true;

        public bool IsRead(string path) => true;

        public void Add(string path, IModel model) => models.Add(path, model);

        public IModel Get(string path)
        {
            Asked++;
            return models.TryGetValue(path, out IModel model) ? model : null;
        }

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

    /// <summary>A short list of numbers for what is done.</summary>
    internal sealed class MadeUpNumbers : IGameTexts
    {
        private static readonly string[] BEGINNINGS = { "amb_", "walk_", "dance_", "dance2_" };

        public IReadOnlyList<string> Differing => Array.Empty<string>();

        public string Text(string name, params object[] values) =>
            HasText(name) ? BEGINNINGS[IndexOf(name)] : $"#{name}";

        public bool HasText(string name) => IndexOf(name) >= 0;

        public byte[] Table(string name) => Array.Empty<byte>();

        private static int IndexOf(string name) =>
            Enumerable.Range(0, BEGINNINGS.Length).Where(index => name == $"SequenceGroup{index + 1}")
                .DefaultIfEmpty(-1).First();
    }
}

using System.Collections.Generic;
using Overdue.Files;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>Models that are made up, by their names. Those of other names are not there.</summary>
    internal sealed class MadeUpModels : IModels, IKept<IModel>
    {
        private const char BEFORE_LOOK = '!';

        private readonly Dictionary<string, MadeUpModel> all = new Dictionary<string, MadeUpModel>();

        /// <summary>What was asked for ahead, and whether it has been read.</summary>
        public HashSet<string> AskedAhead { get; } = new HashSet<string>();

        /// <summary>What was asked for in earnest.</summary>
        public List<string> Asked { get; } = new List<string>();

        public bool IsReady { get; set; } = true;

        public bool IsRead(string path) => IsReady;

        /// <summary>Takes in a model, once however often it is given, and says what a thing with it has to have.</summary>
        public string Add(MadeUpModel model)
        {
            foreach (KeyValuePair<string, MadeUpModel> known in all)
            {
                if (known.Value == model)
                {
                    return known.Key;
                }
            }

            string name = $"model {all.Count}";
            all.Add(name, model);
            return name;
        }

        /// <summary>Takes in a model by a name of the test's own.</summary>
        public void Add(string name, MadeUpModel model) => all.Add(name, model);

        public MadeUpModel OfName(string name) => all[name];

        public ModelName Name(string written)
        {
            int at = written.IndexOf(BEFORE_LOOK);
            return at < 0
                ? new ModelName(written, null)
                : new ModelName(written.Substring(0, at), written.Substring(at + 1));
        }

        /// <summary>Nobody who draws reads a model by themselves.</summary>
        public IModel Read(string path) => throw new System.NotSupportedException("Models come from what is kept.");

        public IModel Get(string path)
        {
            Asked.Add(path);
            return all.TryGetValue(path, out MadeUpModel model) ? model : null;
        }

        public void Ahead(string path) => AskedAhead.Add(path);
    }
}

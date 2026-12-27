using System.Collections.Generic;
using Overdue.Levels;
using Overdue.Scenes;

namespace Overdue.Tests
{
    /// <summary>A battle that notes what scripts tell it, and answers as a test wants.</summary>
    internal sealed class SceneFight : ISceneFight
    {
        private readonly List<string> said;

        /// <param name="said">Gets what it is told, in its order.</param>
        public SceneFight(List<string> said) => this.said = said;

        /// <summary>Whom it finds, by the number and by whether the one who stands there is meant.</summary>
        public Dictionary<(int Number, bool IsWhoIsThere), Entity> Known { get; } =
            new Dictionary<(int Number, bool IsWhoIsThere), Entity>();

        public HashSet<Entity> Rooted { get; } = new HashSet<Entity>();

        public HashSet<Entity> Stiff { get; } = new HashSet<Entity>();

        /// <summary>Whom scripts have marked.</summary>
        public List<Entity> Marked { get; } = new List<Entity>();

        public Entity Find(int number, bool isWhoIsThere) =>
            Known.TryGetValue((number, isWhoIsThere), out Entity found) ? found : null;

        public void ShowDamage() => said.Add("damage");

        public void Spread(float speed) => said.Add($"spread {speed:0}");

        public void Mark(Entity made) => Marked.Add(made);

        public bool CanMove(Entity who) => !Rooted.Contains(who);

        public bool CanTurn(Entity who) => !Stiff.Contains(who);
    }
}

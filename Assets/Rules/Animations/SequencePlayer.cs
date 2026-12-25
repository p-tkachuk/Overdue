using Overdue.Files;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Settings;
using Overdue.Timing;

namespace Overdue.Animations
{
    /// <summary>Says which frame of his model everybody shows, in every level.</summary>
    public sealed class SequencePlayer : IAnimations
    {
        private readonly IKept<IModel> models;
        private readonly IModels names;
        private readonly Clock clock;
        private readonly Choices choices;
        private readonly SequenceNumbers numbers;

        public SequencePlayer(
            IKept<IModel> models, IModels names, IGameTexts texts, Clock clock, Choices choices)
        {
            this.models = models;
            this.names = names;
            this.clock = clock;
            this.choices = choices;
            numbers = new SequenceNumbers(texts);
        }

        public IAnimationsRun Enter(Level level) =>
            new LevelAnimations(level, clock, new Repertoires(models, names), choices);

        public string NameOf(int number, char letter) => numbers.NameOf(number, letter);

        public int NumberOf(string sequence) => numbers.NumberOf(sequence);
    }
}

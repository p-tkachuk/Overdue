using Overdue.Animations;
using Overdue.Files;
using Overdue.Models;
using Overdue.Settings;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>Makes the part that the tests look at.</summary>
    internal static class AnimationsUnderTest
    {
        public static IAnimations Create(
            IKept<IModel> models, IModels names, IGameTexts texts, Clock clock, Choices choices) =>
            new SequencePlayer(models, names, texts, clock, choices);
    }
}

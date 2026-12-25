using System;
using Overdue.Chance;
using Overdue.Files;
using Overdue.Models;
using Overdue.Particles;
using Overdue.Pictures;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>Makes the part that the tests look at.</summary>
    internal static class ParticlesUnderTest
    {
        public static IParticles Create(
            IGameFiles files, IGameTexts texts, IKept<IModel> models, IModels names, IKept<Picture> pictures,
            Clock clock, Dice dice, Action<string> log) =>
            new ParticleMaker(files, texts, models, names, pictures, clock, dice, log);
    }
}

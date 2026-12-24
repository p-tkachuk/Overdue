using Overdue.Collision;
using Overdue.Files;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>Makes the part that the tests look at.</summary>
    internal static class LevelsUnderTest
    {
        public static IKinds Kinds(IGameFiles files) => new KindTable(files);

        public static ILevels Create(IKinds kinds, IModelLights lights) =>
            Create(kinds, lights, new MadeUpCollision());

        public static ILevels Create(IKinds kinds, IModelLights lights, ICollision collision) =>
            new LevelMaker(kinds, lights, new MadeUpWeathers(), collision);
    }
}

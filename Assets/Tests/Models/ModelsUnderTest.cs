using Overdue.Files;
using Overdue.Models;
using Overdue.Pictures;

namespace Overdue.Tests
{
    internal static class ModelsUnderTest
    {
        public static IModels Create(IGameFiles files, IGameTexts texts, IKept<Picture> pictures) =>
            new ModelFiles(files, texts, pictures);

        public static IModelLights CreateLights() => new ModelLights();
    }
}

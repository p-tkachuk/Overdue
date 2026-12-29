using System;
using Overdue.Battles;
using Overdue.Chance;
using Overdue.Files;
using Overdue.Parties;
using Overdue.Scenes;
using Overdue.Settings;
using Overdue.Sounds;

namespace Overdue.Tests
{
    /// <summary>Where the tests get what they check.</summary>
    internal static class DeedsUnderTest
    {
        public static IDeeds Make(
            IScenes scenes, IStage stage, IField field, IBlows blows, IFighterEffects effects, ITactician tactician,
            IBattleView view, IThings things, IGameRecords records, IGameTexts texts, ISounds sounds, Dice dice,
            IGameFiles files, Choices choices, Action<string> log) =>
            new BattleDeeds(
                scenes, stage, field, blows, effects, tactician, view, things, records, texts, sounds, dice, files,
                choices, log);
    }
}

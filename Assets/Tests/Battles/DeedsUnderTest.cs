using System;
using Overdue.Battles;
using Overdue.Chance;
using Overdue.Files;
using Overdue.Parties;
using Overdue.Scenes;

namespace Overdue.Tests
{
    /// <summary>Where the tests get what they check.</summary>
    internal static class DeedsUnderTest
    {
        public static IDeeds Make(
            IScenes scenes, IStage stage, IField field, IBlows blows, IFighterEffects effects, ITactician tactician,
            IBattleView view, IThings things, IGameRecords records, IGameTexts texts, Dice dice, Action<string> log) =>
            new BattleDeeds(
                scenes, stage, field, blows, effects, tactician, view, things, records, texts, dice, log);
    }
}

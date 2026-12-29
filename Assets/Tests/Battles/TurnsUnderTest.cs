using System;
using Overdue.Battles;
using Overdue.Files;
using Overdue.Settings;

namespace Overdue.Tests
{
    /// <summary>Where the tests get what they check.</summary>
    internal static class TurnsUnderTest
    {
        public static ITurns Make(
            IDeeds deeds, IBattleSpells spells, IFighterEffects effects, ITactician tactician, IStage stage,
            IFighters fighters, IBattleView view, IBattleFiles files, IGameTexts texts, Choices choices,
            Action<string> log) =>
            new BattleTurns(deeds, spells, effects, tactician, stage, fighters, view, files, texts, choices, log);
    }
}

using Overdue.Battles;
using Overdue.Files;
using Overdue.Mystech;
using Overdue.Parties;
using Overdue.Scenes;

namespace Overdue.Tests
{
    /// <summary>Where the tests get what they check.</summary>
    internal static class CastUnderTest
    {
        public static IBattleSpells Make(
            IScenes scenes, IField field, IBlows blows, IFighterEffects effects, ISpells spells, IDevices devices,
            IBugs bugs, IThings things, IGameRecords records, IBattleView view, IGameTexts texts, IGameFiles files) =>
            new BattleSpells(
                scenes, field, blows, effects, spells, devices, bugs, things, records, view, texts, files);
    }
}

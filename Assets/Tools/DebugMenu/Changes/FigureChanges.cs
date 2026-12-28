using Overdue.Parties;
using Overdue.Stories;
using Overdue.Tools.Flying;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>The figures of somebody with a record.</summary>
    internal sealed class FigureChanges
    {
        /// <summary>The most experience and the most of a bonus that the menu gives. The game has no such ends.</summary>
        public const int MOST_EXPERIENCE = 999_999_999;
        public const int MOST_BONUS = 999;

        // By this command of the dialogs the bars of a battle go to what there is now.
        private const string TELL_BARS = "updatebattlebars";

        private readonly PlayedStory play;

        public FigureChanges(PlayedStory play)
        {
            this.play = play;
            LastLevel = play.Members.LevelAt(int.MaxValue);
            FirstLevel = play.Members.LevelAt(0);
        }

        public int FirstLevel { get; }

        public int LastLevel { get; }

        public string SetLevel(Member member, long level)
        {
            if (play.IsInBattle)
            {
                return PlayedStory.NOT_IN_A_BATTLE;
            }

            play.Members.SetLevel(member, PlayedStory.Between(level, FirstLevel, LastLevel));
            return KeepQuiet(member);
        }

        /// <summary>Gives somebody so much experience, and the level that goes with it.</summary>
        public string SetExperience(Member member, long experience)
        {
            if (play.IsInBattle)
            {
                return PlayedStory.NOT_IN_A_BATTLE;
            }

            play.Members.Gain(member, PlayedStory.Between(experience, 0, MOST_EXPERIENCE) - member.Experience);
            return KeepQuiet(member);
        }

        /// <summary>Sets the hit points, to 1 at least.</summary>
        public string SetHealth(Member member, long health)
        {
            if (WhyDown(member) is string reason)
            {
                return reason;
            }

            member.Health = PlayedStory.Between(health, 1, (int)member.MostHealth);
            TellBars();
            return null;
        }

        public string SetNrg(Member member, long nrg)
        {
            if (member.MostNrg < 1f)
            {
                return $"{member.Name} wears nothing that holds NRG.";
            }

            play.Things.AddNrg(member, PlayedStory.Between(nrg, 0, (int)member.MostNrg) - member.Nrg);
            TellBars();
            return null;
        }

        public string SetShields(Member member, long shields)
        {
            if (play.IsInBattle)
            {
                return PlayedStory.NOT_IN_A_BATTLE;
            }

            play.Things.SetShields(member, PlayedStory.Between(shields, 0, member.MostShields));
            return null;
        }

        /// <summary>Why the menu cannot set the bouge of a character. Null when it can.</summary>
        public string WhyNoBouge(Member member) =>
            !play.IsInBattle || !play.Party.Members.Contains(member) ? "Only for the party in a battle."
            : member.MostBouge < 1f ? $"{member.Name} can have none."
            : null;

        public string SetBouge(Member member, long bouge)
        {
            if (WhyNoBouge(member) is string reason)
            {
                return reason;
            }

            member.Bouge = PlayedStory.Between(bouge, 0, (int)member.MostBouge);
            return null;
        }

        public string SetBodyBonus(Member member, long bonus)
        {
            member.BodyBonus = PlayedStory.Between(bonus, 0, MOST_BONUS);
            return null;
        }

        public string SetMindBonus(Member member, long bonus)
        {
            member.MindBonus = PlayedStory.Between(bonus, 0, MOST_BONUS);
            return null;
        }

        /// <summary>Gives somebody all hit points and all NRG, and outside of a battle all shields.</summary>
        public string Heal(Member member)
        {
            if (WhyDown(member) is string reason)
            {
                return reason;
            }

            member.Health = member.MostHealth;
            play.Things.AddNrg(member, member.MostNrg - member.Nrg);
            if (!play.IsInBattle)
            {
                play.Things.SetShields(member, member.MostShields);
            }

            TellBars();
            return null;
        }

        /// <summary>Does the same for everybody in the party, and says about whom it could not.</summary>
        public string HealParty()
        {
            string problem = null;
            foreach (Member member in play.Party.Members)
            {
                problem = Heal(member) ?? problem;
            }

            return problem;
        }

        /// <summary>What the figures come to, with all that is worn.</summary>
        public BattleFigures Totals(Member member) => play.Members.Figures(
            member.Attributes, member.BodyBonus, member.MindBonus, play.Things.EffectsOf(member));

        private string WhyDown(Member member) => play.IsInBattle && member.Health <= 0f
            ? $"{member.Name} is down, and the menu brings nobody back in a battle." : null;

        // The game tells of a new level, and a slider passes many.
        private static string KeepQuiet(Member member)
        {
            member.ToldLevel = member.Level;
            return null;
        }

        private void TellBars()
        {
            if (play.IsInBattle)
            {
                play.Commands.Run(new ToolCall(TELL_BARS));
            }
        }
    }
}

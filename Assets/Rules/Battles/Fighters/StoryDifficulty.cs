using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>How hard the player wants the game to be.</summary>
    internal static class StoryDifficulty
    {
        private const string VARIABLE = "anox_game_difficulty";
        private const double EASY = 1.0;
        private const double HARD = 3.0;

        // By what it multiplies the harm that somebody does.
        private const float PARTY_WHEN_EASY = 2f;
        private const float PARTY_WHEN_HARD = 0.8f;
        private const float OTHERS_WHEN_EASY = 0.5f;
        private const float OTHERS_WHEN_HARD = 1.2f;

        /// <summary>1 is easy, 3 is hard, all others are as usual.</summary>
        public static double Of(Story story) => story.Variables.Number(VARIABLE);

        /// <summary>By what it multiplies the harm that one of a side does.</summary>
        public static float HarmFactor(Story story, Side side)
        {
            bool isParty = side == Side.Party;
            double difficulty = Of(story);
            if (difficulty == EASY)
            {
                return isParty ? PARTY_WHEN_EASY : OTHERS_WHEN_EASY;
            }

            if (difficulty == HARD)
            {
                return isParty ? PARTY_WHEN_HARD : OTHERS_WHEN_HARD;
            }

            return 1f;
        }
    }
}

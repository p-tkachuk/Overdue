using Overdue.Holding;
using Overdue.Settings;
using Overdue.Stories;

namespace Overdue.Flow
{
    /// <summary>When the player may save.</summary>
    internal sealed class SaveRule
    {
        // Numbers of the story.
        private const string NOT_IN_PROGRESS = "anox_game_not_in_progress";
        private const string FORBIDDEN = "anox_no_save";
        private const string DIFFICULTY = "anox_game_difficulty";
        private const string AT_PLACE = "anox_using_timeminder";

        // A setting.
        private const string ANYWHERE = "u_savealways";

        private readonly ISettings settings;
        private readonly Holds holds;

        public SaveRule(ISettings settings, Holds holds)
        {
            this.settings = settings;
            this.holds = holds;
        }

        /// <summary>What <see cref="IFlow.WhyNotSave"/> says while there is a level.</summary>
        public SaveHindrance WhyNot(Variables numbers)
        {
            if (numbers.Number(NOT_IN_PROGRESS) == 1.0)
            {
                return SaveHindrance.NoGame;
            }

            if (holds.Of(Things.Leader) != Holder.Walking)
            {
                return SaveHindrance.LeaderHeld;
            }

            if (numbers.Number(FORBIDDEN) != 0.0)
            {
                return SaveHindrance.Forbidden;
            }

            bool needsPlace = numbers.Number(DIFFICULTY) > (double)Difficulty.Easy && settings.Number(ANYWHERE) == 0f;
            return needsPlace && numbers.Number(AT_PLACE) != 1.0 ? SaveHindrance.WrongPlace : SaveHindrance.None;
        }
    }
}

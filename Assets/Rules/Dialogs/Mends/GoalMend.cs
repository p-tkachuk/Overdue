using System.Collections.Generic;
using System.Linq;
using static Overdue.Dialogs.Written;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Mends goals that are never given, or stay open for ever because what they ask for was done before they were
    /// given.
    /// </summary>
    internal static class GoalMend
    {
        private const string GIVES = "add_quest", ENDS = "complete_quest";
        private const string VOTES = "Need To Know All Council Votes";
        private const int VOTES_THERE_ARE = 8;

        // The entries that give those goals, each by its bank and its number in it.
        private const int GATE = 125169, GIVES_THE_PARTS = 3;
        private const int SANTA = 192560, GIVES_PLACES = 3;
        private const int BRICKS = 127122, GIVES_CONRAD = 30;

        // And those that ask whether somebody has heard of him.
        private const int TENEMENTS = 104525;
        private static readonly int[] ASK_OF_CONRAD = { 38, 50 };

        // Those that Santa gives, each with what is set when its place has been found.
        private static readonly IReadOnlyList<(string Goal, string Found)> PLACES = new[]
        {
            ("Find Pillars", "foundpillars"), ("Find Bridge", "foundbridge"), ("Find Cliff", "foundcliff"),
        };

        public static void Apply(MendedFile file)
        {
            if (file.Is("onegate"))
            {
                // Four goals are parts of this one, and nobody gives it.
                file.Change(GATE, GIVES_THE_PARTS, one => one.Says(GIVES, "Retrieve Keystone")
                    ? new[] { Give("Find Detta"), one } : Just(one));
            }
            else if (file.Is("limbus"))
            {
                file.Change(SANTA, GIVES_PLACES, one => PLACES.Where(place => one.Says(GIVES, place.Goal))
                    .Select(place => If(Is(place.Found, Operator.Equal, 1), End(place.Goal))).Prepend(one));
            }
            else if (file.Is("bricksd"))
            {
                file.Change(BRICKS, GIVES_CONRAD, one => Just(one.Says(GIVES, "Know about Conrad")
                    ? If(Is("MET_CONRAD", Operator.Equal, 0), one) : one));
            }
            else if (file.Is("tenements"))
            {
                // Whoever was told to talk to him without having heard of him before has done so too.
                foreach (int number in ASK_OF_CONRAD)
                {
                    file.Change(TENEMENTS, number, one =>
                        Just(one.Kind == CommandKind.If && one.Expression.Compares("@knowConrad", Operator.Equal, 2)
                            ? one.With(one.Text, Is("@knowConrad", Operator.NotEqual, 1)) : one));
                }
            }
            else if (file.Is("votowne") || file.Is("republic"))
            {
                foreach (SwitchEntry entry in file.Switches.ToArray())
                {
                    if (entry.AllCommands().Any(one => one.Says(GIVES, VOTES) || VoteEndedBy(one) > 0))
                    {
                        file.Change(entry, NoteVotes);
                    }
                }
            }
        }

        // How each votes can be learnt before anybody asks for it.
        private static IEnumerable<SwitchCommand> NoteVotes(SwitchCommand command)
        {
            int vote = VoteEndedBy(command);
            return vote > 0 ? new[] { command, Set(KnownVote(vote), 1) }
                : command.Says(GIVES, VOTES)
                    ? Enumerable.Range(1, VOTES_THERE_ARE)
                        .Select(one => If(Is(KnownVote(one), Operator.Equal, 1), End(NameOfVote(one)))).Prepend(command)
                    : Just(command);
        }

        // 0 for a command that does something else.
        private static int VoteEndedBy(SwitchCommand command) => command.Says(ENDS)
            ? Enumerable.Range(1, VOTES_THERE_ARE).FirstOrDefault(one => command.Says(ENDS, NameOfVote(one))) : 0;

        private static string NameOfVote(int vote) => $"What is Proposition {vote} Vote";

        private static string KnownVote(int vote) => $"mended_vote_{vote}_known";

        private static SwitchCommand Give(string goal) => Line($"{GIVES} \"{goal}\"");

        private static SwitchCommand End(string goal) => Line($"{ENDS} \"{goal}\"");
    }
}

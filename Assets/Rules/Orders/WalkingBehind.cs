using System.Collections.Generic;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Settings;
using Overdue.Walks;

namespace Overdue.Orders
{
    /// <summary>
    /// Has people walk behind a leader, one after the other. The way behind him is kept for as long as somebody follows
    /// him, so it matters who is told first and who is stopped last.
    /// </summary>
    internal sealed class WalkingBehind
    {
        private const string SETTING = "cam_fardist";
        private const float LEAST = 96f;
        private const float TIMES = 1.5f;

        private readonly IWalksRun walks;
        private readonly ISettings settings;

        public WalkingBehind(IWalksRun walks, ISettings settings)
        {
            this.walks = walks;
            this.settings = settings;
        }

        /// <summary>
        /// Somebody begins to follow a leader, or does so anew. He drops all else, and is in his place with his next
        /// tick.
        /// </summary>
        /// <param name="place">1 for the first behind the leader, 2 for the second.</param>
        public void Begin(Entity who, Entity leader, int place)
        {
            if (IsBusy(who))
            {
                walks.Stop(who);
            }

            float setting = settings.Number(SETTING);
            walks.Follow(who, leader, place * (setting >= LEAST ? setting * TIMES : LEAST));
            who.LetGoOn();
        }

        /// <summary>All follow anew, on the way that the leader has come.</summary>
        /// <param name="others">In the order in which they are to walk.</param>
        public void LineUp(Entity leader, IReadOnlyList<Entity> others)
        {
            for (int index = 0; index < others.Count; index++)
            {
                Begin(others[index], leader, index + 1);
            }
        }

        /// <summary>All follow anew, on a way that is laid anew.</summary>
        public void LineUpAnew(Entity leader, IReadOnlyList<Entity> others)
        {
            foreach (Entity other in others)
            {
                walks.Stop(other);
            }

            LineUp(leader, others);
        }

        /// <summary>
        /// Another one leads from now on, and the others follow him on the way that the last leader has come. The last
        /// one follows too, also if he is none of the others: whoever has him leave frees him after this.
        /// </summary>
        public void PassLead(Entity last, Entity next, IReadOnlyList<Entity> others)
        {
            // First, while the new one still follows him: so the way passes on.
            Begin(last, next, 1);
            Free(next);
            LineUp(next, others);
        }

        /// <summary>
        /// Somebody follows nobody any more, and drops what he does: he stands, is in the way of others and is seen.
        /// Whether a dialog keeps him and whether he is hidden stay as they are.
        /// </summary>
        public void Free(Entity who)
        {
            walks.Stop(who);
            who.Stops = Stops.Box;
            who.Look.Blend = Blend.Covers;
            who.Look.Alpha = 1f;
        }

        /// <summary>He who leads people while the player walks others: they go through him.</summary>
        public void FreeToWait(Entity who)
        {
            Free(who);
            who.Stops = Stops.Nothing;
        }

        /// <summary>Somebody only stops following, if he does.</summary>
        public void EndFollowing(Entity who)
        {
            if (who.Walk?.Follows != null)
            {
                walks.Stop(who);
            }
        }

        /// <summary>
        /// Those who have begun to follow stand in their places at once, and nobody sees them go there.
        /// </summary>
        public void PutInPlace(IReadOnlyList<Entity> others)
        {
            foreach (Entity other in others)
            {
                walks.Tick(other);
                other.PutAt(other.Place, other.Angles);
            }
        }

        /// <summary>Whether somebody has something to do that comes before following.</summary>
        public static bool IsBusy(Entity who) =>
            who.Walk != null && (who.Walk.Errand != null || who.Walk.StandsUntil > 0);
    }
}

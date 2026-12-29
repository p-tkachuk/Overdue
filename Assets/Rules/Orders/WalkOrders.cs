using System;
using Overdue.Asking;
using Overdue.Levels;

namespace Overdue.Orders
{
    /// <summary>The commands that send somebody, or have somebody stand. The walks do all of it.</summary>
    internal sealed class WalkOrders
    {
        // How near somebody has to come, in units.
        private const float REACH_OF_PLACE = 32f;
        private const float REACH_OF_SOMEBODY = 24f;

        private const string FOLLOW_LEADER = "cam_anoxmariomode";
        private const string YES = "t";
        private const string NO = "f";

        private readonly ICommands dialogs;

        /// <param name="dialogs">The table with the command that has the view follow the leader.</param>
        public WalkOrders(ICommands dialogs) => this.dialogs = dialogs;

        public void AddTo(OrderBook book)
        {
            book.AddForSomebody("AI_WaitAndFace", WaitAndFace);
            book.AddForSomebody("AI_Wait", Wait);
            book.AddForSomebody("AI_SeekAndFace", SeekAndFace);
            book.AddForSomebody("AI_Seek", Seek);
            book.AddForSomebody("AI_SeekAndTouch", SeekAndTouch);
            book.AddForSomebody("AI_Path", GoAlong);
            book.AddForSomebody("AI_FollowRigid", Follow);
            book.AddForSomebody("AI_AvoidEnts", AvoidOthers);
            book.AddForSomebody("AI_NoEntCollision", PassAll);
            book.AddUnseen("AI_SnapMove");
        }

        private static void WaitAndFace(EnteredLevel level, Entity who, ICall call)
        {
            Entity faced = level.Named(call, 2);
            if (faced != null)
            {
                level.Walks.Stand(who, (float)call.Number(1), Heading.Between(who.Place, faced.Place));
            }
        }

        private static void Wait(EnteredLevel level, Entity who, ICall call)
        {
            float seconds = (float)call.Number(1);
            if (seconds < 0f)
            {
                level.Walks.Stop(who);
            }
            else
            {
                level.Walks.Stand(who, seconds);
            }
        }

        private void SeekAndFace(EnteredLevel level, Entity who, ICall call)
        {
            string name = call.Text(1);
            Entity place = level.Finder.NearestOfTargetname(name, who.Place);
            if (place == null)
            {
                level.Mistakes.Tell(call, "finds no place of the name", name);
                return;
            }

            float yaw = place.Angles.Y;
            if (call.Text(2).Length > 0)
            {
                Entity faced = level.Named(call, 2);
                if (faced == null)
                {
                    return;
                }

                yaw = Heading.Between(place.Place, faced.Place);
            }

            if (level.IsLeader(who))
            {
                dialogs.Run(new OwnCall(FOLLOW_LEADER, 1));
            }

            level.Walks.Send(
                who, new Errand { Place = place.Place, Reach = REACH_OF_PLACE, IsExact = true, Yaw = yaw });
        }

        private static void Seek(EnteredLevel level, Entity who, ICall call)
        {
            Entity sought = level.Named(call, 1);
            if (sought != null)
            {
                level.Walks.Send(who, new Errand { Place = sought.Place, Reach = REACH_OF_SOMEBODY }, isAtOnce: false);
            }
        }

        private static void SeekAndTouch(EnteredLevel level, Entity who, ICall call)
        {
            Entity sought = level.Named(call, 1);
            if (sought != null)
            {
                level.Walks.Send(who, new Errand { Place = sought.Place, After = sought });
            }
        }

        private static void GoAlong(EnteredLevel level, Entity who, ICall call)
        {
            string corner = call.Text(1);
            if (corner.Length > 0 && level.Walks.SendAlong(who, corner))
            {
                who.LetGo(Driver.Talk);
            }
            else
            {
                level.Mistakes.Tell(call, "finds no corner of the name", corner);
            }
        }

        // Whoever a dialog has made or holds would stand on where he is: like a path, following lets him go.
        private static void Follow(EnteredLevel level, Entity who, ICall call)
        {
            Entity first = level.Named(call, 1);
            if (first != null)
            {
                level.Walks.Follow(who, first, (float)call.Number(2));
                who.LetGoOn();
            }
        }

        private static void AvoidOthers(EnteredLevel level, Entity who, ICall call)
        {
            if (Begins(call, YES))
            {
                who.AvoidOthers();
            }
            else if (Begins(call, NO))
            {
                who.PassOthers();
            }
        }

        // A no does not take it back.
        private static void PassAll(EnteredLevel level, Entity who, ICall call)
        {
            if (Begins(call, YES))
            {
                who.PassOthers();
                who.PassFences();
            }
        }

        private static bool Begins(ICall call, string letter) =>
            call.Text(1).StartsWith(letter, StringComparison.OrdinalIgnoreCase);
    }
}

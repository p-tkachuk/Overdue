using System;
using System.Numerics;
using Overdue.Asking;
using Overdue.Levels;

namespace Overdue.Orders
{
    /// <summary>The commands that put and turn somebody, and that ask where somebody is.</summary>
    internal static class PlaceOrders
    {
        public static void AddTo(OrderBook book)
        {
            book.AddForSomebody("AI_SetXYZ", (level, who, call) => Put(level, who, call.Three(1), who.Angles));
            book.AddForSomebody("AI_SetZ", (level, who, call) =>
                Put(level, who, new Vector3(who.Place.X, who.Place.Y, (float)call.Number(1)), who.Angles));
            book.AddForSomebody("AI_SetPitch", (level, who, call) =>
                TurnWithView(level, who, new Vector3(AngleOf(call), who.Angles.Y, who.Angles.Z)));
            book.AddForSomebody("AI_SetYaw", (level, who, call) =>
                TurnWithView(level, who, new Vector3(who.Angles.X, AngleOf(call), who.Angles.Z)));
            book.AddForSomebody("AI_SetRoll", (level, who, call) =>
                Put(level, who, who.Place, new Vector3(who.Angles.X, who.Angles.Y, AngleOf(call))));
            book.AddForSomebody("ENT_InstantXYZ", (level, who, call) => who.PutAt(call.Three(1), who.Angles));
            book.AddForSomebody("ENT_InstantYPR", TurnAtOnce);

            book.AddForSomebody("AI_GetXYZ", (level, who, call) => call.AnswerThree(1, who.Place));
            book.AddForSomebody("AI_GetYaw", (level, who, call) => call.Answer(1, who.Angles.Y));
            book.AddForSomebody("AI_GetRoll", (level, who, call) => call.Answer(1, who.Angles.Z));
            book.Add("AI_GetPlayerLocation", AnswerLeader);

            AddDistance(book, "AI_Distance2d", (one, other) => Math.Sqrt(Distance.SquaredOverGround(one, other)));
            AddDistance(book, "AI_Distance3d", (one, other) => Math.Sqrt(Distance.SquaredInSpace(one, other)));
            AddDistance(book, "AI_DistanceSquared3d", Distance.SquaredInSpace);
        }

        // Dialogs move things in small steps, some of them in every frame, so each is drawn gliding from tick to tick.
        // The leader goes by frames, and one who was just made must not come flying from where that was.
        private static void Put(EnteredLevel level, Entity who, Vector3 place, Vector3 angles)
        {
            if (level.IsLeader(who))
            {
                who.StepTo(place, angles);
            }
            else if (level.Newcomers.Has(who))
            {
                who.PutAt(place, angles);
            }
            else
            {
                who.GlideTo(place, angles);
            }
        }

        private static void TurnWithView(EnteredLevel level, Entity who, Vector3 angles)
        {
            Put(level, who, who.Place, angles);
            if (level.IsLeader(who))
            {
                level.View.Center();
            }
        }

        // The line has the yaw before the pitch.
        private static void TurnAtOnce(EnteredLevel level, Entity who, ICall call)
        {
            Vector3 turn = call.Three(1);
            who.PutAt(who.Place, new Vector3(turn.Y, turn.X, turn.Z));
        }

        private static float AngleOf(ICall call) => Heading.Within(call.Number(1));

        private static void AnswerLeader(EnteredLevel level, ICall call)
        {
            Entity leader = level.Level.Leader;
            if (leader != null)
            {
                call.AnswerThree(0, leader.Place);
            }
        }

        private static void AddDistance(OrderBook book, string name, Func<Vector3, Vector3, double> measure) =>
            book.Add(name, (level, call) =>
            {
                Entity one = level.Finder.ByHandle(call.Number(1));
                Entity other = level.Finder.ByHandle(call.Number(2));
                if (one != null && other != null)
                {
                    call.Answer(0, measure(one.Place, other.Place));
                }
            });
    }
}

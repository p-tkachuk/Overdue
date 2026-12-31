using System.Numerics;
using Overdue.Asking;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Orders
{
    /// <summary>The commands that ask where things show in the picture, and put them where it shows a place.</summary>
    internal sealed class PictureOrders
    {
        // All sides of a box together are so many times the radius of the ball round it.
        private const float SIDES_TO_RADIUS = 6f;

        private const Matter STOPS_SIGHT = Matter.Solid | Matter.Window;

        private readonly Shown shown;
        private readonly Clock clock;

        public PictureOrders(Shown shown, Clock clock)
        {
            this.shown = shown;
            this.clock = clock;
        }

        public void AddTo(AimBook book)
        {
            book.Add("AI_GetViewForward", 3, (level, call) =>
                call.AnswerThree(0, new Ways(shown.Eye.Angles).Ahead));
            book.Add("AI_GetViewAngles", 3, AnswerAngles);
            book.AddForSomebody("AI_GetScreenXY", 4, AnswerPlace);
            book.AddForSomebody("AI_GetScreenSphere", 5, AnswerBall);
            book.AddForSomebody("ProjectEntity", 5, PutUnder);
        }

        private void AnswerAngles(AimedLevel level, ICall call)
        {
            Vector3 angles = shown.Eye.Angles;
            call.AnswerThree(0, new Vector3(angles.Y, angles.X, angles.Z));
        }

        private void AnswerPlace(AimedLevel level, Entity who, ICall call)
        {
            bool shows = new EyeView(shown.Eye).TryShow(Drawn(who), out Spot spot);
            if (shows)
            {
                call.Answer(1, spot.X);
                call.Answer(2, spot.Y);
            }

            call.AnswerYes(3, shows);
        }

        private void AnswerBall(AimedLevel level, Entity who, ICall call)
        {
            Vector3 middle = Drawn(who) + (who.Lowest + who.Highest) / 2f;
            bool shows = new EyeView(shown.Eye).TryShow(middle, out Spot spot);
            if (shows)
            {
                float radius = Vector3.Dot(who.Highest - who.Lowest, Vector3.One) / SIDES_TO_RADIUS;
                call.Answer(1, spot.X);
                call.Answer(2, spot.Y);
                call.Answer(3, radius * spot.Scale);
                call.Answer(5, Vector3.DistanceSquared(shown.Eye.Place, middle));
            }

            call.AnswerYes(4, shows);
        }

        private void PutUnder(AimedLevel level, Entity who, ICall call)
        {
            Vector3 from = shown.Eye.Place;
            Vector3 way = new EyeView(shown.Eye).Through(call.Number(1), call.Number(2)) * (float)call.Number(3);
            Meeting line = level.Level.Space.Move(
                from, from + way, Vector3.Zero, Vector3.Zero, new Obstacles(STOPS_SIGHT, STOPS_SIGHT));
            if (line.IsStopped)
            {
                // One unit off the side, and looking away from it.
                who.PutAt(line.Place + line.Normal, WholeAngles.Of(line.Normal));
            }
            else
            {
                who.PutAt(line.Place, Vector3.Zero);
            }

            call.AnswerYes(4, line.IsStopped);
        }

        // Between two ticks he is on his way from where he was at the last one.
        private Vector3 Drawn(Entity who) => Vector3.Lerp(who.PlaceBefore, who.PlaceNext, clock.Share);
    }
}

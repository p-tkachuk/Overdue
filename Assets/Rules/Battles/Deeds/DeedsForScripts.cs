using System.Linq;
using Overdue.Levels;
using Overdue.Scenes;

namespace Overdue.Battles
{
    /// <summary>What the scripts of scenes ask of a battle, and tell it.</summary>
    internal sealed class DeedsForScripts : ISceneFight
    {
        // Marks of a record.
        private const string NO_MOVE = "nomove", NO_TURN = "norotate";

        private readonly Battle battle;
        private readonly RunningDeeds deeds;
        private readonly DeedNumbers numbers;
        private readonly BlowRing ring;

        public DeedsForScripts(Battle battle, RunningDeeds deeds, DeedNumbers numbers, BlowRing ring)
        {
            this.battle = battle;
            this.deeds = deeds;
            this.numbers = numbers;
            this.ring = ring;
        }

        public Entity Find(int number, bool isWhoIsThere)
        {
            Spot spot = battle.SpotOf(number);
            if (spot != null)
            {
                return isWhoIsThere ? battle.At(spot)?.Body : spot.Entity;
            }

            Fighter who = battle.Fighters.FirstOrDefault(one => one.Number == number);
            return isWhoIsThere ? who?.Spot?.Entity : who?.Body;
        }

        public void ShowDamage()
        {
            // The numbers have waited for the ring, and this moment is only its end.
            if (!ring.PutOff())
            {
                numbers.Show();
            }
        }

        public void Spread(float speed) => ring.Spread(speed);

        public void Mark(Entity made)
        {
            RunningDeed coming = deeds.Last(one => one.Newcomer != null);
            if (coming != null)
            {
                coming.Newcomer.Body = made;
            }
        }

        public bool CanMove(Entity who) => !HasMark(who, NO_MOVE);

        public bool CanTurn(Entity who) => !HasMark(who, NO_TURN);

        private bool HasMark(Entity body, string mark) =>
            body != null && battle.Fighters.Any(one => one.Body == body && one.Record.Has(mark));
    }
}

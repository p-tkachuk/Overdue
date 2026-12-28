using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Holding;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>
    /// How the opening of a battle ends: the view and the music are the battle's, the party comes into it, and
    /// everybody is sent to his spot.
    /// </summary>
    internal sealed class OpeningEnd
    {
        // Where the party begins, by the places that Party.At counts.
        private static readonly IReadOnlyList<string> SPOTS = Array.AsReadOnly(new[] { "start1", "start2", "start3" });

        private readonly CourseFacts facts;
        private readonly TracksOfBattle tracks;
        private readonly Surprise surprise;
        private readonly ArrivalOfAll arrival;

        public OpeningEnd(CourseFacts facts, TracksOfBattle tracks, Surprise surprise)
        {
            this.facts = facts;
            this.tracks = tracks;
            this.surprise = surprise;
            arrival = new ArrivalOfAll(facts);
        }

        /// <summary>Asked once, while the opening is shown.</summary>
        public void End()
        {
            Battle battle = facts.Battle;
            battle.Phase = Phase.Arriving;
            TakeView();
            facts.Taken.PauseMusic();
            tracks.BeginFight();

            List<Fighter> others = battle.Fighters.ToList();
            List<(Fighter Who, Spot Spot)> all = BringParty();
            all.AddRange(others.Select(one =>
                (one, CourseNames.SpotOf(battle, one.Block.Word(BlockWords.SPOT_OF_FIGHTER)))));
            foreach (Fighter one in battle.Fighters)
            {
                facts.Pieces.Stage.Arm(one);
            }

            if (!SendOff(all) || !battle.Layout.Blocks.All(one => facts.Tell(one, BlockWords.STARTS)))
            {
                return;
            }

            facts.Pieces.Effects.Begin(battle, surprise);
            facts.Pieces.Screen.Begin(battle, facts.Course, facts.Story.Party);
            OrderParty();
            if (battle.Spots.All(TellOfWhoIsThere))
            {
                arrival.Await();
            }
        }

        private void TakeView()
        {
            Holder from = facts.Neighbours.Holds.Of(Things.View) == Holder.Talk ? Holder.Talk : Holder.Walking;
            facts.Pieces.View.Begin(facts.Battle, facts.Neighbours.Views[from]);
            facts.Taken.Take(Things.Pointer | Things.View);
        }

        private List<(Fighter Who, Spot Spot)> BringParty()
        {
            var brought = new List<(Fighter Who, Spot Spot)>();
            for (int place = 0; place < SPOTS.Count; place++)
            {
                Member member = facts.Story.Party.At(place);
                if (member == null)
                {
                    continue;
                }

                Spot spot = CourseNames.SpotOf(facts.Battle, SPOTS[place]);
                Fighter who = spot == null ? null : facts.Pieces.Fighters.Of(
                    member, CourseNames.NumberOfCharacter(facts.Battle, member.Name));
                if (who != null && facts.Pieces.Stage.Bring(who))
                {
                    facts.Battle.Fighters.Add(who);
                    brought.Add((who, spot));
                }
                else
                {
                    facts.Neighbours.Log($"{facts.Battle.Name}: {member.Name} takes no part, as there is no "
                        + (spot == null ? $"spot '{SPOTS[place]}'." : who == null ? "record of him." : "way there."));
                }
            }

            return brought;
        }

        // Whether the battle goes on behind that: whoever is there at once can have an entry run.
        private bool SendOff(List<(Fighter Who, Spot Spot)> all)
        {
            foreach ((Fighter who, Spot spot) in all)
            {
                // Such an entry can also have taken out one who was still to go.
                if (!facts.Battle.Fighters.Contains(who))
                {
                    continue;
                }

                who.Spot = spot;
                arrival.Send(who);
                if (facts.HasEnded)
                {
                    return false;
                }
            }

            return true;
        }

        private void OrderParty()
        {
            Battle battle = facts.Battle;
            foreach (Fighter one in facts.Party.OrderBy(one => battle.Spots.IndexOf(one.Spot)).ToList())
            {
                battle.Fighters.Remove(one);
                battle.Fighters.Add(one);
            }
        }

        private bool TellOfWhoIsThere(Spot spot)
        {
            Fighter who = facts.Battle.At(spot);
            return who == null || facts.Tell(
                spot.Block, who.Side == Side.Party ? BlockWords.PARTY_ARRIVES : BlockWords.OTHER_ARRIVES);
        }
    }
}

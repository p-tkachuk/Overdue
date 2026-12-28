using System;
using System.Linq;
using Overdue.Scenes;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>The scene that shows how a battle has ended, and over whom of the party it is played.</summary>
    internal sealed class EndScene
    {
        private const string VICTORY = "battle/win";
        private const string VICTORY_TRACK = "music/mp3/anoxwin.mp3";
        private const string LOSS = "battle/lose";
        private const string LOSS_TRACK = "music/mp3/anox_little_lose.mp3";

        private readonly CourseFacts facts;

        public EndScene(CourseFacts facts) => this.facts = facts;

        /// <param name="over">Null for nobody; then there is no scene.</param>
        /// <param name="then">Is run when the scene is over, which can be before this returns.</param>
        public void ShowVictory(Fighter over, Action then) => Show(VICTORY, VICTORY_TRACK, over, then);

        /// <param name="asked">
        /// For whom the player was choosing last. It can be somebody of another battle, or null: then chance says over
        /// whom it is played.
        /// </param>
        /// <param name="then">As for a victory.</param>
        public void ShowLoss(Fighter asked, Action then) =>
            Show(LOSS, LOSS_TRACK, facts.Party.Contains(asked) ? asked : Anybody(), then);

        private void Show(string script, string track, Fighter over, Action then)
        {
            if (over == null)
            {
                then();
                return;
            }

            facts.Neighbours.BattleMusic.Play(track, isLooped: false);
            facts.Neighbours.Scenes.Play(new SceneOrder(script)
            {
                Source = over.Body,
                Target = over.Body,
                Then = then,
            });
        }

        private Fighter Anybody()
        {
            // By their places in the party. When a dialog has taken all of them out of it, no throw would find one.
            Fighter[] places = Enumerable.Range(0, Party.MOST).Select(OfPlace).ToArray();
            if (places.All(one => one == null))
            {
                return null;
            }

            Fighter found = null;
            while (found == null)
            {
                found = places[facts.Neighbours.Dice.Below(places.Length)];
            }

            return found;
        }

        private Fighter OfPlace(int place)
        {
            Member member = facts.Story.Party.At(place);
            return member == null ? null : facts.Party.FirstOrDefault(one => one.Member == member);
        }
    }
}

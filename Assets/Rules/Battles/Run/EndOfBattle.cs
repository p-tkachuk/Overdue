using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Holding;
using Overdue.Parties;
using Overdue.Sounds;

namespace Overdue.Battles
{
    /// <summary>
    /// How a battle ends: all that goes on in it stops, its end is shown, and the party gets what it has won.
    /// </summary>
    internal sealed class EndOfBattle
    {
        private const string PAGES_TRACK = "Music/MP3/battlebooty/Battle_Booty.mp3";

        /// <summary>The number by which the dialogs know how the party has died, and what it is for a boss.</summary>
        private const string MANNER_OF_DEATH = "anox_manner_of_death";

        private const int BY_BOSS = 2;

        /// <summary>The entry that tells the player that the game is lost.</summary>
        private const string GAME_LOST = "986:1";

        private readonly CourseFacts facts;
        private readonly Action over;
        private readonly EndScene scene;
        private bool isStopped;
        private bool isOver;

        /// <param name="over">Is run once, when another battle can begin.</param>
        public EndOfBattle(CourseFacts facts, Action over)
        {
            this.facts = facts;
            this.over = over;
            scene = new EndScene(facts);
        }

        private IMusic Music => facts.Neighbours.BattleMusic;

        /// <summary>Asked once, and not when <see cref="GiveVictory"/> was.</summary>
        public void End(Outcome outcome)
        {
            if (outcome == Outcome.Won)
            {
                Win();
            }
            else if (outcome == Outcome.Ended)
            {
                EndAtOnce(BlockWords.WON);
            }
            else if (BlockWords.Has(facts.Arena, BlockWords.LOST_ON_PURPOSE))
            {
                EndAtOnce(BlockWords.LOST_ON_PURPOSE);
            }
            else
            {
                Lose();
            }
        }

        /// <summary>The party gets the money and the experience for those who still live.</summary>
        public void GiveVictory()
        {
            Battle battle = facts.Battle;
            foreach (Fighter one in battle.Fighters.Where(one => one.Side == Side.Enemy && !one.IsDead).ToList())
            {
                facts.Pieces.Fighters.Reward(facts.Story, battle, one);
            }

            foreach (Fighter one in facts.Party.Where(one => !one.IsDead).ToList())
            {
                facts.Neighbours.Members.Gain(one.Member, battle.Booty.Experience);
            }

            EndAtOnce(null);
        }

        /// <summary>The level is left: nothing is shown, and no entry runs.</summary>
        public void BreakOff()
        {
            facts.Battle.Phase = Phase.Closing;
            if (!isStopped)
            {
                Stop();
                ReleaseParty();
            }

            BeOver();
        }

        private void Win()
        {
            if (!Close())
            {
                return;
            }

            // Whoever is let go is no longer dead, and has no shields.
            Fighter cheering = facts.Party.FirstOrDefault(one => !one.IsDead || one.Member.Shields > 0);
            ReleaseParty();
            scene.ShowVictory(facts.Battle.Bosses == 0 ? null : cheering, WhileNotOver(OpenPages));
        }

        private void Lose()
        {
            Fighter asked = facts.Pieces.Choice.Asked;
            if (facts.Battle.Bosses >= 0)
            {
                facts.Neighbours.Dialogs.Set(MANNER_OF_DEATH, BY_BOSS);
            }

            if (Close())
            {
                ReleaseParty();
                scene.ShowLoss(asked, WhileNotOver(LoseGame));
            }
        }

        /// <param name="entry">The word of the arena whose entry is run last; null for none.</param>
        private void EndAtOnce(string entry)
        {
            if (!Close())
            {
                return;
            }

            ReleaseParty();
            BeOver();
            facts.Neighbours.Orders.LineUp();
            facts.Taken.LetGo(Things.Keys | Things.Pointer | Things.Leader);
            NoteAsFought();
            LoseThings();
            facts.Pieces.Fighters.Share(facts.Story, facts.Battle, Outcome.Ended);
            if (entry != null)
            {
                facts.Tell(facts.Arena, entry);
            }
        }

        // Whether the level is still there behind the entry that is run here.
        private bool Close()
        {
            Music.End();
            facts.Battle.Phase = Phase.Closing;
            facts.Tell(facts.Arena, BlockWords.BATTLE_CLOSES);
            if (isOver)
            {
                return false;
            }

            Stop();
            return true;
        }

        private void Stop()
        {
            isStopped = true;
            facts.Pieces.Deeds.Stop();
            facts.Pieces.Spells.Stop();
            facts.Pieces.View.End();
            facts.Taken.LetGo(Things.View);
            facts.Battle.Stops = 1;
            facts.Battle.Choosing = null;
            facts.Battle.Waiting.Clear();
        }

        private void ReleaseParty()
        {
            foreach (Fighter one in facts.Party.ToList())
            {
                facts.Pieces.Fighters.Release(one);
            }
        }

        // The party does not line up here, as it does not when the level is left.
        private void BeOver()
        {
            isOver = true;
            facts.Pieces.Deeds.End();
            facts.Pieces.Stage.End();
            facts.Pieces.Commands.Take(null, null);
            over();
        }

        // A scene can come to its end when the level was left already.
        private Action WhileNotOver(Action then) => () =>
        {
            if (!isOver)
            {
                then();
            }
        };

        private void OpenPages()
        {
            BeOver();
            facts.Neighbours.Orders.LineUp();
            NoteAsFought();
            Music.End();
            Music.Play(PAGES_TRACK);
            facts.Pieces.Results.Open(facts.Battle, facts.Story.Party, GoOnBehindPages);
            facts.Pieces.Fighters.Share(facts.Story, facts.Battle, Outcome.Won);
        }

        private void GoOnBehindPages()
        {
            if (facts.Taken.IsLevelLeft)
            {
                return;
            }

            Music.End();
            facts.Taken.ResumeMusic();
            facts.Taken.LetGo(Things.Keys | Things.Pointer | Things.Leader);
            facts.Tell(facts.Arena, BlockWords.WON);
        }

        // The leader stays held, and the level's music paused, until the level is left.
        private void LoseGame()
        {
            BeOver();
            facts.Neighbours.Orders.LineUp();
            facts.Taken.LetGo(Things.Keys | Things.Pointer);
            facts.Pieces.Fighters.Share(facts.Story, facts.Battle, Outcome.Lost);
            facts.Neighbours.Dialogs.Run(GAME_LOST);
        }

        private void NoteAsFought()
        {
            string name = facts.Battle.Name;
            if (!facts.Story.Fought.Any(one => CourseNames.IsSame(one.Name, name)))
            {
                facts.Story.Fought.Add(
                    new Stories.FoughtBattle(name, BlockWords.Has(facts.Arena, BlockWords.REPEATED)));
            }
        }

        private void LoseThings()
        {
            IList<Drop> drops = facts.Battle.Booty.Drops;
            for (int index = 0; index < drops.Count; index++)
            {
                drops[index] = new Drop(drops[index].Money);
            }
        }
    }
}

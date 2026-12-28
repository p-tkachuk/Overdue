using System;
using System.Globalization;
using System.Linq;
using Overdue.Basics;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>
    /// The battles of one level: which one goes on, and what is left to do when the level is left. It has one at a
    /// time.
    /// </summary>
    internal sealed class LevelBattles : IBattlesRun
    {
        private const string PARTY_SURPRISES = "preemptive";
        private const string ENEMIES_SURPRISE = "ambush";
        private const double MILLISECONDS = 1000.0;

        private readonly CourseNeighbours neighbours;
        private readonly TakenFromLevel taken;
        private CourseOfBattle course;

        // What was played in the battle beyond the last whole millisecond.
        private double playedBeyond;

        public LevelBattles(CourseNeighbours neighbours)
        {
            this.neighbours = neighbours;
            taken = new TakenFromLevel(neighbours.Holds, neighbours.LevelMusic);
        }

        public Battle Current => course?.Battle;

        public bool Begin(string words)
        {
            if (taken.IsLevelLeft)
            {
                return false;
            }

            string[] parts = words.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            int number = parts.Length > 0 ? (int)LeadingNumber.Of(parts[0]) : 0;
            string mapName = neighbours.Level.Map.Name;
            string name = mapName + number.ToString(CultureInfo.InvariantCulture);
            if (course != null || neighbours.Pieces.Results.IsOpen)
            {
                neighbours.Log($"The battle {name} does not begin, as another one is not over yet.");
                return false;
            }

            if (neighbours.Story.Fought.Any(one => CourseNames.IsSame(one.Name, name)))
            {
                return false;
            }

            BattleLayout layout = neighbours.Pieces.Files.Layout(mapName, number);
            if (layout == null)
            {
                neighbours.Log($"There is no battle {name}.");
                return false;
            }

            playedBeyond = 0.0;
            course = new CourseOfBattle(
                new Battle(name, neighbours.Level, layout), neighbours, taken, SurpriseOf(parts), () => course = null);
            course.Begin();
            return true;
        }

        public void Tick()
        {
            Battle battle = Current;
            if (battle == null)
            {
                return;
            }

            neighbours.Pieces.Stage.Tick();
            if (IsFought(battle))
            {
                neighbours.Pieces.Turns.Tick();
            }
        }

        public void Frame()
        {
            Battle battle = Current;
            if (battle == null || !IsFought(battle))
            {
                return;
            }

            float seconds = neighbours.Clock.Seconds;
            if (!battle.IsStill)
            {
                Count(seconds);
            }

            neighbours.Pieces.Turns.Frame(seconds);
            if (IsFought(battle))
            {
                neighbours.Pieces.View.Frame(seconds);
            }
        }

        public void Leave()
        {
            if (taken.IsLevelLeft)
            {
                return;
            }

            course?.BreakOff();
            if (neighbours.Pieces.Results.IsOpen)
            {
                neighbours.Pieces.Results.Close();
            }

            neighbours.BattleMusic.End();
            taken.LeaveLevel();
            foreach (Stories.FoughtBattle repeated in neighbours.Story.Fought.Where(one => one.IsRepeated).ToList())
            {
                neighbours.Story.Fought.Remove(repeated);
            }
        }

        private static bool IsFought(Battle battle) => battle.Phase == Phase.Arriving || battle.Phase == Phase.Fighting;

        private static Surprise SurpriseOf(string[] parts)
        {
            string word = parts.Length > 1 ? parts[1] : null;
            return CourseNames.IsSame(word, PARTY_SURPRISES) ? Surprise.ByParty
                : CourseNames.IsSame(word, ENEMIES_SURPRISE) ? Surprise.ByEnemies
                : Surprise.None;
        }

        private void Count(float seconds)
        {
            playedBeyond += seconds * MILLISECONDS;
            long whole = (long)playedBeyond;
            neighbours.Story.PlayedInBattles += whole;
            playedBeyond -= whole;
        }
    }
}

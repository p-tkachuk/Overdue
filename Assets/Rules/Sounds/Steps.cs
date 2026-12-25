using System.Numerics;
using Overdue.Animations;
using Overdue.Chance;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Showing;

namespace Overdue.Sounds
{
    /// <summary>How the leader is heard as he walks.</summary>
    internal sealed class Steps
    {
        private const float VOLUME = 0.4f;
        private const float ATTENUATION = 2f;

        // How far below him the floor may be.
        private const float BELOW = 8f;

        // One recording in so many is the rare one, and the others take turns by chance.
        private const int RARITY = 10;

        private const float HALF_OF_ROUND = 0.5f;
        private const Matter GROUND = Matter.Solid | Matter.Window | Matter.PlayerFence;

        private readonly ActiveSounds sounds;
        private readonly Volumes volumes;
        private readonly Floors floors;
        private readonly Dice dice;

        // The kind of floor that he was on last; null when that sounds like none, and at first.
        private string floor;

        // Which half of a round a foot was heard in last; null before the first step.
        private bool? wasSecondHalf;

        // What one is heard with who does not step; null while there is nothing.
        private ActiveSound roll;

        public Steps(ActiveSounds sounds, Volumes volumes, Floors floors, Dice dice)
        {
            this.sounds = sounds;
            this.volumes = volumes;
            this.floors = floors;
            this.dice = dice;
        }

        public void Leave()
        {
            floor = null;
            wasSecondHalf = null;
            roll = null;
        }

        public void Frame(Level level, IAnimationsRun animations)
        {
            Entity leader = level.Leader;
            float share = 0f;
            bool isHeard = leader != null && volumes.HasSteps && animations.IsWalking(leader, out share);
            string rolling = isHeard ? StepNames.RollOf(leader) : null;
            Roll(leader, rolling);
            if (leader != null && level.Space != null)
            {
                Look(level.Space, leader);
            }

            bool isSecondHalf = share >= HALF_OF_ROUND;
            if (isHeard && rolling == null && isSecondHalf != wasSecondHalf)
            {
                wasSecondHalf = isSecondHalf;
                bool isRare = dice.Below(RARITY) == 0;
                bool isFirst = dice.Below(2) == 0;
                Begin(StepNames.Recording(floor ?? StepNames.Of(leader), isRare, isFirst), leader, false);
            }
        }

        // Sees to it that nobody but this one is heard rolling, and he with this name; null for no one.
        private void Roll(Entity leader, string name)
        {
            if (roll != null && (name == null || roll.Cue.Source != leader || !roll.IsCalled(name)))
            {
                roll.End();
                roll = null;
            }

            if (name != null && (roll == null || roll.IsOver))
            {
                roll = Begin(name, leader, true);
            }
        }

        // What is under him now. An invisible floor and none at all leave it as it was.
        private void Look(ISpace space, Entity leader)
        {
            Vector3 below = leader.Place - Vector3.UnitZ * BELOW;
            string picture = space.Move(
                leader.Place, below, leader.Lowest, leader.Highest, new Obstacles(GROUND, GROUND, leader)).Picture;
            if (!string.IsNullOrEmpty(picture))
            {
                floor = floors.KindOf(picture);
            }
        }

        private ActiveSound Begin(string name, Entity leader, bool isLooped) =>
            sounds.Begin(new SoundCue(name, leader, VOLUME, ATTENUATION, isLooped: isLooped));
    }
}

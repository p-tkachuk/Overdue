using Overdue.Settings;

namespace Overdue.Leading
{
    /// <summary>Reads from the held buttons and the console's variables what the player wants.</summary>
    internal sealed class Buttons
    {
        private const string FORWARD_SPEED = "cl_forwardspeed";
        private const string SIDE_SPEED = "cl_sidespeed";
        private const string RUNS = "cl_run";

        // What they are at first: how fast he walks, and that he runs unless a key is held.
        private const string WALKING = "80";
        private const string YES = "1";

        // How many times as fast running is as walking.
        private const float RUNNING = 3f;

        // How far the ways that two neighbouring keys stand for lie apart, and the way back, in degrees.
        private const float SIDEWAYS = 90f;
        private const float BACKWARDS = 180f;

        private readonly IKeys keys;
        private readonly ISettings settings;

        public Buttons(IKeys keys, ISettings settings)
        {
            this.keys = keys;
            this.settings = settings;
            settings.Add(FORWARD_SPEED, WALKING);
            settings.Add(SIDE_SPEED, WALKING);
            settings.Add(RUNS, YES);
        }

        /// <summary>
        /// What is held now. With two opposite keys at once he goes where the player looks, whatever else is held, but
        /// nowhere with the two for the sides alone.
        /// </summary>
        public Wish Read()
        {
            bool isForward = IsHeld("forward");
            bool isBack = IsHeld("back");
            bool isLeft = IsHeld("moveleft");
            bool isRight = IsHeld("moveright");
            if (!isForward && !isBack && !isLeft && !isRight)
            {
                return default;
            }

            int aside = isLeft == isRight ? 0 : isLeft ? 1 : -1;
            bool hasWay = isForward || isBack || aside != 0;
            bool areOpposite = (isForward && isBack) || (isLeft && isRight);
            float turn = areOpposite ? 0f
                : isForward ? aside * SIDEWAYS / 2f
                : isBack ? BACKWARDS - aside * SIDEWAYS / 2f
                : aside * SIDEWAYS;
            float speed = settings.Number(isLeft || isRight ? SIDE_SPEED : FORWARD_SPEED);
            bool isRunning = settings.Number(RUNS) != 0f != IsHeld("speed");
            return new Wish(true, hasWay, turn, isRunning ? speed * RUNNING : speed);
        }

        private bool IsHeld(string button) => keys.Button(button).IsHeld;
    }

    /// <summary>What the held keys say in one frame.</summary>
    internal readonly struct Wish
    {
        public Wish(bool isHeld, bool hasWay, float turn, float speed)
        {
            IsHeld = isHeld;
            HasWay = hasWay;
            Turn = turn;
            Speed = speed;
        }

        /// <summary>Whether a movement key is held at all, also when they cancel out.</summary>
        public bool IsHeld { get; }

        /// <summary>Whether they say a way to go.</summary>
        public bool HasWay { get; }

        /// <summary>That way, in degrees to the left of where the player looks.</summary>
        public float Turn { get; }

        /// <summary>How fast he is to go, in units a second.</summary>
        public float Speed { get; }
    }
}

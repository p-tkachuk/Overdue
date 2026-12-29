using System;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Settings;

namespace Overdue.Animations
{
    /// <summary>What somebody plays of whom nobody has asked for anything: it goes by how he moves.</summary>
    internal sealed class ByMovement
    {
        private const string WALK_WORD = "default_walk";
        private const string WALK = "walk_";
        private const string USUAL_WALK = "walk_a";
        private const string BILLBOARD = "Billboard";

        // How many rounds of the walk that begins from standing are as far as one of walking.
        private const double ROUNDS_FROM_STANDING = 6.5;

        private readonly Entity entity;
        private readonly Playback playback;
        private readonly Bearing bearing;
        private readonly Choices choices;

        // The name for walking forwards.
        private readonly string walk;

        private Repertoire repertoire;
        private Sequence? forwards;
        private Line line;

        // Whether he began to walk from standing, or from a run that his model does not have.
        private bool isFromStanding;

        // How much of a round he has walked or run, from 0 to 1.
        private double steps;

        // His own as it was last asked for, and what the model has for it.
        private string own;
        private Sequence ownSequence;

        public ByMovement(Entity entity, Playback playback, Bearing bearing, Choices choices)
        {
            this.entity = entity;
            this.playback = playback;
            this.bearing = bearing;
            this.choices = choices;
            walk = entity.Words != null && entity.Words.TryGetValue(WALK_WORD, out string letter) && letter.Length > 0
                ? WALK + letter[0]
                : USUAL_WALK;
        }

        /// <summary>Whether he walked or ran in the last frame that he played.</summary>
        public bool IsWalking => line is Line.Forwards or Line.Backwards or Line.Running;

        /// <summary>How much of a round he has gone since he began to; 0 when he does not.</summary>
        public float Steps
        {
            get
            {
                float share = IsWalking ? (float)steps : 0f;
                return share < 1f ? share : 0f;
            }
        }

        private bool ShowsFromStanding =>
            line == Line.Forwards && isFromStanding && repertoire.FromStanding != null;

        /// <summary>He has another model, or his first one.</summary>
        public void Take(Repertoire repertoire)
        {
            this.repertoire = repertoire;
            forwards = repertoire.Find(walk);
            ownSequence = repertoire.Find(own) ?? Repertoire.FirstFrame;
        }

        /// <summary>
        /// What he shows as he comes to go by how he moves. That is only known from the next frame on, so he stands.
        /// </summary>
        /// <param name="isNew">Whether he did not do before what he was asked for.</param>
        public void Begin(bool isNew)
        {
            line = bearing.Begin(isNew);
            Show(0, 0, 0);
        }

        /// <summary>Shows what he does with another model, while the time stands still.</summary>
        public void ShowAgain() => Show(0, 0, 0);

        /// <summary>Goes on by a frame.</summary>
        public void Play(Track track, double seconds)
        {
            Line before = line;
            line = bearing.Read(track, seconds, out double way, out double round);
            if (line == Line.Running && repertoire.Run == null && forwards != null && choices.MendsQuests)
            {
                // In the game he glides along as he stands.
                line = Line.Forwards;
                round = bearing.Gait;
            }

            if (line != before)
            {
                steps = 0;
                isFromStanding = before is Line.Standing or Line.Turning
                    || (before == Line.Running && repertoire.Run == null);
            }

            if (IsWalking)
            {
                steps += way / round;
                steps -= Math.Floor(steps);
            }

            Show(seconds, way, round);
        }

        private void Show(double seconds, double way, double round)
        {
            double byTime = seconds * Sequence.PACE;
            bool isByTime = line is Line.Unknown or Line.Standing or Line.Turning or Line.Falling;
            if (FindSequence() is Sequence sequence)
            {
                double frames = isByTime ? byTime : RoundsOf(way, round) * sequence.Count;
                // The feet of one who walks are to be where his steps are heard.
                Show(sequence, seconds, frames, IsWalking);
            }
            else
            {
                Show(FindOwn(), seconds, isByTime || IsMovingBillboard() ? byTime : way, false);
            }
        }

        private void Show(Sequence sequence, double seconds, double frames, bool keepsUp)
        {
            if (!playback.GoesRound(sequence))
            {
                playback.GoRound(sequence);
            }

            playback.GoOn(seconds, frames, keepsUp);
        }

        // How many rounds of what he shows as he walks or runs a way is; none for one who does not.
        private double RoundsOf(double way, double round)
        {
            double rounds = IsWalking && round > 0 ? way / round : 0;
            return ShowsFromStanding ? rounds * ROUNDS_FROM_STANDING : rounds;
        }

        // What his model has for what he does; null when that is his own.
        private Sequence? FindSequence()
        {
            switch (line)
            {
                case Line.Turning:
                    return repertoire.Turn;
                case Line.Forwards:
                    return ShowsFromStanding ? repertoire.FromStanding : forwards;
                case Line.Backwards:
                    return repertoire.Backwards;
                case Line.Running:
                    return repertoire.Run;
                case Line.Gliding:
                    return FirstOf(forwards);
                case Line.GlidingBackwards:
                    return FirstOf(repertoire.Backwards);
                case Line.Falling:
                    return repertoire.Jump ?? Repertoire.FirstFrame;
                default:
                    return null;
            }
        }

        private Sequence FindOwn()
        {
            if (entity.Animation.Own != own)
            {
                own = entity.Animation.Own;
                ownSequence = repertoire.Find(own) ?? Repertoire.FirstFrame;
            }

            return ownSequence;
        }

        private static Sequence? FirstOf(Sequence? sequence) =>
            sequence is Sequence all ? new Sequence(all.Name, all.First, 1) : (Sequence?)null;

        private bool IsMovingBillboard() =>
            choices.HasMovingBillboards && entity.Kind?.Description != null
            && entity.Kind.Description.EndsWith(BILLBOARD, StringComparison.Ordinal);
    }
}

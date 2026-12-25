using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Animations
{
    /// <summary>
    /// What somebody plays who was asked for something: one after the other, and his own when all is over.
    /// </summary>
    internal sealed class ByRequest
    {
        private readonly Animation animation;
        private readonly Playback playback;

        // The state of what he was asked for that he plays by.
        private int changes;

        // Whether all is over and he loops his own, and which that was when it began.
        private bool isOwn;
        private string own;

        // What he plays, when it is not his own.
        private ActKind kind;

        public ByRequest(Animation animation, Playback playback)
        {
            this.animation = animation;
            this.playback = playback;
        }

        /// <summary>What he does as he comes to it from something else, or is new.</summary>
        public void Begin(Repertoire repertoire)
        {
            while (animation.Asked.Count > 0 && !TryPlay(animation.Asked[0], repertoire))
            {
                animation.Finish();
            }

            isOwn = animation.Asked.Count == 0;
            if (isOwn)
            {
                own = animation.Own;
                LoopOwn(repertoire);
            }

            changes = animation.Changes;
        }

        /// <summary>Goes on with the same thing in another model, from its beginning.</summary>
        public void BeginAgain(Repertoire repertoire)
        {
            if (isOwn && changes == animation.Changes)
            {
                LoopOwn(repertoire);
            }
            else
            {
                Begin(repertoire);
            }
        }

        /// <summary>Goes on by a frame, and to the next thing as often as one is over.</summary>
        public void Play(Repertoire repertoire, double seconds)
        {
            if (changes != animation.Changes)
            {
                Begin(repertoire);
            }

            playback.GoOn(seconds, seconds * Sequence.PACE);
            while (!isOwn && kind == ActKind.Once && playback.IsOver(out double left))
            {
                animation.Finish();
                Begin(repertoire);
                playback.GoOn(left, left * Sequence.PACE);
            }
        }

        /// <summary>For one without a model: what is to be played once is over at once.</summary>
        public static void SkipWhatIsPlayedOnce(Animation animation)
        {
            while (animation.Asked.Count > 0 && animation.Asked[0].Kind == ActKind.Once)
            {
                animation.Finish();
            }
        }

        private void LoopOwn(Repertoire repertoire) => playback.GoRound(repertoire.Find(own) ?? Repertoire.FirstFrame);

        // False when the model has nothing for it.
        private bool TryPlay(Act act, Repertoire repertoire)
        {
            kind = act.Kind;
            if (kind == ActKind.Frame && act.Sequence == null)
            {
                playback.Keep(act.Frame);
                return true;
            }

            if (!(repertoire.Find(act.Sequence) is Sequence sequence))
            {
                return false;
            }

            switch (kind)
            {
                case ActKind.Loop:
                    playback.GoRound(sequence);
                    break;
                case ActKind.Frame:
                    playback.Keep(sequence.First + act.Frame);
                    break;
                default:
                    playback.GoThrough(sequence);
                    break;
            }

            return true;
        }
    }
}

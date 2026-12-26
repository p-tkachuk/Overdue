using Overdue.Dialogs;
using Overdue.Holding;
using Overdue.Levels;

namespace Overdue.Talks
{
    /// <summary>
    /// What changes for people in one level as windows open and close in which they talk. It is all in their records;
    /// what they do about it is for the ticks (<see cref="TalkTicks"/>).
    /// </summary>
    internal sealed class LevelTalks
    {
        // 3 seconds.
        private const long TICKS_OF_WATCHING = 30;

        private const string OWN_SEQUENCE = "default_anim";

        private readonly Level level;
        private readonly Holds holds;
        private readonly Names names;

        public LevelTalks(Level level, Holds holds, Names names)
        {
            this.level = level;
            this.holds = holds;
            this.names = names;
        }

        /// <summary>Goes on with what a save had: the player does not walk a leader who talks.</summary>
        public void GoOn()
        {
            if (IsTalking(level.Leader))
            {
                holds.Take(Holder.Talk, Things.Leader);
            }
        }

        /// <summary>
        /// A window opens: the two talk with each other, if both are there and can, and then each plays something.
        /// </summary>
        public void Begin(WindowTalk window)
        {
            Entity speaker = names.Find(window.Speaker);
            Entity listener = names.Find(window.Listener);
            if (People.CanTurn(speaker, level) && People.CanTurn(listener, level))
            {
                Join(speaker, listener, window);
            }

            Play(window);
        }

        /// <summary>The window closes: if one of the two talks, it is over for both.</summary>
        public void End(WindowTalk window)
        {
            Entity speaker = names.Find(window.Speaker);
            Entity listener = names.Find(window.Listener);
            if (IsTalking(speaker) || IsTalking(listener))
            {
                Release(speaker, listener, listener);
                Release(listener, speaker, listener);
            }
            else
            {
                LookAway(speaker);
                LookAway(listener);
            }

            // Also one who loops something of his own: he looks the same as he stands, but can walk away in his gait.
            speaker?.Animation.Clear();
        }

        /// <summary>Ends the talk of one alone, or has him stay as he is if his talk is over.</summary>
        public void Stop(string name)
        {
            Entity who = names.FindByShortNameFirst(name);
            if (!People.CanTurn(who, level))
            {
                return;
            }

            if (IsTalking(who))
            {
                Release(who, who, who);
            }
            else
            {
                LookAway(who);
            }
        }

        private static bool IsTalking(Entity who) => who?.Talk != null && who.Talk.IsTalking;

        private static bool IsWith(Entity who, Entity other) => who.Talk != null && who.Talk.With == other;

        private static void LookAway(Entity who)
        {
            if (who?.Talk != null)
            {
                who.Talk.WatchesUntil = 0;
            }
        }

        private void Join(Entity speaker, Entity listener, WindowTalk window)
        {
            bool wereTogether = IsWith(speaker, listener) && IsWith(listener, speaker);
            TalkState ofSpeaker = Open(speaker, listener);
            TalkState ofListener = Open(listener, speaker);
            if (window.SpeakerTurns)
            {
                // A slip of the game: of two who were together already the wrong one turns.
                TalkState ofWhoTurns = wereTogether ? ofListener : ofSpeaker;
                ofWhoTurns.Turns = true;
            }
            else
            {
                ofSpeaker.Stays = true;
            }

            if (window.ListenerTurns)
            {
                ofListener.Turns = true;
            }
            else
            {
                ofListener.Stays = true;
            }
        }

        // Whether he turns or was to stay is kept from the window before.
        private TalkState Open(Entity who, Entity other)
        {
            TalkState talk = who.Talk ??= new TalkState();
            talk.With = other;
            talk.IsTalking = true;
            talk.WatchesUntil = 0;
            talk.TurnsBack = false;
            if (who == level.Leader)
            {
                holds.Take(Holder.Talk, Things.Leader);
            }

            return talk;
        }

        private void Play(WindowTalk window)
        {
            if (!string.IsNullOrEmpty(window.SpeakerAnimation))
            {
                Entity speaker = names.FindWhoPlays(window.Speaker);
                if (speaker == null)
                {
                    return;
                }

                speaker.Animation.Ask(new Act(window.SpeakerAnimation, ActKind.Once, isAtOnce: false));
            }

            if (!string.IsNullOrEmpty(window.ListenerAnimation))
            {
                Entity listener = names.FindWhoPlays(window.Listener);
                listener?.Animation.Ask(new Act(window.ListenerAnimation, ActKind.Once, isAtOnce: false));
            }
        }

        // The talk is over for one of the two, whether he was in it or not. Each of them can be nobody or a thing.
        private void Release(Entity who, Entity other, Entity listener)
        {
            if (!People.CanTurn(who, level))
            {
                return;
            }

            if (who == level.Leader)
            {
                // No tick comes to him any more, so he is let go here.
                who.Talk = null;
                who.LetGo(Driver.Talk);
                who.Animation.Clear();
                holds.LetGo(Holder.Talk, Things.Leader);
                return;
            }

            PlayOwn(who);
            TalkState talk = who.Talk ??= new TalkState();
            if (!talk.Stays && other != null && other == level.Leader)
            {
                talk.WatchesUntil = level.Ticks + TICKS_OF_WATCHING;
            }
            else if (!People.HasWay(listener))
            {
                talk.TurnsBack = true;
            }

            talk.IsTalking = false;
            talk.Stays = false;
        }

        private static void PlayOwn(Entity who)
        {
            string sequence = People.Word(who, OWN_SEQUENCE);
            if (sequence.Length > 0)
            {
                who.Animation.TakeAsOwn(sequence);
            }
            else
            {
                who.Animation.Clear();
            }
        }
    }
}

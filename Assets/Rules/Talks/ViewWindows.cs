using System;
using Overdue.Dialogs;
using Overdue.Levels;

namespace Overdue.Talks
{
    /// <summary>
    /// Fills in what a window leaves out of the view that it wants: from the kind that it names, from who talks in it,
    /// and from whom the player has chosen.
    /// </summary>
    internal sealed class ViewWindows
    {
        // In a talk it stands for the one whom the player has chosen.
        private const string CHOSEN = "_click_";

        private readonly ViewKinds kinds;

        public ViewWindows(ViewKinds kinds)
        {
            this.kinds = kinds;
        }

        /// <param name="talk">Null when nobody talks in the window.</param>
        /// <param name="view">What the window says. It is only read.</param>
        /// <param name="chosen">Null when the player has chosen nobody.</param>
        /// <returns>A new one.</returns>
        public WindowView Complete(WindowTalk talk, WindowView view, Entity chosen)
        {
            WindowView kind = kinds.Find(view.Kind) ?? new WindowView();
            string from = Or(view.From, kind.From);
            string to = Or(view.To, kind.To);
            if (chosen != null)
            {
                from = Or(from, talk == null ? string.Empty : NameIn(talk.Listener, chosen));
                to = Or(to, talk == null ? ViewNames.NameOf(chosen) : NameIn(talk.Speaker, chosen));
            }

            return new WindowView
            {
                From = from,
                To = to,
                Yaw = view.Yaw ?? kind.Yaw,
                Pitch = view.Pitch ?? kind.Pitch,
                Angle = view.Angle ?? kind.Angle,
                Distance = view.Distance ?? kind.Distance,
                Ahead = view.Ahead ?? kind.Ahead,
                Speed = view.Speed ?? kind.Speed,
                Lift = view.Lift ?? kind.Lift,
                Lag = view.Lag ?? kind.Lag,
                KeepsClear = view.KeepsClear ?? kind.KeepsClear,
                Restores = view.Restores,
                IsAtOnce = view.IsAtOnce,
            };
        }

        private static string NameIn(string name, Entity chosen) =>
            CHOSEN.Equals(name, StringComparison.OrdinalIgnoreCase) ? ViewNames.NameOf(chosen) : name;

        private static string Or(string text, string other) => string.IsNullOrEmpty(text) ? other : text;
    }
}

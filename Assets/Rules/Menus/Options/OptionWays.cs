using System;
using System.Collections.Generic;
using Overdue.Painting;

namespace Overdue.Menus
{
    /// <summary>Where Tab and the arrow keys to the sides lead from the controls in the columns.</summary>
    internal sealed class OptionWays
    {
        /// <summary>The names of the keys that the page goes by.</summary>
        public const string TAB = "TAB", LEFT = "LEFTARROW", RIGHT = "RIGHTARROW", ESCAPE = "ESCAPE";

        private readonly Dictionary<Control, Way> ways = new Dictionary<Control, Way>();

        public OptionWays(OptionGameColumn game, OptionVideoColumn video, OptionAudioColumn audio)
        {
            FromGame(game.Keys, audio.Master, video.Resolution);
            FromGame(game.Explore, audio.Interface, video.Gamma);
            FromGame(game.Interactive, audio.Interface, video.Gamma);
            FromGame(game.SavePoints, audio.Interface, video.Window);
            FromGame(game.Subtitles, audio.Defaults, video.Fancy);
            FromVideo(video.Resolution, game.Keys, audio.Master);
            FromVideo(video.Gamma, game.Explore, audio.Interface);
            FromVideo(video.Window, game.SavePoints, audio.Music);
            FromVideo(video.Fancy, game.Subtitles, audio.Defaults);
            FromAudio(audio.Master, video.Resolution, game.Keys);
            FromAudio(audio.Ambient, video.Resolution, game.Keys);
            FromAudio(audio.Interface, video.Gamma, game.Explore);
            FromAudio(audio.Cinematic, video.Gamma, game.Explore);
            FromAudio(audio.Music, video.Window, game.Subtitles);
            FromAudio(audio.Dimensions, video.Window, game.Subtitles);
            FromAudio(audio.Defaults, video.Fancy, game.Subtitles);
        }

        /// <summary>Whether two names mean the same key.</summary>
        public static bool IsSame(string one, string other) =>
            string.Equals(one, other, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Each control with those above and below it, when they stand in one column and the last leads to the first.
        /// </summary>
        public static IEnumerable<(Control Up, Control Control, Control Down)> Round(IReadOnlyList<Control> controls)
        {
            for (int at = 0; at < controls.Count; at++)
            {
                yield return (
                    controls[(at + controls.Count - 1) % controls.Count], controls[at],
                    controls[(at + 1) % controls.Count]);
            }
        }

        /// <summary>Whether a key leads away from a control in the columns.</summary>
        /// <param name="from">Null for none.</param>
        public bool IsWay(Control from, string key) => from != null && ways.ContainsKey(from)
            && (IsSame(key, TAB) || IsSame(key, LEFT) || IsSame(key, RIGHT));

        /// <summary>To which control such a key leads; null when it leads out of the page.</summary>
        /// <param name="isBack">Whether Tab leads backwards.</param>
        public Control To(Control from, string key, bool isBack)
        {
            Way way = ways[from];
            return IsSame(key, LEFT) ? way.Left : IsSame(key, RIGHT) ? way.Right : isBack ? way.Before : way.Next;
        }

        // Tab with Shift leads out at the front, but the arrow goes round.
        private void FromGame(Control from, Control left, Control next) =>
            ways.Add(from, new Way(null, left, next, next));

        private void FromVideo(Control from, Control before, Control next) =>
            ways.Add(from, new Way(before, before, next, next));

        // Tab leads out at the end.
        private void FromAudio(Control from, Control before, Control right) =>
            ways.Add(from, new Way(before, before, null, right));

        private readonly struct Way
        {
            public Way(Control before, Control left, Control next, Control right)
            {
                Before = before;
                Left = left;
                Next = next;
                Right = right;
            }

            public Control Before { get; }

            public Control Left { get; }

            public Control Next { get; }

            public Control Right { get; }
        }
    }
}

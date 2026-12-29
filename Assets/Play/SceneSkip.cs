using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Holding;
using Overdue.Painting;
using Overdue.Scenes;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Play
{
    /// <summary>
    /// A scene is skipped when the player holds a key for a while, and a bar at the lower right shows how far that is.
    /// The game has no such thing: it is there for the player who has chosen it.
    /// </summary>
    internal sealed class SceneSkip
    {
        /// <summary>The key that is held.</summary>
        public const string KEY = "ESCAPE";

        /// <summary>How long.</summary>
        public const float SECONDS = 2f;

        // A frame that takes longer counts as this much, so that a stall does not skip a scene.
        private const float LONGEST_FRAME = 0.1f;

        private const string FONT = "_standardthin", TEXT = "Skipping...";
        private const float LEFT = 504f, TOP = 460f, WIDTH = 120f, HEIGHT = 3f;
        private const int TEXT_GAP = 3;

        private static readonly Vector4 GROOVE = new Vector4(0f, 0f, 0f, 0.6f);

        private readonly IScenes scenes;
        private readonly Choices choices;
        private readonly Holds holds;
        private readonly IKeys keys;
        private readonly IPainter painter;
        private readonly Func<bool> isGamePlayed;

        private float held;

        // Whether the key has skipped something since it went down: it has to be let go before it skips again.
        private bool isSpent;

        /// <param name="isGamePlayed">
        /// Whether the scenes are what is played: in a battle, or while dialogs draw a small game over one.
        /// </param>
        public SceneSkip(
            IScenes scenes, Choices choices, Holds holds, IKeys keys, IPainter painter, Func<bool> isGamePlayed)
        {
            this.scenes = scenes;
            this.choices = choices;
            this.holds = holds;
            this.keys = keys;
            this.painter = painter;
            this.isGamePlayed = isGamePlayed;
        }

        // A story that has bound keys of its own for a scene has its own use for this one.
        private bool CanSkip =>
            choices.CanSkipScenes && holds.Of(Things.Keys) < Holder.Menu && keys.InUse == 0 && scenes.CanSkip
            && !isGamePlayed();

        /// <summary>One frame, before the lines of the console run: a scene can end with some.</summary>
        /// <param name="isDown">Whether the key is down.</param>
        public void Frame(bool isDown, float seconds)
        {
            isSpent &= isDown;
            if (!isDown || isSpent || !CanSkip)
            {
                held = 0f;
                return;
            }

            held += Math.Min(seconds, LONGEST_FRAME);
            if (held >= SECONDS)
            {
                held = 0f;
                isSpent = true;
                scenes.Skip();
            }
        }

        /// <summary>Adds the bar while the key is held for a scene.</summary>
        public void Paint(List<Cutout> to)
        {
            if (held <= 0f)
            {
                return;
            }

            int first = to.Count;
            var from = new Vector2(LEFT, TOP);
            to.Add(new Cutout(from, from + new Vector2(WIDTH, HEIGHT), GROOVE));
            to.Add(new Cutout(from, from + new Vector2(WIDTH * held / SECONDS, HEIGHT), Vector4.One));
            IFont font = painter.Font(FONT);
            font?.Line(to, TEXT, (int)LEFT, (int)TOP - font.Height - TEXT_GAP, Vector4.One);
            Cutout.Send(to, first, WindowSides.Right);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Play
{
    /// <summary>What App gathers for one frame.</summary>
    public readonly struct FrameInput
    {
        private readonly IReadOnlyList<KeyChange> keys;
        private readonly string letters;

        /// <param name="seconds">The seconds that really passed since the frame before.</param>
        /// <param name="keys">What was pressed and let go since then, in its order; null for nothing.</param>
        /// <param name="pointerPlace">Where the pointer is on the screen of 640 by 480, from its top left.</param>
        /// <param name="mouseStep">How far the mouse went, to the right and down, in its own counts.</param>
        /// <param name="mouseButtons">Those that are down: 1 the left, 2 the right, 4 the middle one, added up.</param>
        /// <param name="letters">What the player has typed since then; its keys are in the list too. Null for nothing.</param>
        public FrameInput(
            float seconds, IReadOnlyList<KeyChange> keys = null, Vector2 pointerPlace = default,
            Vector2 mouseStep = default, int mouseButtons = 0, string letters = null)
        {
            Seconds = seconds;
            this.keys = keys;
            this.letters = letters;
            PointerPlace = pointerPlace;
            MouseStep = mouseStep;
            MouseButtons = mouseButtons;
        }

        public float Seconds { get; }

        public IReadOnlyList<KeyChange> Keys => keys ?? Array.Empty<KeyChange>();

        public string Letters => letters ?? string.Empty;

        public Vector2 PointerPlace { get; }

        public Vector2 MouseStep { get; }

        public int MouseButtons { get; }
    }
}

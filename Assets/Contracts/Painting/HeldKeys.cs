using System;

namespace Overdue.Painting
{
    /// <summary>
    /// Which keys the player holds down while he presses another one. Told by Play, which knows what is down; asked by
    /// <see cref="IControlBoard"/> and by every screen that has keys of its own.
    /// </summary>
    [Flags]
    public enum HeldKeys
    {
        None = 0,
        Shift = 1,
        Control = 2,
    }
}

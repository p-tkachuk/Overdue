namespace Overdue.Play
{
    /// <summary>A key, or a button of the mouse, that went down or up.</summary>
    public readonly struct KeyChange
    {
        /// <param name="key">The game's name for it.</param>
        public KeyChange(string key, bool isDown)
        {
            Key = key;
            IsDown = isDown;
        }

        public string Key { get; }

        public bool IsDown { get; }
    }
}

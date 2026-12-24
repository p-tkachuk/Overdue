namespace Overdue.Settings
{
    /// <summary>What lines change when they bind keys.</summary>
    internal interface IKeyBinder
    {
        /// <summary>Gives a key a line; an empty one takes its line away.</summary>
        void Bind(int key, string line);

        /// <summary>Takes the lines of all keys away.</summary>
        void UnbindAll();
    }
}

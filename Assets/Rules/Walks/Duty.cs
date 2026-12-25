namespace Overdue.Walks
{
    /// <summary>What somebody does in a tick.</summary>
    internal enum Duty
    {
        /// <summary>He stands, and nothing goes on.</summary>
        None,

        /// <summary>He stands before a door that he has used.</summary>
        Door,

        Wait,
        Errand,
        Follow,
        Path,
    }
}

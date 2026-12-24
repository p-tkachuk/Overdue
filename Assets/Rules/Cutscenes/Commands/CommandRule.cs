namespace Overdue.Cutscenes
{
    /// <summary>Where a command may stand and what it needs to do something.</summary>
    internal sealed class CommandRule
    {
        public CommandRule(bool isForScene, int fewestArguments, bool takesRestAsOne)
        {
            IsForScene = isForScene;
            FewestArguments = fewestArguments;
            TakesRestAsOne = takesRestAsOne;
        }

        /// <summary>Whether it stands in the scene's path; else it stands in an actor's.</summary>
        public bool IsForScene { get; }

        public int FewestArguments { get; }

        /// <summary>Whether all that follows the name is one argument, commas included.</summary>
        public bool TakesRestAsOne { get; }
    }
}

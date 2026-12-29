using System;

namespace Overdue.Tools.StartMenu
{
    /// <summary>One thing that the player can turn on and off, as the start menu shows it.</summary>
    internal sealed class StartSwitch
    {
        /// <param name="help">What it does, and how it is without.</param>
        /// <param name="set">Turns it on or off.</param>
        public StartSwitch(string title, string help, Func<bool> isOn, Action<bool> set)
        {
            Title = title;
            Help = help;
            IsOn = isOn;
            Set = set;
        }

        public string Title { get; }

        public string Help { get; }

        public Func<bool> IsOn { get; }

        public Action<bool> Set { get; }
    }

    /// <summary>Switches that belong together, under one heading.</summary>
    internal sealed class SwitchGroup
    {
        public SwitchGroup(string heading, params StartSwitch[] switches)
        {
            Heading = heading;
            Switches = switches;
        }

        public string Heading { get; }

        public StartSwitch[] Switches { get; }
    }
}

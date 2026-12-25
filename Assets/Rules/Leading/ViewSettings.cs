using Overdue.Levels;
using Overdue.Settings;

namespace Overdue.Leading
{
    /// <summary>
    /// What the player has set for walking and for standing: puts the one or the other to use, and only when something
    /// has changed, as lines of the console may change the variables meanwhile.
    /// </summary>
    internal sealed class ViewSettings
    {
        private readonly ISettings settings;

        // For whom, and which, they were put to use last.
        private Entity leader;
        private EntityKind kind;
        private SettingsFor use;
        private bool isStale;

        public ViewSettings(ISettings settings)
        {
            this.settings = settings;
        }

        /// <summary>Somebody leads in a level for the first time.</summary>
        public void Begin(Entity him) => Apply(him, SettingsFor.Standing);

        /// <summary>The next <see cref="Update"/> puts them to use again, whatever they are.</summary>
        public void Renew() => isStale = true;

        /// <summary>A frame in which he is seen from behind, and nobody else has the view or him.</summary>
        public void Update(Entity him, bool isLed)
        {
            SettingsFor now = isLed ? SettingsFor.Walking : SettingsFor.Standing;
            if (isStale || now != use || him != leader || him.Kind != kind)
            {
                Apply(him, now);
            }
        }

        private void Apply(Entity him, SettingsFor now)
        {
            leader = him;
            kind = him.Kind;
            use = now;
            isStale = false;
            settings.Apply(now);
        }
    }
}

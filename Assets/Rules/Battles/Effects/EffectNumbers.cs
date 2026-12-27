using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>The numbers of effects in the game's data, which are asked for each time that one is needed.</summary>
    internal sealed class EffectNumbers
    {
        private const string RECORD = "Global_Default_Values";
        private const string PERIOD = "timed_effect_period";
        private const string TIME = "_timer_base_value";
        private const string HARM = "_damage_base_damage";

        // How the keys write color_stun.
        private const string COLOR_STUN = "colorstun";
        private const float MILLISECONDS = 1000f;

        private readonly IGameRecords records;

        public EffectNumbers(IGameRecords records)
        {
            this.records = records;
        }

        /// <summary>The seconds from one working of poison or burn to the next.</summary>
        public float Period => Of(PERIOD) / MILLISECONDS;

        /// <summary>For how many seconds an effect with a time stays.</summary>
        public float SecondsOf(string effect) =>
            Of((effect == EffectNames.COLOR_STUN ? COLOR_STUN : effect) + TIME) / MILLISECONDS;

        /// <summary>The harm that an amount of a status does.</summary>
        public float HarmOf(string status, float amount) => amount * Of(status + HARM);

        private float Of(string key) => records.Find(RECORD).Number(key);
    }
}

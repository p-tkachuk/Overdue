using System;
using Overdue.Sounds;

namespace Overdue.Battles
{
    /// <summary>The music of one battle: that of the fight and that of the pages behind it.</summary>
    internal sealed class TracksOfBattle
    {
        private const string USUAL_TRACK = "music/mp3/bricks/bricks_combat_2_0.mp3";
        private const string TRACK_OF_DIALOGS = "BattleMusicOverride$";
        private const string TRACK_ENDING = ".mp3";
        private const string PAGES_TRACK = "Music/MP3/battlebooty/Battle_Booty.mp3";
        private const float AT_ONCE = 0f;
        private const float SECONDS_BEHIND_PAGES = 2f;

        private readonly CourseFacts facts;

        // Whether the usual track plays, as nobody has named another one.
        private bool isUsual;

        public TracksOfBattle(CourseFacts facts) => this.facts = facts;

        private IMusic Music => facts.Neighbours.BattleMusic;

        /// <summary>The track of the arena begins, or that of the dialogs, or else the usual one.</summary>
        public void BeginFight()
        {
            string track = NamedTrack();
            isUsual = track == null;
            Music.Play(track ?? USUAL_TRACK);
        }

        /// <summary>The fight is over. Only the usual track breaks off; it can be that none has begun yet.</summary>
        public void EndFight() => Music.End(isUsual ? AT_ONCE : (float?)null);

        public void BeginPages()
        {
            Music.End();
            Music.Play(PAGES_TRACK);
        }

        public void EndPages() => Music.End(SECONDS_BEHIND_PAGES);

        // Null for none.
        private string NamedTrack()
        {
            if (BlockWords.Has(facts.Arena, BlockWords.MUSIC))
            {
                return facts.Arena.Word(BlockWords.MUSIC);
            }

            string ofDialogs = facts.Neighbours.Dialogs.Text(TRACK_OF_DIALOGS);
            return ofDialogs.Contains(TRACK_ENDING, StringComparison.OrdinalIgnoreCase) ? ofDialogs : null;
        }
    }
}

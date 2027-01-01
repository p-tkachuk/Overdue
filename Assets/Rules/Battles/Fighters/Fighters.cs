using System;
using Overdue.Parties;
using Overdue.Settings;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>Makes fighters of members and of monsters, and gives the party what the beaten leave.</summary>
    public sealed class Fighters : IFighters
    {
        // The key of a block for one who helps the party.
        private const string FRIEND = "friend";

        // The keys of a monster's record.
        private const string EFFECT = "effect";
        private const string EXPERIENCE_SHARES = "xp_shares";

        private readonly IGameRecords records;
        private readonly IMembers members;
        private readonly IThings things;
        private readonly IDrops drops;
        private readonly IFighterEffects effects;
        private readonly Choices choices;
        private readonly MonsterMembers monsters;

        public Fighters(
            IGameRecords records, IMembers members, IThings things, IDrops drops, IFighterEffects effects,
            Choices choices)
        {
            this.records = records;
            this.members = members;
            this.things = things;
            this.drops = drops;
            this.effects = effects;
            this.choices = choices;
            monsters = new MonsterMembers(members);
        }

        public Fighter Of(Member member, int number)
        {
            GameRecord record = records.Find(member.Name);
            if (record == null)
            {
                return null;
            }

            var fighter = new Fighter(member, record, Side.Party, number, null);
            effects.Put(fighter, things.EffectsOf(member), lasts: true);
            if (choices.MendsBattles)
            {
                // A dialog that heals sets far more than the most. When it begins the battle too, nobody has cut that down
                // yet, and the game does it here only for one with shields.
                member.Health = Math.Min(member.Health, member.MostHealth);
            }

            ShieldHealth.PutUp(member);
            fighter.ToldHealth = member.Health;
            fighter.ToldNrg = member.Nrg;
            return fighter;
        }

        public Fighter Of(GameRecord record, LevelWorth worth, int number, Block block)
        {
            bool isFriend = block != null && block.Words.ContainsKey(FRIEND);
            Member member = monsters.Make(record, worth.Master);
            var fighter = new Fighter(member, record, isFriend ? Side.Friend : Side.Enemy, number, block);
            if (record.Has(EFFECT))
            {
                effects.Put(fighter, things.Effects(record.Text(EFFECT)), lasts: true);
            }

            fighter.ToldHealth = member.Health;
            return fighter;
        }

        public void Release(Fighter fighter)
        {
            Member member = fighter.Member;
            member.Bouge = 0f;
            if (member.Health < 1f)
            {
                member.Health = 1f;
            }

            ShieldHealth.TakeDown(member);
        }

        public void Reward(Story story, Battle battle, Fighter beaten)
        {
            GameRecord record = beaten.Record;
            battle.Booty.Experience += (int)(float)(
                (double)story.Worth.PerMonsterShare * record.Number(EXPERIENCE_SHARES, 1f));
            battle.Booty.Drops.Add(drops.Draw(record, StoryDifficulty.Of(story)));
        }

        public void Share(Story story, Battle battle, Outcome outcome)
        {
            if (outcome == Outcome.Won)
            {
                foreach (Fighter fighter in battle.Fighters)
                {
                    if (fighter.Side == Side.Party)
                    {
                        members.Gain(fighter.Member, battle.Booty.Experience);
                    }
                }
            }

            foreach (Drop drop in battle.Booty.Drops)
            {
                drops.Give(story.Party, drop);
            }
        }
    }
}

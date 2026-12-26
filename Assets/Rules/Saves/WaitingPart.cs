using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>The parties that wait while another one is played. There is a block only while one does.</summary>
    internal sealed class WaitingPart : SinglePart
    {
        public WaitingPart()
            : base(BlockKinds.WAITING)
        {
        }

        public override IEnumerable<byte[]> Write(Story story, Level level)
        {
            WaitingParty[] waiting = story.Party.Waiting.Take(byte.MaxValue).ToArray();
            if (waiting.Length == 0)
            {
                return Array.Empty<byte[]>();
            }

            var block = new BlockBuilder().Byte(waiting.Length).Byte(story.Party.Number);
            foreach (WaitingParty party in waiting)
            {
                block.Text(WaitingRow.Write(party)).Text(party.Leader);
            }

            return new[] { block.ToArray() };
        }

        protected override void Read(PieceReader reader, Story story)
        {
            int count = reader.Byte();
            story.Party.Number = reader.Byte();
            for (int left = count; left > 0; left--)
            {
                WaitingParty party = WaitingRow.Read(reader.Text());
                party.Leader = reader.Text();
                story.Party.Waiting.Add(party);
            }
        }
    }
}

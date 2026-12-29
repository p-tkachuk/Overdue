using System.Numerics;
using Overdue.Basics;
using Overdue.Levels;

namespace Overdue.Saves
{
    /// <summary>Writes what the things of a level do that move by themselves or are switched.</summary>
    internal sealed class MoverWriter
    {
        private readonly Level level;
        private readonly TrainWriter trains;

        public MoverWriter(Level level, TrainCorners corners)
        {
            this.level = level;
            trains = new TrainWriter(corners);
        }

        /// <summary>Whether a class makes a sound on its way alone, which is written here with the rest.</summary>
        public static bool IsHeardOnWay(string name) => name == Classes.TRAIN || WayWriter.Knows(name);

        public void Write(EntityChange change)
        {
            Motion now = change.Now.Mover;
            Motion was = change.Was.Mover;
            if (now == null || was == null)
            {
                return;
            }

            if (WayWriter.Knows(change.Class))
            {
                WayWriter.Write(change, level.Ticks);
            }
            else if (change.Class == Classes.TRAIN)
            {
                trains.Write(change, level.Ticks);
            }
            else
            {
                WriteOther(change, now, was);
            }
        }

        // Of each of the other classes a save has one of the two.
        private void WriteOther(EntityChange change, Motion now, Motion was)
        {
            if (now.IsOn != was.IsOn)
            {
                WriteSwitched(change, now.IsOn);
            }

            if (now.Due != was.Due)
            {
                WriteDue(change, now.Due);
            }
        }

        private void WriteSwitched(EntityChange change, bool isOn)
        {
            Draft numbers = change.Numbers;
            switch (change.Class)
            {
                case Classes.WHEEL:
                    float speed = change.Saved.Numbers.Number(EntityPlaces.OWN_SPEED);
                    numbers.Three(
                        EntityPlaces.TURNING, isOn ? speed * change.Saved.Three(EntityPlaces.HEADING) : Vector3.Zero);
                    bool isTouched = isOn && change.Saved.Has(EntityPlaces.FLAGS, FlagBits.WHEEL_IS_TOUCHED);
                    numbers.Whole(NewPlaces.DEED_WHEN_TOUCHED, isTouched ? Deeds.WHEEL_IS_TOUCHED : Deeds.NONE);
                    break;
                case Classes.LAMP:
                    numbers.Bits(EntityPlaces.FLAGS, FlagBits.LAMP_IS_OUT, !isOn);
                    break;
                case Classes.SPEAKER:
                    numbers.Bits(EntityPlaces.FLAGS, FlagBits.SPEAKER_IS_ON, isOn);
                    numbers.Bits(EntityPlaces.FLAGS, FlagBits.SPEAKER_IS_OFF, !isOn);
                    if (LeadingNumber.Of(change.Now.Words.Find(WordKeys.WAIT)) != 0)
                    {
                        change.Plan(isOn ? level.Ticks + 1 : 0, Deeds.SOUND_IS_HEARD);
                    }

                    break;
            }
        }

        private void WriteDue(EntityChange change, long due)
        {
            switch (change.Class)
            {
                case Classes.ZONE:
                    change.Plan(due > level.Ticks ? due : 0, Deeds.ZONE_IS_READY);
                    break;
                case Classes.ZONE_WITH_LINE:
                    // As long as it has the first of the deeds it rests, whatever its time is.
                    int leader = level.Leader?.Number ?? EntityBits.NOBODY;
                    change.Numbers.Number(EntityPlaces.NEXT, SavedTime.Of(due));
                    change.Numbers.Whole(EntityPlaces.NEXT_DEED, due != 0 ? Deeds.LINE_IS_READY : Deeds.NONE);
                    change.Numbers.Whole(EntityPlaces.SET_OFF_BY, due != 0 ? leader : EntityBits.NOBODY);
                    break;
                case Classes.WAITING_USE:
                    change.Numbers.Number(EntityPlaces.NEXT, SavedTime.Of(due));
                    break;
            }
        }
    }
}

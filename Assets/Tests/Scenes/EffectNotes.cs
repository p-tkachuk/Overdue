using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Overdue.Animations;
using Overdue.Levels;
using Overdue.Particles;
using Overdue.Showing;
using Overdue.Sounds;

namespace Overdue.Tests
{
    /// <summary>What the parts were asked that one hears with, and that make smoke: a line for each thing.</summary>
    internal sealed class EffectNotes
    {
        private readonly List<string> lines = new List<string>();

        /// <summary>What was to be read ahead, which is in none of the lines.</summary>
        public HashSet<string> Ahead { get; } = new HashSet<string>();

        public void Add(FormattableString line) => lines.Add(line.ToString(CultureInfo.InvariantCulture));

        /// <summary>What was asked, and none of it any more.</summary>
        public string Take()
        {
            string all = string.Join("; ", lines);
            lines.Clear();
            return all;
        }

        public static string NameOf(Entity entity) => entity?.Words["classname"] ?? "nobody";
    }

    /// <summary>Notes what is asked, and keeps the sounds that are on until a test ends them.</summary>
    internal sealed class NotedSounds : ISounds
    {
        private readonly EffectNotes notes;
        private readonly List<(int Number, SoundCue Cue)> on = new List<(int, SoundCue)>();
        private int last;

        public NotedSounds(EffectNotes notes) => this.notes = notes;

        /// <summary>The names of those that are on, in the order in which they began.</summary>
        public string On => string.Join(" ", on.Select(one => one.Cue.Name));

        /// <summary>Whether a shut passage keeps all that are on from being heard.</summary>
        public bool AreShutOff { get; set; }

        /// <summary>A sound comes to its end by itself.</summary>
        public void RunOut(string name) => on.RemoveAll(one => one.Cue.Name == name);

        public int Play(in SoundCue cue)
        {
            if (cue.Name.Length == 0)
            {
                Silence(cue.Source, cue.Channel);
                return 0;
            }

            string how = cue.IsLooped ? "loop" : "once";
            string where = cue.Source != null ? $"by {EffectNotes.NameOf(cue.Source)} on {cue.Channel}"
                : cue.Place is Vector3 place ? $"at {place.X:0} {place.Y:0} {place.Z:0}" : "everywhere";
            string far = cue.Attenuation is float reach ? FormattableString.Invariant($" reach {reach:0.##}") : "";
            notes.Add($"{how} {cue.Name} {where} loud {cue.Volume:0.##}{far}");
            Entity source = cue.Source;
            int channel = cue.Channel;
            on.RemoveAll(
                one => source != null && channel != 0 && one.Cue.Source == source && one.Cue.Channel == channel);
            on.Add((++last, cue));
            return last;
        }

        public bool IsHeard(int number) => on.Exists(one => one.Number == number);

        public bool IsUnheard(int number) => AreShutOff && IsHeard(number);

        public void LetEnd(int number) => notes.Add($"let end {on.Find(one => one.Number == number).Cue.Name}");

        public int Find(Entity source, int channel) =>
            on.Find(one => one.Cue.Source == source && one.Cue.Channel == channel).Number;

        public int Find(string name) => on.Find(
            one => one.Cue.Source == null && one.Cue.Place == null && one.Cue.Name == name).Number;

        public void End(int number, float seconds = 0f)
        {
            if (IsHeard(number))
            {
                notes.Add($"end {on.Find(one => one.Number == number).Cue.Name}");
                on.RemoveAll(one => one.Number == number);
            }
        }

        public void End(string name, float seconds = 0f)
        {
            notes.Add($"end all {name}");
            RunOut(name);
        }

        public void Fade(int number, float from, float to, float seconds) => Slide("fade", number, from, to, seconds);

        public void Bend(int number, float from, float to, float seconds) => Slide("bend", number, from, to, seconds);

        public void Dim(float share, float seconds) => notes.Add($"dim {share:0.##} in {seconds:0.##}");

        public void Ahead(string name) => notes.Ahead.Add(name);

        public bool IsRead(string name) => throw new NotSupportedException();

        public void Ahead(Level level) => throw new NotSupportedException();

        public void Enter(Level level, IAnimationsRun animations) => throw new NotSupportedException();

        public void Leave() => throw new NotSupportedException();

        public void Frame(in Eye ear, Halt halt, bool isEarThere = true) => throw new NotSupportedException();

        public void End(Entity source) => throw new NotSupportedException();

        public void EndAll() => throw new NotSupportedException();

        public void Move(int number, Vector3 place) => throw new NotSupportedException();

        // What an empty name does: it ends what is on the channel, and on the others what nobody has heard.
        private void Silence(Entity source, int channel)
        {
            foreach ((int number, SoundCue cue) in on.ToArray())
            {
                if (cue.Source == source && (cue.Channel == channel || cue.Channel != 0 && AreShutOff))
                {
                    End(number);
                }
            }
        }

        private void Slide(string what, int number, float from, float to, float seconds)
        {
            if (IsHeard(number))
            {
                string name = on.Find(one => one.Number == number).Cue.Name;
                notes.Add($"{what} {name} {from:0.##} to {to:0.##} in {seconds:0.##}");
            }
        }
    }

    internal sealed class NotedMusic : IMusic
    {
        private readonly EffectNotes notes;

        public NotedMusic(EffectNotes notes) => this.notes = notes;

        public bool IsPaused { get; private set; }

        public int Pauses { get; private set; }

        public void Pause()
        {
            Pauses++;
            IsPaused = true;
            notes.Add($"music pauses");
        }

        public void Resume()
        {
            IsPaused = false;
            notes.Add($"music goes on");
        }

        public void Enter(Level level) => throw new NotSupportedException();

        public void Leave() => throw new NotSupportedException();

        public void Play(string name, float volume = 1f, bool isLooped = true) => throw new NotSupportedException();

        public void End(float? seconds = null) => throw new NotSupportedException();

        public void Frame(Halt halt) => throw new NotSupportedException();
    }

    internal sealed class NotedVoices : IVoices
    {
        private readonly EffectNotes notes;
        private int last;

        public NotedVoices(EffectNotes notes) => this.notes = notes;

        public void Ahead(string scene) => notes.Ahead.Add(scene);

        public int Speak(string scene, IReadOnlyList<Entity> faces)
        {
            notes.Add($"speak {scene} by {string.Join(" and ", faces.Select(EffectNotes.NameOf))}");
            return ++last;
        }

        public void End(int number)
        {
            if (number != 0)
            {
                notes.Add($"end voice {number}");
            }
        }

        public void Frame(Halt halt) => throw new NotSupportedException();

        public void Leave() => throw new NotSupportedException();
    }

    internal sealed class NotedFaces : IFaces
    {
        private readonly EffectNotes notes;

        public NotedFaces(EffectNotes notes) => this.notes = notes;

        public void Open(Entity whose, int channel, float rate, float share = 1f) =>
            notes.Add($"open {channel} of {EffectNotes.NameOf(whose)} by {rate:0.##} to {share:0.##}");

        public void Shut(Entity whose, int channel, float rate, float share = 1f) =>
            notes.Add($"shut {channel} of {EffectNotes.NameOf(whose)} by {rate:0.##} from {share:0.##}");

        public void ShutOthers(Entity whose, int channel, float rate) =>
            notes.Add($"shut others than {channel} of {EffectNotes.NameOf(whose)} by {rate:0.##}");

        public void Clear(Entity whose, int channel) =>
            notes.Add($"clear {channel} of {EffectNotes.NameOf(whose)}");

        public void Frame(Halt halt) => throw new NotSupportedException();

        public void Leave() => throw new NotSupportedException();
    }

    internal sealed class NotedParticles : IParticles
    {
        private readonly EffectNotes notes;

        public NotedParticles(EffectNotes notes) => this.notes = notes;

        public void Ahead(string script) => notes.Ahead.Add(script);

        public void Start(Entity entity, Plume plume)
        {
            string from = plume.Spot ?? "the place";
            notes.Add($"smoke {plume.Script} out of {from} of {EffectNotes.NameOf(entity)} as {plume.Number}");
        }

        public void Stop(Entity entity, int number = 0) =>
            notes.Add($"no smoke {number} of {EffectNotes.NameOf(entity)}");

        public void Hurry(Entity entity, int number, float seconds) =>
            notes.Add($"hurry {number} of {EffectNotes.NameOf(entity)} by {seconds:0.##}");

        public void Spray(Entity entity, string name, string digits) =>
            notes.Add($"spray {name} of {EffectNotes.NameOf(entity)} {digits}");

        public void EndSpray(Entity entity, string name = null) =>
            notes.Add($"no spray {name ?? "at all"} of {EffectNotes.NameOf(entity)}");

        public void Ahead(Level level) => throw new NotSupportedException();

        public void Enter(Level level) => throw new NotSupportedException();

        public void Leave() => throw new NotSupportedException();

        public void Frame(in Eye eye, ICollection<Patch> patches) => throw new NotSupportedException();
    }
}

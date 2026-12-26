using System;
using System.Numerics;
using Overdue.Cutscenes;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Models;
using Overdue.Timing;

namespace Overdue.Scenes
{
    /// <summary>The commands of scripts for how somebody is seen: through him, in what colour, and glowing.</summary>
    internal sealed class LookCommands
    {
        // Where the arguments stand. Those of a colour that goes over begin with the two colours.
        private const int WAY = 1;
        private const int FADE_TIME = 2;
        private const int FADE_WAY = 3;
        private const int SECOND_COLOR = 3;
        private const int COLOR_TIME = 6;
        private const int REACH = 6;
        private const int SHARE = 8;
        private const int GLOW_TIME = 10;

        private readonly Fades fades;
        private readonly Level level;
        private readonly Clock clock;

        public LookCommands(Fades fades, Level level, Clock clock)
        {
            this.fades = fades;
            this.level = level;
            this.clock = clock;
        }

        public void AddTo(CommandBook book)
        {
            book.AddForSomebody("alpha", (run, grip, command) => SetAlpha(grip.Entity, command));
            book.AddForSomebody("alphalerp", FadeAlpha);
            book.AddForSomebody("colorlerp", (run, grip, command) => fades.Begin(
                new ColorFade(grip.Entity, ColorIn(command, 0), ColorIn(command, SECOND_COLOR)),
                command.Real(COLOR_TIME), run.IsSkipped));
            book.AddForSomebody("glowlerp", Glow);
            book.AddForSomebody("setglow", (run, grip, command) => EndGlow(grip.Entity));
            book.AddForSomebody("scrolltex", (run, grip, command) =>
                grip.Entity.Look.Drift = new Vector2(command.Real(0), command.Real(1)));
            book.AddForSomebody("procval", (run, grip, command) =>
                grip.Entity.Look.SquareColor = ColorCodes.RedLowest(command.Code(0)));
            book.Add("envmap", (run, command) => { });
        }

        private static Vector3 ColorIn(ICutsceneCommand command, int first)
        {
            Vector3 color = command.Three(first);
            return color.X + color.Y + color.Z > 0f ? color : Vector3.Zero;
        }

        private void SetAlpha(Entity whose, ICutsceneCommand command)
        {
            if (command.Has(WAY) && !fades.Has<AlphaFade>(whose))
            {
                int way = command.Whole(WAY);
                whose.Look.Alpha = Math.Clamp(command.Real(0), 0f, 1f);
                whose.Look.Blend = way == 0 ? Blend.Covers : BlendOf(way);
            }
        }

        private void FadeAlpha(ScriptRun run, Grip grip, ICutsceneCommand command)
        {
            Look look = grip.Entity.Look;
            float from = command.Real(0);
            look.Blend = BlendOf(command.Whole(FADE_WAY));
            fades.Begin(
                new AlphaFade(grip.Entity, from < 0f ? look.Alpha : from, command.Real(1), look.Blend),
                command.Real(FADE_TIME), run.IsSkipped);
        }

        private static Blend BlendOf(int way) => way % 2 == 0 ? Blend.Mixes : Blend.Adds;

        private void Glow(ScriptRun run, Grip grip, ICutsceneCommand command)
        {
            Entity whose = grip.Entity;
            float seconds = command.Real(GLOW_TIME);
            float from = command.Real(SHARE);
            float to = command.Real(SHARE + 1);
            fades.Begin(
                new GlowFade(
                    whose, from, to, new Glow(default, command.Real(REACH), command.Three(0)),
                    new Glow(default, command.Real(REACH + 1), command.Three(SECOND_COLOR)),
                    new ThrownLight(level.Lights.Glows), clock),
                seconds, run.IsSkipped);
            fades.Begin(
                to < from ? new ColorFade(whose, Vector3.One, Vector3.Zero)
                    : new ColorFade(whose, Vector3.Zero, Vector3.One),
                seconds, run.IsSkipped);
        }

        private void EndGlow(Entity whose)
        {
            fades.Drop<GlowFade>(whose);
            fades.Drop<ColorFade>(whose);
            whose.Look.Glow = 0f;
            ColorFade.Set(whose, Vector3.Zero);
        }
    }
}

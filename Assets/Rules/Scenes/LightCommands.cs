using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Overdue.Cutscenes;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Scenes
{
    /// <summary>The commands of scripts for the light on somebody, and for the lamp of the level.</summary>
    internal sealed class LightCommands
    {
        // How many arguments there are with a colour, or with the way to a lamp.
        private const int ALL = 4;

        // As a map writes them for its lamp.
        private const string COLOR = "rgb";
        private const string ANGLES = "angles";
        private const string NUMBERS = "0.######";

        private readonly Level level;
        private readonly Lamps lamps;
        private readonly Casting casting;
        private readonly IModelLights lights;

        public LightCommands(Level level, Lamps lamps, Casting casting, IModelLights lights)
        {
            this.level = level;
            this.lamps = lamps;
            this.casting = casting;
            this.lights = lights;
        }

        public void AddTo(CommandBook book)
        {
            book.AddForSomebody("lighting", (run, grip, command) => Light(grip.Entity.Look, command));
            book.AddForSomebody("diffuse", (run, grip, command) => SetLamp(grip.Entity, command));
            book.AddForSomebody("lightsrc", LightBySomebody);
            book.Add("setambientcolor", (run, command) => SetColor(command.Three(0)));
            book.Add("setambientdir", (run, command) => SetDirection(
                new Vector3(command.Real(1), command.Real(0), command.Real(2))));
        }

        private static void Light(Look look, ICutsceneCommand command)
        {
            int number = command.Whole(0);
            Vector3 color = look.Lighting.Color;
            if (number == Lighting.BY_MAP && command.Arguments.Count >= ALL)
            {
                color = command.Three(1);
                number = color == Vector3.Zero ? Lighting.BY_MAP : Lighting.BY_COLOR;
            }

            look.Lighting = new Lighting(number, color, look.Lighting.Lamp);
        }

        private void SetLamp(Entity whose, ICutsceneCommand command)
        {
            if (command.Arguments.Count >= ALL)
            {
                lamps.Give(whose, new Lamp(ColorCodes.RedLowest(command.Code(0)), command.Three(1)));
            }
            else
            {
                lamps.TakeAway(whose);
            }
        }

        private void LightBySomebody(ScriptRun run, Grip grip, ICutsceneCommand command)
        {
            Entity source = casting.GripOf(run.Cast, command.Whole(0) - 1)?.Entity;
            if (source != null && source != grip.Entity)
            {
                lamps.Give(grip.Entity, source);
            }
        }

        private void SetColor(Vector3 color)
        {
            Lamp made = LampOf(COLOR, color);
            lamps.GiveLevel(new Lamp(made.Color, (level.Lamp ?? made).Direction));
        }

        // Pitch, yaw and roll.
        private void SetDirection(Vector3 angles)
        {
            Lamp made = LampOf(ANGLES, angles);
            lamps.GiveLevel(new Lamp((level.Lamp ?? made).Color, made.Direction));
        }

        private Lamp LampOf(string word, Vector3 numbers) => lights.LampOf(
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                [word] = $"{Written(numbers.X)} {Written(numbers.Y)} {Written(numbers.Z)}",
            });

        private static string Written(float number) => number.ToString(NUMBERS, CultureInfo.InvariantCulture);
    }
}

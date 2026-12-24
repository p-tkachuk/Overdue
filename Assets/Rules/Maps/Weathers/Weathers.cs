using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>
    /// Makes and changes the sky and the fog of levels. It keeps nothing itself: all is in the record.
    /// </summary>
    public sealed class Weathers : IWeathers
    {
        // What the world of a map writes about its weather.
        private const string SKY = "sky";
        private const string SKY_SPEED = "skyrotate";
        private const string SKY_AXIS = "skyaxis";
        private const string FOG = "fog";

        private const string PICTURES = "graphics/sky/";
        private const int AXIS_WORDS = 3;

        // How many words of a line for the fog are needed for its colour, and for the time that it takes to change.
        private const int WORDS_WITH_COLOR = 4;
        private const int WORDS_WITH_TIME = 5;

        private const double MILLISECONDS = 1000;

        private static readonly Vector3 CONSOLE_AXIS = Vector3.UnitZ;
        private static readonly Fog CLEAR = new Fog(0, Vector3.One);

        // For a map that writes nothing at all.
        private static readonly IReadOnlyDictionary<string, string> NOTHING = new Dictionary<string, string>();

        public Weather Of(IMap map)
        {
            IReadOnlyDictionary<string, string> world = map.Things.FirstOrDefault() ?? NOTHING;
            string[] axis = Words.Divide(ThingWords.Get(world, SKY_AXIS));
            var weather = new Weather
            {
                Sky = MakeSky(
                    ThingWords.Get(world, SKY), ReadNumber(ThingWords.Get(world, SKY_SPEED)),
                    axis.Length < AXIS_WORDS ? Vector3.Zero : ReadVector(axis, 0)),
                Fog = CLEAR,
                FogAhead = CLEAR,
            };
            ChangeFog(weather, ThingWords.Get(world, FOG));
            EndFogChange(weather);
            return weather;
        }

        public void ChangeSky(Weather weather, string words)
        {
            string[] all = Words.Divide(words);
            if (all.Length > 0)
            {
                weather.Sky = MakeSky(all[0], all.Length > 1 ? Words.ToNumber(all[1]) : 0, CONSOLE_AXIS);
                weather.SkySeconds = 0;
            }
        }

        public void ChangeFog(Weather weather, string words)
        {
            string[] all = Words.Divide(words);
            if (all.Length == 0)
            {
                return;
            }

            weather.FogAhead = new Fog(
                Words.ToNumber(all[0]), all.Length < WORDS_WITH_COLOR ? weather.Fog.Color : ReadVector(all, 1));
            weather.FogSeconds =
                all.Length < WORDS_WITH_TIME ? 0 : Words.ToNumber(all[WORDS_WITH_TIME - 1]) / MILLISECONDS;
            if (weather.FogSeconds <= 0)
            {
                EndFogChange(weather);
            }
        }

        public void Advance(Weather weather, float seconds)
        {
            weather.SkySeconds += seconds;
            if (weather.FogSeconds <= seconds)
            {
                EndFogChange(weather);
                return;
            }

            var share = (float)(seconds / weather.FogSeconds);
            Fog now = weather.Fog;
            Fog ahead = weather.FogAhead;
            weather.Fog = new Fog(
                now.Density + (ahead.Density - now.Density) * share, Vector3.Lerp(now.Color, ahead.Color, share));
            weather.FogSeconds -= seconds;
        }

        private static void EndFogChange(Weather weather)
        {
            weather.Fog = weather.FogAhead;
            weather.FogSeconds = 0;
        }

        private static Sky MakeSky(string name, float speed, Vector3 axis)
        {
            string[] pictures = name.Length == 0
                ? Array.Empty<string>()
                : SkySide.ALL.Select(side => PICTURES + name + side.Ending).ToArray();
            bool turns = speed != 0 && axis != Vector3.Zero;
            return new Sky(pictures, turns ? speed : 0, turns ? axis : Vector3.Zero);
        }

        private static float ReadNumber(string text) => Words.ToNumber(Words.Divide(text).FirstOrDefault() ?? "");

        private static Vector3 ReadVector(string[] words, int first) => new Vector3(
            Words.ToNumber(words[first]), Words.ToNumber(words[first + 1]), Words.ToNumber(words[first + 2]));
    }
}

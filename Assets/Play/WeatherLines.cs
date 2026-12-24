using System;
using System.Linq;
using Overdue.Asking;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Play
{
    /// <summary>The console's lines that change the sky and the fog of the level being played.</summary>
    internal static class WeatherLines
    {
        /// <param name="current">Gives the level; null when there is none, and then the lines do nothing.</param>
        public static void Add(ICommands commands, IWeathers weathers, Func<Level> current)
        {
            Add("sky", weathers.ChangeSky);
            Add("gl_fog", weathers.ChangeFog);

            void Add(string name, Action<Weather, string> change) => commands.Add(name, call =>
            {
                Weather weather = current()?.Weather;
                if (weather != null)
                {
                    change(weather, string.Join(" ", Enumerable.Range(0, call.Count).Select(call.Text)));
                }
            });
        }
    }
}

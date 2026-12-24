using System;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>Gives a fog that is as thick as the name of its map is long.</summary>
    internal sealed class MadeUpWeathers : IWeathers
    {
        public Weather Of(IMap map) => new Weather { Fog = new Fog(map.Name.Length, default) };

        public void ChangeSky(Weather weather, string words) => throw new NotSupportedException();

        public void ChangeFog(Weather weather, string words) => throw new NotSupportedException();

        public void Advance(Weather weather, float seconds) => throw new NotSupportedException();
    }
}

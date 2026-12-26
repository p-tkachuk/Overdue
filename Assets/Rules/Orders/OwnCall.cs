using System.Globalization;
using Overdue.Asking;

namespace Overdue.Orders
{
    /// <summary>A command with one number that no line has given. It has nowhere to answer to.</summary>
    internal sealed class OwnCall : ICall
    {
        private readonly int number;

        public OwnCall(string name, int number)
        {
            Name = name;
            this.number = number;
            Rest = number.ToString(CultureInfo.InvariantCulture);
        }

        public string Name { get; }

        public int Count => 1;

        public string Rest { get; }

        public string Text(int index) => index == 0 ? Rest : "";

        public double Number(int index) => index == 0 ? number : 0.0;

        public string Word(int index) => Text(index);

        public void Answer(int index, double value)
        {
        }

        public void Answer(int index, string text)
        {
        }
    }
}

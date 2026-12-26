using System;
using Overdue.Stories;

namespace Overdue.Dialogs
{
    /// <summary>
    /// An element of one of the arrays, which a dialog writes as "M[4]". It can lie outside of its array.
    /// </summary>
    internal readonly struct Element
    {
        private readonly float[] array;

        private Element(float[] array, int index)
        {
            this.array = array;
            Index = index;
        }

        public int Index { get; }

        /// <summary>How many the array has.</summary>
        public int Count => array.Length;

        public bool IsThere => Index >= 0 && Index < array.Length;

        /// <summary>Its number; 0 outside of the array. Nothing can be set there.</summary>
        public float Value
        {
            get => IsThere ? array[Index] : 0;
            set
            {
                if (IsThere)
                {
                    array[Index] = value;
                }
            }
        }

        /// <summary>Another one of the same array.</summary>
        public Element At(int index) => new Element(array, index);

        /// <param name="name">Without blanks round it.</param>
        /// <param name="indexOf">Reads what is in the brackets.</param>
        /// <returns>False for a name that is written in another way.</returns>
        public static bool TryRead(string name, Variables variables, Func<string, int> indexOf, out Element element)
        {
            element = default;
            if (!Bracketed.TryRead(name, out Bracketed parts) || parts.Head.Length != 1
                || !(variables.Array(parts.Head[0]) is float[] array))
            {
                return false;
            }

            element = new Element(array, indexOf(parts.Inside));
            return true;
        }
    }
}

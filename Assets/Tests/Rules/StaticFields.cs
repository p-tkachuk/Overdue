using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Overdue.Tests
{
    /// <summary>
    /// Finds the static fields that can change. A second play in the Editor starts without loading the code anew, so
    /// it would begin with what the first one left in them.
    /// </summary>
    public static class StaticFields
    {
        private const BindingFlags STATIC =
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        /// <summary>
        /// Those of an assembly that can be written, and the lists and tables that others could fill. A private table
        /// counts as constant, which only a reader can check: its class may fill it once, as the class is made. So
        /// does an array, as C# has no other constant for a row of values.
        /// </summary>
        public static IEnumerable<string> ThatCanChange(Assembly assembly) =>
            assembly.GetTypes()
                // The compiler keeps lambdas in classes of its own, whose names begin like this.
                .Where(type => !type.Name.StartsWith("<", StringComparison.Ordinal))
                .SelectMany(type => type.GetFields(STATIC))
                .Where(field => !field.IsLiteral && (!field.IsInitOnly || (!field.IsPrivate && IsFilled(field.FieldType))))
                .Select(field => $"{field.DeclaringType}.{field.Name}");

        private static bool IsFilled(Type type) =>
            !type.IsArray && type != typeof(string) && (typeof(IList).IsAssignableFrom(type)
                || typeof(IDictionary).IsAssignableFrom(type)
                || type.GetInterfaces().Append(type).Any(one =>
                    one.IsGenericType && one.GetGenericTypeDefinition() == typeof(ICollection<>)));
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using NUnit.Framework.Interfaces;

namespace Overdue.Check
{
    /// <summary>
    /// Runs the NUnit tests of an assembly by reflection, without NUnit's own runner. It knows what our tests use: [Test],
    /// [TestCase] with ExpectedResult, [SetUp], [TearDown], [OneTimeSetUp], [OneTimeTearDown] and Assert.Ignore.
    /// </summary>
    internal static class Runner
    {
        private const BindingFlags Methods = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
            | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;

        /// <param name="path">The assembly with the tests.</param>
        /// <param name="filter">A part of "Class.Method", in any case; null for all tests.</param>
        /// <returns>0 when all passed, 1 when one failed, 2 when there was none.</returns>
        public static int Run(string path, string filter)
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            int passed = 0, ignored = 0;
            var failures = new List<string>();
            var clock = Stopwatch.StartNew();

            foreach (Type type in Assembly.LoadFrom(path).GetTypes().OrderBy(type => type.FullName))
            {
                if (type.IsAbstract || type.IsGenericTypeDefinition)
                    continue;
                var cases = new List<(MethodInfo method, object[] arguments, bool hasExpected, object expected)>();
                foreach (MethodInfo method in type.GetMethods(Methods).OrderBy(method => method.Name))
                {
                    if (filter != null && (type.Name + "." + method.Name).IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0)
                        continue;
                    if (IsUnknown(method))
                        failures.Add($"{type.Name}.{method.Name}: its attributes are unknown here, so it would be passed over. "
                            + "Write it with [Test] or [TestCase]");
                    foreach (TestCaseAttribute testCase in method.GetCustomAttributes<TestCaseAttribute>())
                        cases.Add((method, testCase.Arguments, testCase.HasExpectedResult, testCase.ExpectedResult));
                    if (method.GetCustomAttribute<TestAttribute>() != null
                        && !method.GetCustomAttributes<TestCaseAttribute>().Any())
                        cases.Add((method, new object[0], false, null));
                }
                if (cases.Count == 0)
                    continue;

                object fixture;
                try
                {
                    fixture = Activator.CreateInstance(type);
                    Call<OneTimeSetUpAttribute>(type, fixture);
                }
                catch (Exception exception)
                {
                    failures.Add($"{type.Name}: could not be set up: {Unwrap(exception)}");
                    continue;
                }

                foreach (var (method, arguments, hasExpected, expected) in cases)
                {
                    string name = $"{type.Name}.{method.Name}" + (arguments.Length > 0 ? $"({Show(arguments)})" : "");
                    try
                    {
                        Call<SetUpAttribute>(type, fixture);
                        try
                        {
                            object result = method.Invoke(method.IsStatic ? null : fixture, Convert(method, arguments));
                            if (hasExpected)
                                Assert.AreEqual(expected, result);
                        }
                        finally
                        {
                            Call<TearDownAttribute>(type, fixture);
                        }
                        passed++;
                    }
                    catch (Exception exception)
                    {
                        Exception inner = Unwrap(exception);
                        if (inner is IgnoreException || inner is InconclusiveException)
                            ignored++;
                        else if (inner is SuccessException)
                            passed++;
                        else
                            failures.Add($"{name}: {inner.GetType().Name}: {inner.Message.Trim()}\n{FirstFrames(inner)}");
                    }
                }

                try
                {
                    Call<OneTimeTearDownAttribute>(type, fixture);
                }
                catch (Exception exception)
                {
                    failures.Add($"{type.Name}: could not be torn down: {Unwrap(exception)}");
                }
            }

            foreach (string failure in failures)
                Console.WriteLine("FAILED " + failure);
            Console.WriteLine($"  {passed} passed, {failures.Count} failed, {ignored} ignored in {clock.Elapsed.TotalSeconds:F1} s"
                + (filter != null ? $" (filter \"{filter}\")" : ""));
            if (passed + failures.Count + ignored == 0)
            {
                Console.WriteLine("  No test matched. Tests that need Unity are not built here.");
                return 2;
            }
            return failures.Count == 0 ? 0 : 1;
        }

        /// <summary>
        /// Whether NUnit would make tests of the method in a way that is not known here, such as [TestCaseSource].
        /// </summary>
        private static bool IsUnknown(MethodInfo method) =>
            method.GetCustomAttributes().Any(one => (one is ITestBuilder || one is ISimpleTestBuilder)
                && !(one is TestAttribute) && !(one is TestCaseAttribute))
            || method.GetCustomAttribute<TestAttribute>() != null && !method.GetCustomAttributes<TestCaseAttribute>().Any()
                && method.GetParameters().Length > 0;

        /// <summary>Calls the fixture's methods that carry the attribute, a base class's first.</summary>
        private static void Call<T>(Type type, object fixture) where T : Attribute
        {
            foreach (MethodInfo method in type.GetMethods(Methods)
                         .Where(method => method.GetCustomAttribute<T>() != null)
                         .OrderBy(method => Depth(method.DeclaringType)))
                method.Invoke(method.IsStatic ? null : fixture, null);
        }

        private static int Depth(Type type)
        {
            int depth = 0;
            for (; type != null; type = type.BaseType)
                depth++;
            return depth;
        }

        /// <summary>A test case's values as the method's parameter types, as NUnit converts them.</summary>
        private static object[] Convert(MethodInfo method, object[] arguments)
        {
            ParameterInfo[] parameters = method.GetParameters();
            // [TestCase(null)] hands over no array at all.
            if (arguments == null)
                arguments = new object[] { null };
            if (parameters.Length > 0 && parameters[parameters.Length - 1].GetCustomAttribute<ParamArrayAttribute>() != null
                && !(arguments.Length == parameters.Length && arguments[arguments.Length - 1] is Array))
            {
                Type element = parameters[parameters.Length - 1].ParameterType.GetElementType();
                Array rest = Array.CreateInstance(element, Math.Max(0, arguments.Length - parameters.Length + 1));
                for (int i = 0; i < rest.Length; i++)
                    rest.SetValue(Change(arguments[parameters.Length - 1 + i], element), i);
                arguments = arguments.Take(parameters.Length - 1).Append(rest).ToArray();
            }
            var converted = new object[parameters.Length];
            for (int i = 0; i < parameters.Length; i++)
                converted[i] = i < arguments.Length
                    ? Change(arguments[i], parameters[i].ParameterType)
                    : parameters[i].HasDefaultValue ? parameters[i].DefaultValue : null;
            return converted;
        }

        private static object Change(object value, Type type)
        {
            if (value == null || type.IsInstanceOfType(value))
                return value;
            type = Nullable.GetUnderlyingType(type) ?? type;
            if (type.IsEnum)
                return Enum.ToObject(type, value);
            return System.Convert.ChangeType(value, type, CultureInfo.InvariantCulture);
        }

        private static Exception Unwrap(Exception exception)
        {
            while (exception is TargetInvocationException && exception.InnerException != null)
                exception = exception.InnerException;
            return exception;
        }

        private static string Show(object[] arguments) =>
            string.Join(", ", arguments.Select(argument => argument is string text ? "\"" + text + "\""
                : argument == null ? "null" : System.Convert.ToString(argument, CultureInfo.InvariantCulture)));

        private static string FirstFrames(Exception exception) =>
            string.Join("\n", (exception.StackTrace ?? "").Split('\n')
                .Where(line => !line.Contains("NUnit.Framework") && !line.Contains("System.Reflection")
                    && !line.Contains("System.RuntimeMethodHandle") && !line.Contains("Runner."))
                .Take(3).Select(line => "      " + line.Trim()));
    }
}

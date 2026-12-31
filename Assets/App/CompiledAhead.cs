using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using UnityEngine.Assemblies;

namespace Overdue.App
{
    /// <summary>
    /// Has the methods of the program compiled on a thread of its own, once as it begins. Otherwise Mono compiles each as
    /// it is called for the first time, and the frame in which somebody talks, picks something up or opens a window for
    /// the first time waits for hundreds of them.
    /// </summary>
    internal sealed class CompiledAhead : IDisposable
    {
        private const string OURS = "Overdue.", TESTS = "Tests", UNITY = "UnityEngine";

        private const BindingFlags ALL = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
            | BindingFlags.Static | BindingFlags.DeclaredOnly;

        // Those that Mono has no code for, or makes only for the types that somebody fills in.
        private const MethodAttributes WITHOUT_CODE = MethodAttributes.Abstract | MethodAttributes.PinvokeImpl;

        private readonly Thread thread;
        private volatile bool isOver;

        /// <summary>To be made on Unity's own thread.</summary>
        public CompiledAhead(IEnumerable<Assembly> assemblies)
        {
            Type[][] types = assemblies.Select(one => one.GetTypes()).ToArray();

            // To compile a method makes the static fields of its type, and some of these ask Unity for something, which
            // only this thread may do.
            foreach (Type type in types.Where(some => some.Length > 0 && NeedsUnity(some[0].Assembly))
                .SelectMany(some => some).Where(type => type.TypeInitializer != null && !type.ContainsGenericParameters))
            {
                RuntimeHelpers.RunClassConstructor(type.TypeHandle);
            }

            thread = new Thread(() => Compile(types.SelectMany(some => some)))
            {
                Name = "Compiled ahead", IsBackground = true, Priority = ThreadPriority.BelowNormal,
            };
            thread.Start();
        }

        /// <summary>How many methods have been compiled, and how many could not be.</summary>
        public int Compiled { get; private set; }

        public int Failed { get; private set; }

        /// <summary>The assemblies of the program that are there, without those of its tests.</summary>
        public static IEnumerable<Assembly> OfTheProgram() => CurrentAssemblies.GetLoadedAssemblies()
            .Where(one => one.GetName().Name.StartsWith(OURS, StringComparison.Ordinal)
                && !one.GetName().Name.Contains(TESTS));

        /// <summary>Waits until all is done.</summary>
        public void Finish() => thread.Join();

        /// <summary>Ends it, behind the method that is being compiled.</summary>
        public void Dispose()
        {
            isOver = true;
            thread.Join();
        }

        private static bool NeedsUnity(Assembly assembly) => assembly.GetReferencedAssemblies()
            .Any(one => one.Name.StartsWith(UNITY, StringComparison.Ordinal));

        private void Compile(IEnumerable<Type> types)
        {
            foreach (MethodBase method in types.Where(type => !type.ContainsGenericParameters).SelectMany(MethodsOf)
                .TakeWhile(method => !isOver))
            {
                Compile(method);
            }
        }

        private void Compile(MethodBase method)
        {
            try
            {
                method.MethodHandle.GetFunctionPointer();
                Compiled++;
            }
            catch (Exception)
            {
                // Whatever is wrong with it, whoever calls it is told. Nobody may.
                Failed++;
            }
        }

        private static IEnumerable<MethodBase> MethodsOf(Type type) =>
            type.GetMethods(ALL).Cast<MethodBase>().Concat(type.GetConstructors(ALL))
                .Where(method => (method.Attributes & WITHOUT_CODE) == 0 && !method.ContainsGenericParameters);
    }
}

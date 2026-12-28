using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>Who may refer to whom: the picture under "The assemblies" in docs/architecture.md.</summary>
    public sealed class AssemblyTests
    {
        private const string BASICS = "Overdue.Basics";
        private const string CONTRACTS = "Overdue.Contracts";
        private const string PLAY = "Overdue.Play";
        private const string APP = "Overdue.App";
        private const string TOOLS = "Overdue.Tools";
        private const string TESTS = "Overdue.Tests";
        private const string SPACE = "Overdue.Unity.Space";

        // The contracts everybody uses.
        private static readonly string[] SHARED =
        {
            "Overdue.Files", "Overdue.Levels", "Overdue.Stories", "Overdue.Saves", "Overdue.Timing", "Overdue.Holding",
            "Overdue.Showing", "Overdue.Asking", "Overdue.Settings", "Overdue.Chance", "Overdue.Maps",
            "Overdue.Collision", "Overdue.Models", "Overdue.Animations", "Overdue.Sounds", "Overdue.Pictures",
            "Overdue.Painting",
        };

        // The contracts of single parts, in the order of the design's table of parts. Each may name those before it.
        // Whoever puts in a part writes its contract's namespace here.
        private static readonly string[] OF_PARTS =
        {
            "Overdue.Cutscenes", "Overdue.Parties", "Overdue.Shops", "Overdue.Movers", "Overdue.Walks",
            "Overdue.Leading", "Overdue.Particles", "Overdue.Scenes", "Overdue.Dialogs", "Overdue.Mystech",
            "Overdue.Orders", "Overdue.Talks", "Overdue.Skills", "Overdue.Flow", "Overdue.Menus",
            "Overdue.Battles", "Overdue.Screens",
        };

        [Test]
        public void NobodyRefersToWhatItMayNotKnow()
        {
            IReadOnlyList<AssemblyFile> all = ProjectFiles.Assemblies();
            string[] rules = all.Where(IsRules).Select(one => one.Name).ToArray();
            string[] unity = all.Where(IsUnity).Select(one => one.Name).ToArray();
            var below = new[] { BASICS, CONTRACTS };
            string[] forApp = below.Concat(rules).Append(PLAY).Concat(unity).ToArray();

            Assert.That(all, Is.Not.Empty);
            foreach (AssemblyFile one in all.Where(one => !one.Folder.StartsWith("Tests", StringComparison.Ordinal)))
            {
                string[] allowed = one.Name switch
                {
                    BASICS => new string[0],
                    CONTRACTS => new[] { BASICS },
                    PLAY => below.Concat(rules).ToArray(),
                    APP => forApp,
                    TOOLS => forApp.Append(APP).ToArray(),
                    SPACE => below,
                    _ when IsRules(one) => below,
                    _ when IsUnity(one) => below.Append(SPACE).ToArray(),
                    _ => null,
                };
                Assert.That(allowed, Is.Not.Null, $"{one.Name} in {one.Folder} has no place in the design.");
                Assert.That(one.References.Where(IsOurs).Except(allowed), Is.Empty, $"{one.Name} must not know these.");
            }
        }

        [Test]
        public void EverythingUpToPlayIsBuiltWithoutUnity()
        {
            foreach (AssemblyFile one in ProjectFiles.Assemblies())
            {
                bool isPlain = IsRules(one) || new[] { BASICS, CONTRACTS, PLAY, TESTS }.Contains(one.Name);
                Assert.That(one.IsPlain, Is.EqualTo(isPlain), one.Name);
            }
        }

        [Test]
        public void AnAssemblyIsCalledByItsFolder()
        {
            foreach (AssemblyFile one in ProjectFiles.Assemblies())
            {
                bool isTestOfUnity = one.Folder.StartsWith("Tests/Unity", StringComparison.Ordinal);
                string folder = isTestOfUnity ? one.Folder.Substring("Tests/".Length) + "/Tests"
                    : IsRules(one) ? one.Folder.Substring("Rules/".Length) : one.Folder;
                string name = "Overdue." + folder.Replace('/', '.');
                Assert.That(one.Name, Is.EqualTo(name), one.Folder);
            }
        }

        [Test]
        public void AContractNamesOnlySharedOnesAndThoseOfPartsAboveIt()
        {
            foreach (Type type in Assembly.Load(CONTRACTS).GetTypes().Where(type => IsOurs(type.Namespace)))
            {
                int part = Array.IndexOf(OF_PARTS, type.Namespace);
                Assert.That(part >= 0 || SHARED.Contains(type.Namespace), $"{type.Namespace} is in neither list here.");
                foreach (string named in NamedBy(type).Select(other => other.Namespace).Where(IsOurs).Distinct())
                {
                    bool isAbove = part >= 0 && Array.IndexOf(OF_PARTS, named, 0, part + 1) >= 0;
                    Assert.That(isAbove || SHARED.Contains(named) || named == BASICS, $"{type} names {named}.");
                }
            }
        }

        private static bool IsOurs(string name) => name != null && name.StartsWith("Overdue.", StringComparison.Ordinal);

        private static bool IsRules(AssemblyFile one) => one.Folder.StartsWith("Rules/", StringComparison.Ordinal);

        private static bool IsUnity(AssemblyFile one) => one.Folder.StartsWith("Unity/", StringComparison.Ordinal);

        // The types in a type's fields, properties, methods and ancestors, those between angle brackets included.
        private static IEnumerable<Type> NamedBy(Type type)
        {
            const BindingFlags ALL = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
                | BindingFlags.Static | BindingFlags.DeclaredOnly;
            return type.GetFields(ALL).Select(field => field.FieldType)
                .Concat(type.GetProperties(ALL).Select(property => property.PropertyType))
                .Concat(type.GetMethods(ALL).Select(method => method.ReturnType))
                .Concat(type.GetMethods(ALL).Cast<MethodBase>().Concat(type.GetConstructors(ALL))
                    .SelectMany(method => method.GetParameters()).Select(parameter => parameter.ParameterType))
                .Concat(type.GetInterfaces())
                .Append(type.BaseType ?? typeof(object))
                .SelectMany(Parts);
        }

        private static IEnumerable<Type> Parts(Type type) =>
            type.HasElementType ? Parts(type.GetElementType()) : type.GetGenericArguments().SelectMany(Parts).Append(type);
    }
}

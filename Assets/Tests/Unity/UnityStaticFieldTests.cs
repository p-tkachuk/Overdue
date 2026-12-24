using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>No static that can change, in all that needs Unity.</summary>
    public sealed class UnityStaticFieldTests
    {
        [Test]
        public void NothingStaticCanChange() => Assert.That(
            ProjectFiles.Assemblies().Where(one => !one.IsPlain)
                .SelectMany(one => StaticFields.ThatCanChange(Assembly.Load(one.Name))),
            Is.Empty);
    }
}

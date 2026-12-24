using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Overdue.Tests
{
    /// <summary>No static that can change, in all that is built without Unity.</summary>
    public sealed class StaticFieldTests
    {
        [Test]
        public void NothingStaticCanChange()
        {
            IEnumerable<string> plain = ProjectFiles.Assemblies().Where(one => one.IsPlain).Select(one => one.Name);

            Assert.That(plain.SelectMany(name => StaticFields.ThatCanChange(Assembly.Load(name))), Is.Empty);
        }
    }
}

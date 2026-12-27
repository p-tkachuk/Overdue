using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using NUnit.Framework;
using Overdue.Chance;
using Overdue.Painting;
using Overdue.Pictures;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// Pictures that move are let go of once nobody else has them. Unity's Mono cleans its memory in another way than
    /// .NET, and may take a few things for used that are not.
    /// </summary>
    public sealed class PainterMemoryTests
    {
        private const int PICTURES = 60;
        private const int MISTAKEN = 20;

        [Test]
        public void APictureThatNobodyHasAnyMoreIsNotKept()
        {
            var shelf = new PictureShelf();
            IPainter painter = PaintingUnderTest.Painter(shelf, new Dice(1));
            List<WeakReference> all = ShowAndDrop(shelf, painter);
            painter.Advance(0.01f);
            painter.Advance(0.01f);
            for (int time = 0; time < 3; time++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            Assert.That(all.Count(one => one.IsAlive), Is.LessThan(MISTAKEN));
            GC.KeepAlive(painter);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static List<WeakReference> ShowAndDrop(PictureShelf shelf, IPainter painter)
        {
            var all = new List<WeakReference>();
            var cutouts = new List<Cutout>();
            for (int number = 0; number < PICTURES; number++)
            {
                string path = $"moving{number}.gif";
                all.Add(new WeakReference(shelf.Add(path, 8, 8, isMoving: true)));
                painter.Picture(cutouts, path, Vector2.Zero, null, Vector4.One);
                shelf.Set(path, null);
            }

            Assert.That(cutouts.All(one => one.Played != null), Is.True);
            return all;
        }
    }
}

using System.Collections.Generic;
using Overdue.Showing;

namespace Overdue.Flow
{
    /// <summary>What stands on the black of one kind of wait.</summary>
    internal interface IWaitFace
    {
        /// <param name="step">How many whole half seconds the wait has lasted. All that moves goes by it.</param>
        void Paint(List<Cutout> to, int step);
    }
}

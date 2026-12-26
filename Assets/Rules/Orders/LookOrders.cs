using System.Numerics;
using Overdue.Asking;
using Overdue.Levels;

namespace Overdue.Orders
{
    /// <summary>The commands that change how somebody looks.</summary>
    internal static class LookOrders
    {
        // How many words "ScaleEntity" has with one scale for all axes, and with one for each.
        private const int WITH_ONE_SCALE = 2;
        private const int WITH_THREE_SCALES = 4;

        public static void AddTo(OrderBook book)
        {
            book.AddForSomebody("AI_SetScale", (level, who, call) => who.Look.Scale = call.Three(1));
            book.AddForSomebody("ScaleEntity", ScaleWhole);
            book.AddForSomebody("ShowEntity", (level, who, call) =>
                who.Look.IsHidden = call.Count > 1 && !call.IsYes(1));
            book.AddForSomebody("ENT_SetColor", (level, who, call) => who.Look.LightByColor(call.Three(1)));
            book.Add("SetPlayerModel", GiveLeaderModel);
        }

        private static void ScaleWhole(EnteredLevel level, Entity who, ICall call)
        {
            if (call.Count == WITH_ONE_SCALE)
            {
                who.Look.Scale = new Vector3((float)call.Number(1));
                who.Look.ScalesWhole = true;
            }
            else if (call.Count == WITH_THREE_SCALES)
            {
                who.Look.Scale = call.Three(1);
                who.Look.ScalesWhole = true;
            }
        }

        private static void GiveLeaderModel(EnteredLevel level, ICall call)
        {
            string model = call.Text(0);
            Entity leader = level.Level.Leader;
            if (leader != null && model.Length > 0)
            {
                leader.Look.Model = model;
            }
        }
    }
}

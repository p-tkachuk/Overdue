using System.Numerics;
using Overdue.Asking;

namespace Overdue.Battles
{
    /// <summary>The lines of the console that do the same whether a battle goes on or not.</summary>
    internal sealed class BattleLines
    {
        // What is asked for when a line names no battle.
        private const string UNNAMED = "0";

        private readonly IRequests requests;
        private readonly IBattleView view;
        private readonly IBattleMarks marks;

        public BattleLines(IRequests requests, IBattleView view, IBattleMarks marks)
        {
            this.requests = requests;
            this.view = view;
            this.marks = marks;
        }

        public void AddTo(ICommands console)
        {
            console.Add("battlestart", call => requests.Fight(call.Rest.Length > 0 ? call.Rest : UNNAMED));
            console.Add("showbattlegrid", call => marks.IsNetShown = call.Number(0) != 0.0);
            console.Add("cylcam_yawbounds", call => view.KeepWithin(call.Whole(0), call.Whole(1)));
            console.Add("bedvoladj", MoveView);
        }

        private void MoveView(ICall call)
        {
            float way = (float)call.Number(1);
            switch (call.Text(0))
            {
                case "x":
                    view.Move(new Vector3(way, 0f, 0f));
                    break;
                case "y":
                    view.Move(new Vector3(0f, way, 0f));
                    break;
                case "z":
                    view.Move(new Vector3(0f, 0f, way));
                    break;
            }
        }
    }
}

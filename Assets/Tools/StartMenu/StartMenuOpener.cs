using Overdue.App;
using Overdue.Tools.Flying;
using Overdue.Tools.Interface;
using UnityEngine;

namespace Overdue.Tools.StartMenu
{
    /// <summary>Shows the start menu as the program begins. It is in the scene Main, beside the program.</summary>
    public sealed class StartMenuOpener : MonoBehaviour
    {
        [SerializeField] private Program program;
        [SerializeField] private MapFlight flight;

        private void Start()
        {
            UiKit.EnsureEventSystem(transform);
            StartScreen.Create(transform, program.Folder, program.Choices, program.KeepChoices, Begin);
        }

        // As long as there is no new game to begin, the list of maps is all there is.
        private void Begin()
        {
            program.Open();
            flight.Open();
        }
    }
}

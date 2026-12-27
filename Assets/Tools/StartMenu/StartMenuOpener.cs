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

        // As long as the game's own menu is not there, a list of maps is, from which a new game can begin too.
        private void Begin()
        {
            program.Open();
            flight.Open();
        }
    }
}

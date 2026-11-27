using UnityEngine;
using UnityEngine.EventSystems;

namespace Wickfall.Menu
{
    /// <summary>
    /// Put on any selectable inside the Options panel: the UI "Cancel" action
    /// (Esc / gamepad B) closes the panel and returns to the main menu.
    /// </summary>
    public class MenuCancelRelay : MonoBehaviour, ICancelHandler
    {
        public MainMenuController menu;

        public void OnCancel(BaseEventData eventData)
        {
            if (menu != null) menu.CloseOptions();
        }
    }
}

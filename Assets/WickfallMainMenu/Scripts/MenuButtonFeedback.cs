using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Wickfall.Menu
{
    /// <summary>
    /// Hovering a button selects it (so mouse and keyboard share the same highlight)
    /// and the label colour follows the state: normal / selected / disabled.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class MenuButtonFeedback : MonoBehaviour, IPointerEnterHandler
    {
        public Text label;
        public Color normalColor = new Color(0.84f, 0.80f, 0.70f, 1f);
        public Color selectedColor = new Color(1f, 0.67f, 0.27f, 1f);
        public Color disabledColor = new Color(0.43f, 0.39f, 0.35f, 1f);

        Button button;

        void Awake()
        {
            button = GetComponent<Button>();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (button.IsInteractable() && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(gameObject);
        }

        void Update()
        {
            if (label == null) return;
            bool selected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
            label.color = !button.IsInteractable() ? disabledColor : (selected ? selectedColor : normalColor);
        }
    }
}

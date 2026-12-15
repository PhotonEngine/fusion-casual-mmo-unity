using TMPro;
using UnityEngine;

namespace FusionCasualMMO
{
    public class UIInteraction : MonoBehaviour
    {
        // PRIVATE MEMBERS

        [SerializeField]
        private CanvasGroup _canvasGroup;
        [SerializeField]
        private Transform _interactionGroup;
        [SerializeField]
        private TextMeshProUGUI _interactionText;
        [SerializeField]
        private GameObject _interactionButton;

        private IInteractable _lastInteractable;

        // PUBLIC METHODS

        public void ShowInteraction(IInteractable interactable)
        {
            if (interactable == null)
            {
                _lastInteractable = null;
                _canvasGroup.alpha = 0f;
                _interactionButton.SetActive(false);
                return;
            }

            if (_lastInteractable != interactable)
            {
                _interactionText.text = interactable.Name;
            }

            _canvasGroup.alpha = 1f;
            _lastInteractable = interactable;

            var screenPosition = Camera.main.WorldToScreenPoint(interactable.Position);
            _interactionGroup.position = screenPosition;

            if (Application.isMobilePlatform && Application.isEditor == false)
            {
                _interactionButton.SetActive(true);
            }
        }
    }
}

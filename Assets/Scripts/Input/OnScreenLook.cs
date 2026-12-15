using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;

namespace FusionCasualMMO
{
    public class OnScreenLook : OnScreenControl, IPointerDownHandler, IDragHandler
    {
        [InputControl]
        [SerializeField]
        private string _controlPath;

        private RectTransform _rectTransform;
        private Vector2 _pointerPosition;

        // MONOBEHAVIOUR

        private void Awake()
        {
            _rectTransform = GetComponentInParent<RectTransform>();
        }

        // IPointerDownHandler INTERFACE

        void IPointerDownHandler.OnPointerDown(PointerEventData eventData)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_rectTransform, eventData.position, eventData.pressEventCamera, out _pointerPosition);
        }

        // IDragHandler INTERFACE

        void IDragHandler.OnDrag(PointerEventData eventData)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_rectTransform, eventData.position, eventData.pressEventCamera, out Vector2 pointerPosition);

            Vector2 positionDelta = pointerPosition - _pointerPosition;

            _pointerPosition = pointerPosition;

            SendValueToControl(positionDelta);
        }

        // PROTECTED METHODS

        protected override string controlPathInternal
        {
            get => _controlPath;
            set => _controlPath = value;
        }
    }
}

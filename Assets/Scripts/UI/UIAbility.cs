using UnityEngine;
using UnityEngine.UI;

namespace FusionCasualMMO
{
    /// <summary>
    /// Controls the visual representation of an ability's cooldown state through masking and color adjustments.
    /// </summary>
    public class UIAbility : MonoBehaviour
    {
        // PRIVATE MEMBERS

        [SerializeField]
        private Image _icon;
        [SerializeField]
        private Image _frame;
        [SerializeField]
        private RectMask2D _mask;
        [SerializeField]
        private float _maskHeight = 70f;

        // PUBLIC METHODS

        public void SetProgress(float progress)
        {
            bool isActive = progress >= 1f;

            var maskPadding = _mask.padding;
            maskPadding.w = isActive ? _maskHeight : (1f - progress) * _maskHeight;
            _mask.padding = maskPadding;

            var color = _icon.color;
            color.a = isActive ? 1f : 0.7f;
            _icon.color = color;

            color = _frame.color;
            color.a = isActive ? 1f : 0.3f;
            _frame.color = color;
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace FusionCasualMMO
{
    /// <summary>
    /// Automatically adjusts the UI scaling for mobile platforms by modifying the CanvasScaler component.
    /// </summary>
    [RequireComponent(typeof(CanvasScaler))]
    public class UIScaler : MonoBehaviour
    {
        private void Awake()
        {
            if (Application.isMobilePlatform == false)
                return;

            var scaler = GetComponent<CanvasScaler>();

            // Adjust UI scale on mobile platforms so everything is a bit bigger
            scaler.matchWidthOrHeight = 0f;
            scaler.referenceResolution = new Vector2(1700f, 1080f);
        }
    }
}

using UnityEngine;

namespace FusionCasualMMO
{
    public class UILoading : MonoBehaviour
    {
        // PRIVATE MEMBERS

        [SerializeField]
        private CanvasGroup _canvasGroup;
        [SerializeField]
        private float _fadeInDuration = 0.3f;
        [SerializeField]
        private float _fadeOutDuration = 0.5f;

        // MONOBEHAVIOUR

        private void Awake()
        {
            _canvasGroup.alpha = 0f;
        }

        // PUBLIC METHODS

        public async Awaitable ShowLoading()
        {
            await Fade(_canvasGroup.alpha, 1f, _fadeInDuration);
        }

        public async Awaitable HideLoading()
        {
            await Fade(_canvasGroup.alpha, 0f, _fadeOutDuration);
        }

        // PRIVATE METHODS

        private async Awaitable Fade(float from, float to, float duration)
        {
            if (_canvasGroup.alpha == to)
                return;

            float time = 0f;

            while (time < duration)
            {
                time += Time.deltaTime;
                _canvasGroup.alpha = Mathf.Lerp(from, to, time / duration);

                await Awaitable.NextFrameAsync();
            }

            _canvasGroup.alpha = to;
        }
    }
}

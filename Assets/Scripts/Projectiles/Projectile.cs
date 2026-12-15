using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Visual representation of a projectile. Projectiles are controlled by the ProjectileHandler script where networked data resides.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        // PUBLIC MEMBERS

        public float Radius = 0.2f;
        public float Gravity = 14f;
        public LayerMask HitMask;
        public float Lifetime = 4f;
        public float LifetimeAfterHit = 2f;

        // PRIVATE MEMBERS

        [SerializeField]
        private GameObject _hitEffect;
        [SerializeField]
        private GameObject _visualsRoot;

        private bool _hitEffectVisible;

        // PUBLIC METHODS

        public void ShowHitEffect()
        {
            if (_hitEffectVisible == true)
                return;

            if (_hitEffect != null)
            {
                _hitEffect.SetActive(true);
            }

            if (_visualsRoot != null)
            {
                _visualsRoot.SetActive(false);
            }

            _hitEffectVisible = true;
        }

        // MONOBEHAVIOUR

        protected void Awake()
        {
            if (_hitEffect != null)
            {
                _hitEffect.SetActive(false);
            }
        }
    }
}

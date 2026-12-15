using System;
using UnityEngine;

namespace FusionCasualMMO
{
    public class SendPriorityByDistance : ContextBehaviour<SceneContext>
    {
        public int CurrentPriority => _currentTier >= 0 ? _priorityTiers[_currentTier].Priority : -1;

        [SerializeField]
        private float _updateInterval = 2f;
        [SerializeField, Tiers]
        private Tier[] _priorityTiers =
        {
            new Tier { MaxDistance = 20.0f,                  Priority = 1 },
            new Tier { MaxDistance = 50.0f,                  Priority = 2 },
            new Tier { MaxDistance = 100.0f,                 Priority = 3 },
            new Tier { MaxDistance = float.PositiveInfinity, Priority = 4 },
        };

        private float _updateCooldown;
        private int _currentTier = -1;

        public override void Render()
        {
            if (HasStateAuthority)
            {
                // Priority is valid only for proxy objects. Reset the tier so the priority
                // is set again right away when the object becomes a proxy (e.g. after enemy authority transfer).
                _currentTier = -1;
                _updateCooldown = 0f;
                return;
            }

            _updateCooldown -= Time.deltaTime;
            if (_updateCooldown > 0f)
                return;

            _updateCooldown = _updateInterval;

            if (Context.GameManager == null || Context.GameManager.LocalPlayer == null)
                return;

            var playerTransform =  Context.GameManager.LocalPlayer.transform;
            int targetTier = GetTier(Vector3.SqrMagnitude(playerTransform.position - transform.position));

            if (targetTier >= 0 && targetTier != _currentTier)
            {
                _currentTier = targetTier;
                Object.SetPriority(Runner.LocalPlayer, _priorityTiers[targetTier].Priority);
            }
        }

        private void OnEnable()
        {
            _updateCooldown = 0f;
        }

        private int GetTier(float playerSqrDistance)
        {
            int lastTier = _priorityTiers.Length - 1;

            for (int i = 0; i < lastTier; i++)
            {
                float maxSqrDistance = _priorityTiers[i].MaxDistance * _priorityTiers[i].MaxDistance;
                if (playerSqrDistance < maxSqrDistance)
                    return i;
            }

            return lastTier;
        }

        [Serializable]
        public sealed class Tier
        {
            public float MaxDistance;
            public int   Priority = 1;
        }

        public sealed class TiersAttribute : PropertyAttribute
        {
            public TiersAttribute() : base(true)
            {
            }
        }
    }
}

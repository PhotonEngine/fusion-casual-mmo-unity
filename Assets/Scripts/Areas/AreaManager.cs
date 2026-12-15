using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Manages all Areas in the scene. Tracks and updates player distribution across Areas
    /// and provides methods to query Areas based on position or ID.
    /// </summary>
    public class AreaManager : MonoBehaviour
    {
        // PRIVATE MEMBERS

        [SerializeField]
        private GameManager _gameManager;

        private Area[] _areas;
        private float _updateCooldown;

        // PUBLIC MEMBERS

        public Area GetArea(int areaId)
        {
            if (areaId < 0 || areaId >= _areas.Length)
                return null;

            return _areas[areaId];
        }

        public Area GetArea(Vector3 position)
        {
            for (int i = 0; i < _areas.Length; i++)
            {
                if (_areas[i].IsPointInArea(position))
                    return _areas[i];
            }

            return null;
        }

        // MONOBEHAVIOUR

        private void Awake()
        {
            _areas = GetComponentsInChildren<Area>();

            // Assign a unique Id to each Area
            for (int i = 0; i < _areas.Length; i++)
            {
                _areas[i].AreaId = i;
            }
        }

        private void Update()
        {
            _updateCooldown -= Time.deltaTime;
            if (_updateCooldown < 0f)
            {
                // Reset player counts for all Areas
                for (int i = 0; i < _areas.Length; i++)
                {
                    _areas[i].PlayerCount = 0;
                }

                // Update player counts based on their Area Ids
                if (_gameManager.Runner != null && _gameManager.Runner.Exists(_gameManager.Object))
                {
                    foreach (var playerPair in _gameManager.AllPlayerInfos)
                    {
                        int areaId = playerPair.Value.AreaId;
                        if (areaId >= 0)
                        {
                            _areas[areaId].PlayerCount++;
                        }
                    }
                }

                // Reset the cooldown timer to 1 second
                _updateCooldown = 1f;
            }
        }
    }
}

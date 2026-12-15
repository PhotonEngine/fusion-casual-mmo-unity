using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Represents a specific location in the game world. An Area is defined by one or more bounds and can contain enemy
    /// spawners. Agents use an AreaSensor to determine which Area they are in.
    /// This information is used to scale the number of enemies and their difficulty level.
    /// </summary>
    public class Area : MonoBehaviour
    {
        // PUBLIC MEMBERS

        public int            AreaId                { get; set; }
        public string         Name                  =>  _areaName;
        public int            PlayerCount           { get; set; }
        public bool           ShowEntryNotification => _showEntryNotification;
        public bool           AllowSprint           => _allowSprint;
        public EnemySpawner[] EnemySpawners         => _enemySpawners;
        public int            Level                 => Mathf.FloorToInt(PlayerCount * 0.25f);

        // PRIVATE MEMBERS

        [SerializeField]
        private string _areaName;
        [SerializeField]
        private bool _showEntryNotification = true;
        [SerializeField]
        private bool _allowSprint = true;
        [SerializeField]
        private Bounds[] _bounds;

        private EnemySpawner[] _enemySpawners;

        // PUBLIC METHODS

        public bool IsPointInArea(Vector3 point)
        {
            // Move point to local space
            point -= transform.position;

            // Check if the point is contained within any of the bounds
            for (int i = 0; i < _bounds.Length; i++)
            {
                if (_bounds[i].Contains(point))
                    return true;
            }

            return false;
        }

        // MONOBEHAVIOUR

        private void Awake()
        {
            // Assign this area to all child EnemySpawners
            _enemySpawners = GetComponentsInChildren<EnemySpawner>();
            for (int i = 0; i < _enemySpawners.Length; i++)
            {
                _enemySpawners[i].Area = this;
            }
        }

        // DEBUG

        private void OnDrawGizmosSelected()
        {
            // Show area bounds in the Scene view
            for (int i = 0; i < _bounds.Length; i++)
            {
                var center = transform.position + _bounds[i].center;
                var size = _bounds[i].extents * 2f;

                Gizmos.color = new Color(1f, 1f, 1f, 0.5f);
                Gizmos.DrawCube(center, size);

                Gizmos.color = Color.white;
                Gizmos.DrawWireCube(center, size);
            }
        }
    }
}

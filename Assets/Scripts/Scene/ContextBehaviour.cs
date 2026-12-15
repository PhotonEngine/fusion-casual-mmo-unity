using UnityEngine;
using Fusion;

namespace FusionCasualMMO
{
    public abstract class ContextBehaviour<T> : NetworkBehaviour where T : MonoBehaviour
    {
        private T _context;

        public T Context
        {
            get
            {
                if (_context == null)
                {
                    _context = Runner.SimulationUnityScene.FindComponent<T>();
                }

                return _context;
            }
        }
    }
}

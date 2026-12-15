using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Sensor that detects and updates the area an agent is currently in.
    /// </summary>
    public class AreaSensor : Sensor
    {
        // PRIVATE MEMBERS

        private Vector3 _lastPosition;

        // Sensor INTERFACE

        protected override void OnProcess(NetworkRunner runner)
        {
            // Skip processing if entity hasn't moved enough since last check
            if (_lastPosition != default && Vector3.SqrMagnitude(Owner.KCC.Position - _lastPosition) < 16f)
                return;

            _lastPosition = Owner.KCC.Position;
            var area = Owner.Context.AreaManager.GetArea(_lastPosition);

            if (area != null)
            {
                // Only new valid area can replace the old one
                Owner.AreaId = area.AreaId;
            }
        }
    }
}

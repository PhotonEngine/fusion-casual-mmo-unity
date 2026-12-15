using Fusion;

namespace FusionCasualMMO
{
    /// <summary>
    /// Component used for validating maximum movement speed of networked entities in Fusion plugin.
    /// </summary>
    public class SpeedValidation : NetworkBehaviour
    {
        [PluginCodeExportSettings(PluginExportOptions.Export)]
        public float MaxSpeed = 20.0f;

        // The implementation is done in Fusion Plugin solution.
    }
}

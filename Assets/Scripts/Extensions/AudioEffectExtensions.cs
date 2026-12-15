namespace FusionCasualMMO
{
    public static class AudioEffectExtensions
    {
        /// <summary>
        /// Attempts to play a sound using the provided audio setup through an array of AudioEffect components.
        /// </summary>
        /// <param name="effects">Array of AudioEffect components to use for playback</param>
        /// <param name="setup">Audio configuration containing clips and settings</param>
        /// <param name="force">Behavior to apply when no free audio effects are available</param>
        /// <returns>True if sound was successfully played, false otherwise</returns>
        public static bool PlaySound(this AudioEffect[] effects, AudioSetup setup, EForceBehaviour force = EForceBehaviour.None)
        {
            if (effects == null)
                return false;

            if (setup.Clips == null || setup.Clips.Length == 0)
                return false;

            // Track the best candidate for forced playback
            AudioEffect bestPlayingEffect = null;
            float bestTime = 0.5f;

            for (int i = 0; i < effects.Length; i++)
            {
                var audioEffect = effects[i];

                // Use first available non-playing effect
                if (audioEffect.IsPlaying == false)
                {
                    audioEffect.Play(setup);
                    return true;
                }

                bool chooseAudioEffect = false;

                // Apply force behavior logic to select the best playing effect to interrupt
                switch (force)
                {
                    case EForceBehaviour.ForceDifferentSetup:
                        chooseAudioEffect = audioEffect.AudioSource.time > bestTime && audioEffect.CurrentSetup != setup;
                        break;
                    case EForceBehaviour.ForceSameSetup:
                        chooseAudioEffect = audioEffect.AudioSource.time > bestTime && audioEffect.CurrentSetup == setup;
                        break;
                    case EForceBehaviour.ForceAny:
                        chooseAudioEffect = audioEffect.AudioSource.time > bestTime;
                        break;
                }

                if (chooseAudioEffect)
                {
                    bestPlayingEffect = audioEffect;
                    bestTime = audioEffect.AudioSource.time;
                }
            }

            if (force == EForceBehaviour.None)
                return false; // No free audio effect

            // Interrupt the best candidate if found
            if (bestPlayingEffect != null)
            {
                bestPlayingEffect.Play(setup, force);
                return true;
            }

            return false;
        }
    }
}

namespace FusionCasualMMO
{
    /// <summary>
    /// Some code from Player class is shared between Unity client code and custom plugin code.
    /// This allows for consistent behaviour regardless of custom plugin involvement.
    /// </summary>
    public partial class Player
    {
        public void AddXP(int xp)
        {
            // When custom plugin is involved, xp gain and level up is handled directly on the plugin side.
            // With AllowPrediction set to false in [Networked] attribute, the property won't be modified on the client.
            _xp += xp;

            var levelData = _progressData.GetLevelData(_level);
            if (_xp >= levelData.XP)
            {
                // Level up
                _xp -= levelData.XP;
                _level++;

                // Level up heals player
                Health.Heal(1000);
            }
        }

        public void OnKillConfirmed(Agent victim)
        {
            if (victim is not Enemy enemy)
                return;

            // Handle kill rewards for enemy NPCs
            AddXP(enemy.KillXP);
        }
    }
}

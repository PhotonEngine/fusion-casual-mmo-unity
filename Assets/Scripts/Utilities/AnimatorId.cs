using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Centralized collection of animator parameter IDs used throughout the game.
    /// These IDs are pre-computed using StringToHash for efficient runtime performance.
    /// </summary>
    public static class AnimatorId
    {
        public static readonly int Speed        = Animator.StringToHash("Speed");
        public static readonly int Grounded     = Animator.StringToHash("Grounded");
        public static readonly int MeleeAttack  = Animator.StringToHash("MeleeAttack");
        public static readonly int RangedAttack = Animator.StringToHash("RangedAttack");
        public static readonly int AttackId     = Animator.StringToHash("AttackId");
        public static readonly int Dash         = Animator.StringToHash("Dash");
        public static readonly int Hit          = Animator.StringToHash("Hit");
        public static readonly int IsOpen       = Animator.StringToHash("IsOpen");
        public static readonly int Respawn      = Animator.StringToHash("Respawn");
    }
}

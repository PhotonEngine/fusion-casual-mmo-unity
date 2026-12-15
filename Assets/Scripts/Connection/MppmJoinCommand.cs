using System;
using Fusion;
using UnityEngine;

namespace FusionCasualMMO
{
    /// <summary>
    /// Multiplayer Play Mode command sent by the main Editor after it connects.
    /// Virtual Players that receive it join the same session.
    /// </summary>
    [Serializable]
    public class MppmJoinCommand : FusionMppmCommand
    {
        public string SessionName;

        public override void Execute()
        {
            if (Application.isPlaying == false)
                return;

            var gameMenu = UnityEngine.Object.FindAnyObjectByType<UIGameMenu>();
            if (gameMenu == null)
                return;

            gameMenu.JoinSession(SessionName);
        }
    }
}

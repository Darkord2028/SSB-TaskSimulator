using UnityEngine;

namespace SSB
{
    public struct BotInput
    {
        public Vector2 Movement;
        public bool JumpPressed;
        public bool TryPickUp;
        public bool TryPlace;
        public bool PassItemPressed;
        public bool HintPressed;
        public bool TeleportPressed;

        public void Reset()
        {
            JumpPressed = false;
            TryPickUp = false;
            TryPlace = false;
            PassItemPressed = false;
            HintPressed = false;
            TeleportPressed = false;
        }
    }
}
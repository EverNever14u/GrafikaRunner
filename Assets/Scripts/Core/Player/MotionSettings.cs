using System;

namespace ToTheStars.Core.Player
{
    [Serializable]
    public class MotionSettings
    {
        public float gravity = 20f;
        public float diveGravityMultiplier = 2.5f;
        public float linearDrag = 0.02f;
        public float startSpeed = 10f;
        public float minForwardSpeed = 4f;
        public float maxSpeed = 100f;
        public float lateralSpeed = 18f;
        public float trackHalfWidth = 36f;

        public MotionSettings Clone() => (MotionSettings)MemberwiseClone();
    }
}

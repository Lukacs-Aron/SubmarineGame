using Silk.NET.Maths;

namespace SubmarineGame
{
    internal enum CameraMode
    {
        ThirdPerson,
        Cockpit
    }

    internal class CameraDescriptor
    {
        private const float ThirdPersonDistance = 9.0f;
        private const float ThirdPersonHeight = 3.5f;

        private const float CockpitForwardOffset = 1.1f;
        private const float CockpitHeightOffset = 0.45f;
        private const float CockpitLookAheadDistance = 10.0f;

        public CameraMode Mode { get; private set; } = CameraMode.ThirdPerson;

        public Vector3D<float> Position { get; private set; } = new Vector3D<float>(0.0f, 4.0f, -9.0f);
        public Vector3D<float> Target { get; private set; } = Vector3D<float>.Zero;
        public Vector3D<float> UpVector { get; } = Vector3D<float>.UnitY;

        public void ToggleMode()
        {
            Mode = (Mode == CameraMode.ThirdPerson) ? CameraMode.Cockpit : CameraMode.ThirdPerson;
        }

        public void Update(Submarine submarine)
        {
            Vector3D<float> forward = submarine.Forward;

            if (Mode == CameraMode.ThirdPerson)
            {
                Position = submarine.Position - forward * ThirdPersonDistance + UpVector * ThirdPersonHeight;
                Target = submarine.Position;
            }
            else
            {
                Position = submarine.Position + forward * CockpitForwardOffset + UpVector * CockpitHeightOffset;
                Target = Position + forward * CockpitLookAheadDistance;
            }
        }
    }
}
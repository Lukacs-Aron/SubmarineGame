using Silk.NET.Maths;

namespace SubmarineGame
{
    internal class Treasure
    {
        public const float CollisionRadius = 1.6f;
        private const float SpinSpeedRad = 1.2f;
        private const float BobAmplitude = 0.25f;
        private const float BobFrequency = 2.0f;

        private readonly Vector3D<float> basePosition;
        private float elapsedTime;

        public Vector3D<float> Position { get; private set; }
        public float RotationY { get; private set; }
        public bool IsCollected { get; set; }

        public Treasure(Vector3D<float> position, float initialPhase = 0.0f)
        {
            basePosition = position;
            Position = position;
            elapsedTime = initialPhase;
            IsCollected = false;
        }

        public void Update(float deltaTime)
        {
            if (IsCollected)
                return;

            elapsedTime += deltaTime;
            RotationY += SpinSpeedRad * deltaTime;

            float bobY = MathF.Sin(elapsedTime * BobFrequency) * BobAmplitude;
            Position = new Vector3D<float>(basePosition.X, basePosition.Y + bobY, basePosition.Z);
        }

        public void Reset()
        {
            IsCollected = false;
            Position = basePosition;
        }

        public Matrix4X4<float> GetModelMatrix()
        {
            return Matrix4X4.CreateRotationY(RotationY) * Matrix4X4.CreateTranslation(Position);
        }
    }
}
using Silk.NET.Maths;

namespace SubmarineGame
{
    internal class Jellyfish
    {
        public const float CollisionRadius = 1.4f;
        public const float DamageAmount = 20.0f;

        private const float WorldRadiusLimit = 46.0f;
        private const float BobAmplitude = 0.8f;
        private const float BobFrequency = 1.5f;

        private readonly Vector3D<float> initialPosition;
        private readonly Vector3D<float> initialDirection;
        private readonly float speed;
        private readonly float baseY;
        private readonly float phaseOffset;
        private float elapsedTime;

        public Vector3D<float> Position { get; set; }
        public Vector3D<float> Direction { get; set; }

        public Jellyfish(Vector3D<float> position, Vector3D<float> direction, float speed, float phaseOffset = 0.0f)
        {
            initialPosition = position;
            initialDirection = Vector3D.Normalize(new Vector3D<float>(direction.X, 0.0f, direction.Z));
            this.speed = speed;
            baseY = position.Y;
            this.phaseOffset = phaseOffset;

            Position = position;
            Direction = initialDirection;
        }

        public void Update(float deltaTime)
        {
            elapsedTime += deltaTime;

            Vector3D<float> pos = Position + Direction * (speed * deltaTime);

            pos.Y = baseY + MathF.Sin(elapsedTime * BobFrequency + phaseOffset) * BobAmplitude;

            Vector3D<float> dir = Direction;
            if (MathF.Abs(pos.X) > WorldRadiusLimit)
            {
                pos.X = Math.Clamp(pos.X, -WorldRadiusLimit, WorldRadiusLimit);
                dir.X = -dir.X;
            }
            if (MathF.Abs(pos.Z) > WorldRadiusLimit)
            {
                pos.Z = Math.Clamp(pos.Z, -WorldRadiusLimit, WorldRadiusLimit);
                dir.Z = -dir.Z;
            }

            Position = pos;
            Direction = dir;
        }

        public void Reset()
        {
            Position = initialPosition;
            Direction = initialDirection;
            elapsedTime = 0.0f;
        }

        public Matrix4X4<float> GetModelMatrix()
        {
            return Matrix4X4.CreateTranslation(Position);
        }

        public static void ResolvePairCollision(Jellyfish a, Jellyfish b)
        {
            Vector3D<float> delta = a.Position - b.Position;
            float distSq = delta.LengthSquared;
            float minDist = CollisionRadius * 2.0f;

            if (distSq >= minDist * minDist || distSq < 0.0001f)
                return;

            float dist = MathF.Sqrt(distSq);
            Vector3D<float> normal = delta / dist;

            float overlap = minDist - dist;
            Vector3D<float> push = new Vector3D<float>(normal.X, 0.0f, normal.Z) * (overlap * 0.5f);
            a.Position += push;
            b.Position -= push;

            Vector3D<float> flatNormal = Vector3D.Normalize(new Vector3D<float>(normal.X, 0.0f, normal.Z));
            a.Direction = Vector3D.Normalize(Reflect(a.Direction, flatNormal));
            b.Direction = Vector3D.Normalize(Reflect(b.Direction, -flatNormal));
        }

        private static Vector3D<float> Reflect(Vector3D<float> v, Vector3D<float> n)
        {
            return v - 2.0f * Vector3D.Dot(v, n) * n;
        }
    }
}
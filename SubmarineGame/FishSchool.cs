using Silk.NET.Maths;

namespace SubmarineGame
{
    internal class FishSchool
    {
        private readonly Vector3D<float> orbitCenter;
        private readonly float radiusX;
        private readonly float radiusZ;
        private readonly float orbitSpeedRad;
        private readonly List<Vector3D<float>> localOffsets = new();

        private float angleRad;

        public FishSchool(Vector3D<float> orbitCenter,float radiusX, float radiusZ, float orbitSpeedRad, int fishCount, float initialAngleRad = 0.0f)
        {
            this.orbitCenter = orbitCenter;
            this.radiusX = radiusX;
            this.radiusZ = radiusZ;
            this.orbitSpeedRad = orbitSpeedRad;
            angleRad = initialAngleRad;

            var rng = new Random(fishCount * 31 + (int)(initialAngleRad * 100));
            for (int i = 0; i < fishCount; i++)
            {
                float ox = (float)(rng.NextDouble() * 4.0 - 2.0);
                float oy = (float)(rng.NextDouble() * 2.0 - 1.0);
                float oz = (float)(rng.NextDouble() * 4.0 - 2.0);
                localOffsets.Add(new Vector3D<float>(ox, oy, oz));
            }
        }

        public void Update(float deltaTime)
        {
            angleRad += orbitSpeedRad * deltaTime;
        }

        public IEnumerable<Matrix4X4<float>> GetFishModelMatrices()
        {
            float cx = orbitCenter.X + MathF.Cos(angleRad) * radiusX;
            float cz = orbitCenter.Z + MathF.Sin(angleRad) * radiusZ;
            Vector3D<float> schoolCenter = new(cx, orbitCenter.Y, cz);

            float tx = -MathF.Sin(angleRad) * radiusX;
            float tz = MathF.Cos(angleRad) * radiusZ;
            float yaw = MathF.Atan2(tx, tz);

            Matrix4X4<float> rotation = Matrix4X4.CreateRotationY(yaw);

            foreach (var offset in localOffsets)
            {
                Vector3D<float> fishPos = schoolCenter + offset;
                yield return rotation * Matrix4X4.CreateTranslation(fishPos);
            }
        }
    }
}
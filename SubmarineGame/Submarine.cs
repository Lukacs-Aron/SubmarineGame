using Silk.NET.Input;
using Silk.NET.Maths;

namespace SubmarineGame
{
    internal class Submarine
    {
        private const float MoveSpeed = 8.0f;
        private const float VerticalSpeed = 5.0f;
        private const float TurnSpeedRad = 1.8f;

        private const float WorldRadiusLimit = 50.0f;
        private const float MinDepthY = -3.8f;
        private const float MaxDepthY = 12.0f;

        public const float MaxHealth = 100.0f;
        public const float MaxOxygen = 120.0f;
        private const float OxygenDrainPerSecond = 1.0f;
        private const float InvincibilityDuration = 1.5f;
        public const float CollisionRadius = 1.5f;

        public Vector3D<float> Position { get; private set; }
        public float YawRad { get; private set; }
        public float Health { get; private set; }
        public float Oxygen { get; private set; }
        public float InvincibilityTimer { get; private set; }

        public bool IsInvincible => InvincibilityTimer > 0.0f;

        public Vector3D<float> Forward => new Vector3D<float>(MathF.Sin(YawRad), 0.0f, MathF.Cos(YawRad));

        public Submarine()
        {
            Reset();
        }

        public void Reset()
        {
            Position = new Vector3D<float>(0.0f, 1.0f, 0.0f);
            YawRad = 0.0f;
            Health = MaxHealth;
            Oxygen = MaxOxygen;
            InvincibilityTimer = 0.0f;
        }

        public void Update(float deltaTime, IKeyboard? keyboard)
        {
            Oxygen = MathF.Max(0.0f, Oxygen - OxygenDrainPerSecond * deltaTime);

            if (InvincibilityTimer > 0.0f)
                InvincibilityTimer = MathF.Max(0.0f, InvincibilityTimer - deltaTime);

            if (keyboard == null)
                return;

            if (keyboard.IsKeyPressed(Key.A))
                YawRad += TurnSpeedRad * deltaTime;
            if (keyboard.IsKeyPressed(Key.D))
                YawRad -= TurnSpeedRad * deltaTime;

            Vector3D<float> pos = Position;
            if (keyboard.IsKeyPressed(Key.W))
                pos += Forward * (MoveSpeed * deltaTime);
            if (keyboard.IsKeyPressed(Key.S))
                pos -= Forward * (MoveSpeed * deltaTime);

            if (keyboard.IsKeyPressed(Key.Space) || keyboard.IsKeyPressed(Key.E))
                pos.Y += VerticalSpeed * deltaTime;
            if (keyboard.IsKeyPressed(Key.ShiftLeft) || keyboard.IsKeyPressed(Key.Q))
                pos.Y -= VerticalSpeed * deltaTime;

            pos.X = Math.Clamp(pos.X, -WorldRadiusLimit, WorldRadiusLimit);
            pos.Z = Math.Clamp(pos.Z, -WorldRadiusLimit, WorldRadiusLimit);
            pos.Y = Math.Clamp(pos.Y, MinDepthY, MaxDepthY);

            Position = pos;
        }

        public void TakeDamage(float amount)
        {
            if (IsInvincible)
                return;

            Health = MathF.Max(0.0f, Health - amount);
            InvincibilityTimer = InvincibilityDuration;
        }

        public Matrix4X4<float> GetModelMatrix()
        {
            return Matrix4X4.CreateRotationY(YawRad) * Matrix4X4.CreateTranslation(Position);
        }
    }
}
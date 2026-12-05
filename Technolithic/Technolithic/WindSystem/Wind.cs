using Microsoft.Xna.Framework;
using System;

namespace Technolithic
{
    // Visual wind: follows the gameplay wind speed smoothly, adds gusts and gust patches carried over the map.
    // It blows only left or right: that is what reads well from the top-down camera.
    public class Wind
    {
        private const float NoiseStretch = 2.5f;

        private readonly WindSettings settings;

        private readonly FastNoiseLite gustNoise = CreateNoise(seed: 1);
        private readonly FastNoiseLite patchNoise = CreateNoise(seed: 2);

        private float targetVelocity;
        private float steadyVelocity;
        private float time;

        public WindDirection Direction { get; private set; }

        // Positive blows to the right, negative to the left; 1 is a strong wind before gusts
        public float Velocity { get; private set; }

        public float Strength => MathF.Abs(Velocity);

        // How far the air has moved; patterns carried by the wind scroll with it without jumps
        public float Travel { get; private set; }

        public Wind(WindSettings settings, float strength, WindDirection direction)
        {
            this.settings = settings;

            SetTarget(strength, direction);
            steadyVelocity = targetVelocity;
            Velocity = steadyVelocity * GetGustFactor();
        }

        public static WindDirection NextDirection(WindDirection current, float flipChance, float roll)
        {
            return roll < flipChance ? current.Opposite() : current;
        }

        public void SetTarget(float strength, WindDirection direction)
        {
            Direction = direction;
            targetVelocity = strength * direction.Sign();
        }

        public void Update(float deltaTime)
        {
            time += deltaTime;

            steadyVelocity = MoveTowards(steadyVelocity, targetVelocity, settings.ChangeRate * deltaTime);
            Velocity = steadyVelocity * GetGustFactor();

            Travel += Velocity * deltaTime;
        }

        // 0 between gust patches, 1 in the middle of one
        public float GetPatchGust(Vector2 position)
        {
            GustSettings gusts = settings.Gusts;

            float x = (position.X - gusts.PatchSpeed * Travel) / gusts.PatchSize;
            float y = position.Y / gusts.PatchSize;

            return 0.5f + 0.5f * Stretch(patchNoise.GetNoise(x, y, time * gusts.PatchEvolution));
        }

        private float GetGustFactor()
        {
            return 1 + settings.Gusts.Strength * Stretch(gustNoise.GetNoise(time * settings.Gusts.Frequency, 0));
        }

        // Perlin noise seldom leaves ±0.4; stretched, gusts reach their full strength instead of staying mild
        private static float Stretch(float noise)
        {
            return MathHelper.Clamp(noise * NoiseStretch, -1, 1);
        }

        private static FastNoiseLite CreateNoise(int seed)
        {
            FastNoiseLite noise = new FastNoiseLite(seed);
            noise.SetNoiseType(FastNoiseLite.NoiseType.Perlin);
            noise.SetFractalType(FastNoiseLite.FractalType.FBm);
            noise.SetFractalOctaves(2);
            noise.SetFrequency(1);
            return noise;
        }

        private static float MoveTowards(float current, float target, float maxDelta)
        {
            float difference = target - current;

            if (MathF.Abs(difference) <= maxDelta)
                return target;

            return current + MathF.Sign(difference) * maxDelta;
        }
    }
}

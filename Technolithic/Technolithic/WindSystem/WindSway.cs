using Microsoft.Xna.Framework;
using System;

namespace Technolithic
{
    public static class WindSway
    {
        // Pixels the top of a sprite leans downwind: gust patches lean it further, waves running downwind swing it
        public static float GetTopShift(Wind wind, SwaySettings settings, Vector2 position, float amplitude)
        {
            if (wind.Velocity == 0)
                return 0;

            float lean = MathHelper.Lerp(settings.Lean, 1, wind.GetPatchGust(position));

            return amplitude * wind.Velocity * lean * GetSwing(wind, settings, position);
        }

        // Between 1 - swing and 1 + swing; wave crests travel downwind, faster in a stronger wind
        public static float GetSwing(Wind wind, SwaySettings settings, Vector2 position)
        {
            float phase = MathHelper.TwoPi * (position.X / settings.WaveLength - wind.Travel * settings.WaveFrequency);

            return 1 + settings.Swing * MathF.Sin(phase);
        }
    }
}

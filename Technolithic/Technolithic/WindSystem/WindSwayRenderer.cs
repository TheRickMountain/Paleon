using Microsoft.Xna.Framework;

namespace Technolithic
{
    // Draws any sprite swaying in the wind; amplitude is the top edge offset in pixels at full wind strength.
    public static class WindSwayRenderer
    {
        public static void Render(Sprite sprite, Vector2 position, float amplitude)
        {
            float topShift = IsOnScreen(position)
                ? WindSway.GetTopShift(GameplayScene.Instance.WorldState.Wind, Engine.Instance.WindSettings.Sway, position, amplitude)
                : 0;

            if (topShift == 0)
                sprite.Render();
            else
                sprite.RenderBent(topShift);
        }

        private static bool IsOnScreen(Vector2 position)
        {
            Rectangle viewport = RenderManager.MainCamera.GetViewport();
            viewport.Inflate(Engine.TILE_SIZE * 4, Engine.TILE_SIZE * 4);

            return viewport.Contains(position);
        }
    }
}

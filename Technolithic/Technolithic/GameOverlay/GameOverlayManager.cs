using System.Collections.Generic;

namespace Technolithic
{
    public enum GameOverlayType
    {
        None,
        Irrigation,
        Illumination,
        MovementSpeed,
        Priority
    }

    public class GameOverlayManager : OverlayManager<GameOverlayType>
    {
        private List<GameOverlay> _overlays;

        public IReadOnlyList<GameOverlay> Overlays => _overlays;

        public GameOverlayManager(World world) 
            : base(GameOverlayType.None)
        {
            _overlays = new List<GameOverlay>();

            RegisterOverlay(new IrrigationOverlay(world));
            RegisterOverlay(new IlluminationOverlay(world));
            RegisterOverlay(new MovementSpeedOverlay(world));

            // Turned on by the urgency action, so it has no overlay button
            RegisterOverlay(GameOverlayType.Priority, new PriorityOverlay(world));
        }

        private void RegisterOverlay(GameOverlay gameOverlay)
        {
            RegisterOverlay(gameOverlay.Type, gameOverlay);

            _overlays.Add(gameOverlay);
        }
    }
}

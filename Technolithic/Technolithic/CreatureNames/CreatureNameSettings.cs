namespace Technolithic
{
    public class CreatureNameSettings
    {
        // Names are hidden while the camera zoom is below this; zoom levels are whole numbers from 1 to 4
        public float MinCameraZoom { get; set; }

        // World pixels per pixel of the interface font
        public float FontScale { get; set; }

        // World pixels between the creature's feet and the top of its name
        public float OffsetY { get; set; }
    }
}

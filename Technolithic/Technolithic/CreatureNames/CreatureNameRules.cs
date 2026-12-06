namespace Technolithic
{
    public static class CreatureNameRules
    {
        // Settlers always have names; an animal gets one only when the player names it after taming
        public static bool HasShownName(CreatureType creatureType, bool isDomesticated, bool hasCustomName)
        {
            return creatureType == CreatureType.Settler || (isDomesticated && hasCustomName);
        }

        public static bool IsCameraCloseEnough(float cameraZoom, CreatureNameSettings settings)
        {
            return cameraZoom >= settings.MinCameraZoom;
        }
    }
}

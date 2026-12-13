using System;

namespace Technolithic
{
    // The weather as floors feel it: rain turns soft floors into mud.
    [Flags]
    public enum WeatherConditions
    {
        None = 0,
        Rain = 1
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Technolithic
{
    public class WindPoweredEnergySourceCmp : EnergySourceCmp
    {

        private readonly Animation processAnimation;

        public WindPoweredEnergySourceCmp(BuildingTemplate buildingTemplate, Direction direction) 
            : base(buildingTemplate, direction)
        {
            if (buildingTemplate.Animated)
            {
                processAnimation = Sprite?.GetAnimation("Process");
            }
        }

        public override void Update()
        {
            base.Update();

            if (processAnimation != null)
            {
                float windStrength = GameplayScene.Instance.WorldState.Wind.Strength;
                processAnimation.FramesPerSecond = Math.Max(1, (int)MathF.Round(BuildingTemplate.AnimationSpeed * windStrength));
            }
        }

        public override int GetActualEnergyOutput()
        {
            float windSpeedModificator = GameplayScene.Instance.WorldState.GetWindSpeedModificator();
            return (int)(BuildingTemplate.EnergySourceData.GeneratedPower * windSpeedModificator);
        }

        public override string GetInformation()
        {
            string info = base.GetInformation();

            info += $"\n{Localization.GetLocalizedText("depends_on_wind_speed")}";

            return info;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Technolithic
{
    public class AnimalFertilizationLabor : Labor
    {

        public AnimalFertilizationLabor() : base(LaborType.Fertilization)
        {

        }

        public override bool Check(CreatureCmp creature)
        {
            AnimalCmp maleAnimal = creature as AnimalCmp;

            if (maleAnimal.IsReadyToFertilization == false)
                return false;

            if (maleAnimal.IsDomesticated == false)
                return false;

            if (maleAnimal.AnimalTemplate.Gender != Gender.M)
                return false;

            if (maleAnimal.AgeState != AgeState.Adult)
                return false;

            if (CreatureTasks.Count > 0)
                return false;

            AnimalCmp targetFemaleAnimal = FindPartner(maleAnimal);

            if (targetFemaleAnimal == null)
                return false;

            AnimalFertilizationTask animalFertilizationTask = new AnimalFertilizationTask(maleAnimal, targetFemaleAnimal);
            AddTask(maleAnimal, animalFertilizationTask);

            return true;
        }

        // A penned male looks only among the animals of his pen, not through every creature of the world.
        private static AnimalCmp FindPartner(AnimalCmp male)
        {
            if (male.TargetAnimalPen != null)
            {
                foreach (AnimalCmp animal in male.TargetAnimalPen.Animals)
                {
                    if (IsPartner(male, animal))
                        return animal;
                }

                return null;
            }

            foreach (var entity in GameplayScene.Instance.CreatureLayer.Entities)
            {
                AnimalCmp animal = entity.Get<AnimalCmp>();
                if (animal != null && IsPartner(male, animal))
                    return animal;
            }

            return null;
        }

        private static bool IsPartner(AnimalCmp male, AnimalCmp animal)
        {
            return animal.AnimalTemplate.Kind == male.AnimalTemplate.Kind
                && animal.IsDead == false && animal.IsDomesticated && animal.AgeState == AgeState.Adult
                && animal.IsPregnant == false && animal.IsReserved == false
                && animal.Movement.CurrentTile.GetRoomId() == male.Movement.CurrentTile.GetRoomId()
                && animal.AnimalTemplate.Gender == Gender.F
                && animal.TargetAnimalPen == male.TargetAnimalPen;
        }

        public override void CreateTasks(CreatureCmp creature)
        {
            throw new NotImplementedException();
        }
    }
}

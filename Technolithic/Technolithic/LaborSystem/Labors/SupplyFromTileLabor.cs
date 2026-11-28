using System;
using System.Collections.Generic;
using System.Text;

namespace Technolithic
{
    public class SupplyFromTileLabor : Labor
    {

        public SupplyFromTileLabor() : base(LaborType.Supply)
        {

        }

        public override bool Check(CreatureCmp creature)
        {
            Item itemToTake = null;
            Inventory takeFromPile = null;
            Inventory putTo = null;
            int creatureRoomId = creature.Movement.CurrentTile.Room.Id;

            foreach (var kvp in GameplayScene.WorldManager.TilesThatHaveItems[creatureRoomId])
            {
                List<Inventory> tilesInventories = kvp.Value;

                if (tilesInventories.Count == 0)
                    continue;

                Item item = kvp.Key;

                if (GameplayScene.WorldManager.BuildingsThatRequireItemsV2.ContainsKey(item) == false)
                    continue;

                if (GameplayScene.WorldManager.BuildingsThatRequireItemsV2[item].Count == 0)
                    continue;

                foreach (var buildingThatMaybeRequireItem in GameplayScene.WorldManager.BuildingsThatRequireItemsV2[item])
                {
                    if (buildingThatMaybeRequireItem.GetReachableTile(creature) != null)
                    {
                        if (buildingThatMaybeRequireItem.GetInventoryRequiredMinusToAddWeight(item) > 0)
                        {
                            putTo = buildingThatMaybeRequireItem;
                            break;
                        }
                    }
                }

                if (putTo == null)
                    continue;

                itemToTake = item;
                takeFromPile = tilesInventories[0];
                break;
            }

            if (itemToTake == null || takeFromPile == null || putTo == null)
                return false;

            if (creature.CreatureEquipment.HasTool(ToolType.Hauling) == false)
            {
                var tuplePair = GameplayScene.WorldManager.FindTool(creature, ToolType.Hauling);

                if (tuplePair?.Item1 != null)
                {
                    Inventory inventory = tuplePair.Item1;
                    Item item = tuplePair.Item2;

                    EquipItemTask equipTask = new EquipItemTask(creature, inventory, item);
                    AddTask(creature, equipTask);
                }
                else if (creature.CreatureType == CreatureType.Animal)
                {
                    return false;
                }
            }

            int tileAvailableWeight = takeFromPile.GetAvailableItemCount(itemToTake);

            int weightToTake;

            if (tileAvailableWeight > 4)
            {
                weightToTake = 4;
            }
            else
            {
                weightToTake = tileAvailableWeight;
            }

            int buildingRequiredWeight = putTo.GetInventoryRequiredMinusToAddWeight(itemToTake);

            if (buildingRequiredWeight < weightToTake)
            {
                weightToTake = buildingRequiredWeight;
            }

            if (weightToTake <= 0)
            {
                throw new Exception("Weight to take can't be lower than 0!");
            }

            AddTask(creature, new CarryTask(creature, new ItemTransfer(takeFromPile, putTo, itemToTake, weightToTake)));

            return true;
        }

        public override void CreateTasks(CreatureCmp creature)
        {
            throw new NotImplementedException();
        }
    }
}

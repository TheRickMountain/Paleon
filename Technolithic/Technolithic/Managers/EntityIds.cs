using System.Collections.Generic;
using System.Linq;

namespace Technolithic
{
    // Ids of buildings, construction sites and creatures: given once from a counter, never reused,
    // saved with the world, so player commands and saves can name an entity.
    public class EntityIds
    {
        private const int PruneEvery = 1024;

        private readonly Dictionary<int, Entity> entities = new Dictionary<int, Entity>();
        private int registeredSincePrune;

        public int NextId { get; private set; } = 1;

        public void Register(Entity entity)
        {
            entity.Id = NextId++;
            entities.Add(entity.Id, entity);

            if (++registeredSincePrune >= PruneEvery)
            {
                PruneRemoved();
            }
        }

        // Saved ids are below the saved counter, so ids given while loading never collide with them.
        public void ContinueFrom(int nextId)
        {
            if (nextId > NextId)
            {
                NextId = nextId;
            }
        }

        // Gives a loaded entity back the id it was saved with. False when another entity holds that id:
        // the entity keeps the id it has.
        public bool Restore(Entity entity, int id)
        {
            if (entities.TryGetValue(id, out Entity holder) && holder != entity && holder.IsRemoved == false)
                return false;

            if (entity.Id != 0)
            {
                entities.Remove(entity.Id);
            }

            entity.Id = id;
            entities[id] = entity;
            ContinueFrom(id + 1);

            return true;
        }

        // Null when there is no such entity or it was removed.
        public Entity Get(int id)
        {
            return entities.TryGetValue(id, out Entity entity) && entity.IsRemoved == false ? entity : null;
        }

        public bool TryGet<T>(int id, out T component) where T : Component
        {
            component = Get(id)?.Get<T>();
            return component != null;
        }

        private void PruneRemoved()
        {
            registeredSincePrune = 0;

            foreach (int id in entities.Where(kvp => kvp.Value.IsRemoved).Select(kvp => kvp.Key).ToList())
            {
                entities.Remove(id);
            }
        }
    }
}

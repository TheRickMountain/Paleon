using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace Technolithic
{
    // Each settler goes to the nearest free tile around the target that it can reach.
    public sealed record MoveSettlersCommand(IReadOnlyList<int> SettlerIds, Point Target) : IPlayerCommand
    {
        public bool Execute()
        {
            Tile targetTile = GameplayScene.Instance.World.GetTileAt(Target.X, Target.Y);

            if (targetTile == null || targetTile.IsWalkable == false)
                return false;

            foreach (int settlerId in SettlerIds)
            {
                if (GameplayScene.Entities.TryGet(settlerId, out SettlerCmp settler) == false)
                    continue;

                foreach (var checkTile in GetUnoccupiedTilesNearOf(targetTile))
                {
                    // Тайл находится вне досягаемости поселенца
                    if (settler.Movement.CurrentTile.GetRoomId() != checkTile.GetRoomId())
                        continue;

                    // Поселенец перестает занимать тайл, который занимал
                    if (settler.OccupiedTile != null)
                    {
                        settler.OccupiedTile.OccupiedBy = null;
                        settler.OccupiedTile = null;
                    }

                    checkTile.OccupiedBy = settler;
                    settler.OccupiedTile = checkTile;

                    settler.SetLabor(new MoveToLabor(checkTile));

                    break;
                }
            }

            return true;
        }

        private static IEnumerable<Tile> GetUnoccupiedTilesNearOf(Tile baseTile)
        {
            HashSet<Tile> tilesToCheck = new HashSet<Tile>();
            HashSet<Tile> checkedTiles = new HashSet<Tile>();
            HashSet<Tile> tilesToRemove = new HashSet<Tile>();

            tilesToCheck.Add(baseTile);

            while (true)
            {
                tilesToRemove.Clear();

                if (tilesToCheck.Count == 0)
                    yield break;

                foreach (Tile tile in tilesToCheck)
                {
                    if (tile.IsWalkable && tile.OccupiedBy == null)
                    {
                        yield return tile;
                    }

                    tilesToRemove.Add(tile);
                }

                foreach (Tile tile in tilesToRemove)
                {
                    checkedTiles.Add(tile);
                    tilesToCheck.Remove(tile);
                }

                foreach (Tile tile in tilesToRemove)
                {
                    if (tile.TopTile?.Room != null && tilesToCheck.Contains(tile.TopTile) == false
                        && checkedTiles.Contains(tile.TopTile) == false)
                    {
                        tilesToCheck.Add(tile.TopTile);
                    }

                    if (tile.LeftTile?.Room != null && tilesToCheck.Contains(tile.LeftTile) == false
                       && checkedTiles.Contains(tile.LeftTile) == false)
                    {
                        tilesToCheck.Add(tile.LeftTile);
                    }

                    if (tile.BottomTile?.Room != null && tilesToCheck.Contains(tile.BottomTile) == false
                        && checkedTiles.Contains(tile.BottomTile) == false)
                    {
                        tilesToCheck.Add(tile.BottomTile);
                    }

                    if (tile.RightTile?.Room != null && tilesToCheck.Contains(tile.RightTile) == false
                        && checkedTiles.Contains(tile.RightTile) == false)
                    {
                        tilesToCheck.Add(tile.RightTile);
                    }
                }
            }
        }
    }
}

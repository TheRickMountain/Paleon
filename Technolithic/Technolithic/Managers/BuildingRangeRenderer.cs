using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Technolithic
{
    public class BuildingRangeRenderer
    {

        private HashSet<Tile> tiles = new HashSet<Tile>();

        private List<Tile> _tilesInRadius = new List<Tile>();

        public BuildingRangeRenderer()
        {

        }

        public void Update()
        {
            tiles.Clear();

            PlayerTools playerTools = GameplayScene.PlayerTools;

            Entity selectedEntity = playerTools.GetSelectedEntity();
            if (selectedEntity != null)
            {
                if (selectedEntity.IsRemoved)
                    return;

                BuildingPlacement placement = selectedEntity.GetBuildingPlacement();

                if (placement == null)
                    return;

                if (placement.Template.Range <= 0)
                    return;

                foreach (var tile in placement.RangeTiles)
                {
                    tiles.Add(tile);
                }
            }
            else
            {
                if (playerTools.CurrentAction != MyAction.Build)
                    return;

                if (playerTools.CurrentBuildingTemplate == null)
                    return;

                if (playerTools.CurrentBuildingTemplate.Range <= 0)
                    return;

                Tile buildingTemplateTile = playerTools.GetBoundedBuildingTemplateTile();
                var tilesCoveredByBuildingTemplate = playerTools.GetTilesCoveredByBuildingTemplate(buildingTemplateTile);

                foreach (var centerTile in tilesCoveredByBuildingTemplate)
                {
                    _tilesInRadius.Clear();
                    centerTile.World.TryGetTilesInRadius(centerTile.X, centerTile.Y, playerTools.CurrentBuildingTemplate.Range,
                        _tilesInRadius);

                    foreach (var checkTile in _tilesInRadius)
                    {
                        if (tilesCoveredByBuildingTemplate.Contains(checkTile))
                            continue;

                        tiles.Add(checkTile);
                    }
                }
            }
        }

        public void Render()
        {
            foreach (var tile in tiles)
            {
                RenderManager.Rect(tile.X * Engine.TILE_SIZE + 2, tile.Y * Engine.TILE_SIZE + 2,
                                Engine.TILE_SIZE - 4, Engine.TILE_SIZE - 4, Color.White * 0.5f);

                RenderManager.BorderRect(tile.X * Engine.TILE_SIZE + 2, tile.Y * Engine.TILE_SIZE + 2,
                                Engine.TILE_SIZE - 4, Engine.TILE_SIZE - 4, Color.Black * 0.5f);
            }
        }

    }
}

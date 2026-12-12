using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Technolithic
{
    public class PathTileGraph<T>
    {
        // By the position of the tile in the map.
        public Node<T>[,] Nodes { get; }

        public int Count => Nodes.Length;

        public PathTileGraph(T[,] tiles)
        {
            Nodes = new Node<T>[tiles.GetLength(0), tiles.GetLength(1)];

            for (int x = 0; x < tiles.GetLength(0); x++)
            {
                for (int y = 0; y < tiles.GetLength(1); y++)
                {
                    Node<T> n = new Node<T>();
                    n.Data = tiles[x, y];
                    Nodes[x, y] = n;
                }
            }
        }
    }
}

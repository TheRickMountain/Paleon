using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Technolithic
{
    public class Node : IHeapItem<Node>
    {
        public readonly int X;
        public readonly int Y;
        public int GCost;
        public int HCost;
        public Node Parent;

        // The number of the search that put the node into the open or the closed set.
        public int OpenSearch;
        public int ClosedSearch;

        public Node(int x, int y)
        {
            X = x;
            Y = y;
        }

        public int FCost
        {
            get
            {
                return GCost + HCost;
            }
        }

        public int HeapIndex
        {
            get; set;
        }

        public int CompareTo(Node nodeToCompare)
        {
            int compare = FCost.CompareTo(nodeToCompare.FCost);
            if (compare == 0)
                compare = HCost.CompareTo(nodeToCompare.HCost);

            return -compare;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

public class Astar
{
    public static List<Vector2Int> AstarAlgorithm(AstarMap map, Vector2Int start, Vector2Int target)
    {
        if (map == null || !map.IsWalkable(target.x, target.y)) return null;

        Dictionary<Vector2Int, AstarNode> nodes = new Dictionary<Vector2Int, AstarNode>();
        List<AstarNode> openSet = new List<AstarNode>();
        HashSet<AstarNode> closedSet = new HashSet<AstarNode>();

        AstarNode startNode = new AstarNode(start.x, start.y);
        nodes[start] = startNode;
        openSet.Add(startNode);

        while (openSet.Count > 0)
        {
            AstarNode current = openSet[0];
            for (int i = 1; i < openSet.Count; i++)
            {
                if (openSet[i].fCost < current.fCost ||
                   (openSet[i].fCost == current.fCost && openSet[i].hCost < current.hCost))
                {
                    current = openSet[i];
                }
            }

            openSet.Remove(current);
            closedSet.Add(current);

            if (current.x == target.x && current.y == target.y)
            {
                List<Vector2Int> path = new List<Vector2Int>();
                while (current != startNode)
                {
                    path.Add(new Vector2Int(current.x, current.y));
                    current = current.parent;
                }
                path.Reverse();
                return path;
            }

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;

                    int nx = current.x + dx;
                    int ny = current.y + dy;

                    if (!map.IsWalkable(nx, ny)) continue;

                    Vector2Int nPos = new Vector2Int(nx, ny);
                    if (!nodes.TryGetValue(nPos, out AstarNode neighbour))
                    {
                        neighbour = new AstarNode(nx, ny);
                        nodes[nPos] = neighbour;
                    }

                    if (closedSet.Contains(neighbour)) continue;

                    int moveCost = (dx != 0 && dy != 0) ? 14 : 10;
                    int newGCost = current.gCost + moveCost;

                    if (newGCost < neighbour.gCost || !openSet.Contains(neighbour))
                    {
                        neighbour.gCost = newGCost;

                        int hX = Mathf.Abs(nx - target.x);
                        int hY = Mathf.Abs(ny - target.y);
                        neighbour.hCost = (hX > hY) ? (14 * hY + 10 * (hX - hY)) : (14 * hX + 10 * (hY - hX));
                        neighbour.parent = current;

                        if (!openSet.Contains(neighbour))
                            openSet.Add(neighbour);
                    }
                }
            }
        }
        return null;
    }
}
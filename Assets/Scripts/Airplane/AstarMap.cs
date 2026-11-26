using System.Collections.Generic;
using UnityEngine;

public class AstarNode
{
    public int x, y;
    public int gCost, hCost;
    public AstarNode parent;
    public int fCost => gCost + hCost;

    public AstarNode(int x, int y)
    {
        this.x = x;
        this.y = y;
    }
}

public class AstarMap
{
    private readonly bool[,] walkableGrid;
    private readonly Vector2 centerPos;
    private readonly Vector2 gridWorldSize;
    private readonly float nodeRadius;
    private readonly float characterRadius;
    private readonly LayerMask unwalkableMask;
    private readonly int gridSizeX;
    private readonly int gridSizeY;

    public AstarMap(Vector2 centerPos, Vector2 gridWorldSize, float nodeRadius, float characterRadius, LayerMask unwalkableMask)
    {
        this.centerPos = centerPos;
        this.gridWorldSize = gridWorldSize;
        this.nodeRadius = nodeRadius;
        this.characterRadius = characterRadius;
        this.unwalkableMask = unwalkableMask;

        float nodeDiameter = nodeRadius * 2f;
        gridSizeX = Mathf.RoundToInt(gridWorldSize.x / nodeDiameter);
        gridSizeY = Mathf.RoundToInt(gridWorldSize.y / nodeDiameter);
        walkableGrid = new bool[gridSizeX, gridSizeY];

        BuildGrid();
    }

    public void BuildGrid()
    {
        float nodeDiameter = nodeRadius * 2f;
        Vector2 worldBottomLeft = centerPos
            - Vector2.right * (gridWorldSize.x / 2f)
            - Vector2.up * (gridWorldSize.y / 2f);

        for (int x = 0; x < gridSizeX; x++)
        {
            for (int y = 0; y < gridSizeY; y++)
            {
                Vector2 worldPoint = GridToWorld(new Vector2Int(x, y));
                walkableGrid[x, y] = Physics2D.OverlapCircle(worldPoint, characterRadius, unwalkableMask) == null;
            }
        }
    }

    // Astar가 호출할 핵심 메서드
    public bool IsWalkable(int x, int y)
    {
        if (x < 0 || x >= gridSizeX || y < 0 || y >= gridSizeY)
            return false;

        return walkableGrid[x, y];
    }

    // 월드 좌표 -> 그리드 좌표(Vector2Int) 변환
    public Vector2Int WorldToGrid(Vector2 worldPosition)
    {
        float percentX = Mathf.Clamp01((worldPosition.x - centerPos.x + gridWorldSize.x / 2f) / gridWorldSize.x);
        float percentY = Mathf.Clamp01((worldPosition.y - centerPos.y + gridWorldSize.y / 2f) / gridWorldSize.y);

        int x = Mathf.RoundToInt((gridSizeX - 1) * percentX);
        int y = Mathf.RoundToInt((gridSizeY - 1) * percentY);
        return new Vector2Int(x, y);
    }

    // 그리드 좌표(Vector2Int) -> 월드 좌표 변환
    public Vector2 GridToWorld(Vector2Int gridPos)
    {
        float nodeDiameter = nodeRadius * 2f;
        Vector2 worldBottomLeft = centerPos
            - Vector2.right * (gridWorldSize.x / 2f)
            - Vector2.up * (gridWorldSize.y / 2f);

        return worldBottomLeft
            + Vector2.right * (gridPos.x * nodeDiameter + nodeRadius)
            + Vector2.up * (gridPos.y * nodeDiameter + nodeRadius);
    }

    // 클릭한 목적지가 벽이면 가장 가까운 이동 가능 그리드 좌표 반환
    public Vector2Int FindNearWalkable(Vector2Int blockedPos)
    {
        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                if (x == 0 && y == 0) continue;
                int checkX = blockedPos.x + x;
                int checkY = blockedPos.y + y;
                if (IsWalkable(checkX, checkY))
                    return new Vector2Int(checkX, checkY);
            }
        }
        return blockedPos;
    }
}
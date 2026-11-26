using System.Collections.Generic;
using UnityEngine;

public class Node
{
    public bool walkable;
    public Vector2 worldPosition;
    public int gridX;
    public int gridY;

    public int gCost; // 시작점으로부터의 비용
    public int hCost; // 목표점까지의 휴리스틱 비용
    public Node parent;

    public int fCost => gCost + hCost;

    public Node(bool walkable, Vector2 worldPos, int gridX, int gridY)
    {
        this.walkable = walkable;
        this.worldPosition = worldPos;
        this.gridX = gridX;
        this.gridY = gridY;
    }
}

public class AStarGrid2D : MonoBehaviour
{
    public static AStarGrid2D Instance { get; private set; }

    [Header("맵 크기 및 격자 설정")]
    public LayerMask unwalkableMask;      // 장애물(벽, 가구 등) 레이어
    public Vector2 gridWorldSize = new Vector2(20f, 12f); // 방 전체 가로/세로 크기
    public float nodeRadius = 0.25f;      // 격자 칸 반지름 (작을수록 정밀함)

    private Node[,] grid;
    private float nodeDiameter;
    private int gridSizeX, gridSizeY;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        nodeDiameter = nodeRadius * 2;
        gridSizeX = Mathf.RoundToInt(gridWorldSize.x / nodeDiameter);
        gridSizeY = Mathf.RoundToInt(gridWorldSize.y / nodeDiameter);
        CreateGrid();
    }

    public void CreateGrid()
    {
        grid = new Node[gridSizeX, gridSizeY];
        Vector2 worldBottomLeft = (Vector2)transform.position 
                                  - Vector2.right * gridWorldSize.x / 2 
                                  - Vector2.up * gridWorldSize.y / 2;

        for (int x = 0; x < gridSizeX; x++)
        {
            for (int y = 0; y < gridSizeY; y++)
            {
                Vector2 worldPoint = worldBottomLeft 
                                     + Vector2.right * (x * nodeDiameter + nodeRadius) 
                                     + Vector2.up * (y * nodeDiameter + nodeRadius);

                // 해당 위치에 장애물 콜라이더가 있는지 2D 원형 검사
                bool walkable = Physics2D.OverlapCircle(worldPoint, nodeRadius * 0.85f, unwalkableMask) == null;
                grid[x, y] = new Node(walkable, worldPoint, x, y);
            }
        }
    }

    public Node NodeFromWorldPoint(Vector2 worldPosition)
    {
        float percentX = Mathf.Clamp01((worldPosition.x - transform.position.x + gridWorldSize.x / 2) / gridWorldSize.x);
        float percentY = Mathf.Clamp01((worldPosition.y - transform.position.y + gridWorldSize.y / 2) / gridWorldSize.y);

        int x = Mathf.RoundToInt((gridSizeX - 1) * percentX);
        int y = Mathf.RoundToInt((gridSizeY - 1) * percentY);
        return grid[x, y];
    }

    public List<Node> GetNeighbours(Node node)
    {
        List<Node> neighbours = new List<Node>();

        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                if (x == 0 && y == 0) continue;

                int checkX = node.gridX + x;
                int checkY = node.gridY + y;

                if (checkX >= 0 && checkX < gridSizeX && checkY >= 0 && checkY < gridSizeY)
                {
                    if (!grid[checkX, checkY].walkable) continue;

                    // 대각선 이동 시 양옆 직교 칸 중 하나라도 막혀 있으면 코너 끼임 방지를 위해 대각선 금지
                    if (x != 0 && y != 0)
                    {
                        if (!grid[node.gridX + x, node.gridY].walkable || !grid[node.gridX, node.gridY + y].walkable)
                            continue;
                    }

                    neighbours.Add(grid[checkX, checkY]);
                }
            }
        }
        return neighbours;
    }

    // 씬 뷰에서 그리드 및 장애물 시각화 (디버그용)
    void OnDrawGizmos()
    {
        Gizmos.DrawWireCube(transform.position, new Vector3(gridWorldSize.x, gridWorldSize.y, 1));
        if (grid != null)
        {
            foreach (Node n in grid)
            {
                Gizmos.color = n.walkable ? new Color(1, 1, 1, 0.15f) : new Color(1, 0, 0, 0.4f);
                Gizmos.DrawCube(n.worldPosition, Vector3.one * (nodeDiameter - 0.05f));
            }
        }
    }
}
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerScavengeMover : MonoBehaviour
{
    [Header("이동 설정")]
    public float moveSpeed = 5f;

    [Header("A* 맵 설정")]
    public LayerMask unwalkableMask;
    public Vector2 mapCenter = Vector2.zero;
    public Vector2 mapSize = new Vector2(20f, 12f);
    public float nodeRadius = 0.2f;
    public float characterRadius = 0.45f;

    [Header("디버그 및 이펙트")]
    public bool showObstacleGizmos = true;
    public GameObject clickMarkerPrefab;

    private Rigidbody2D rb;
    private Camera mainCam;
    private AstarMap astarMap;

    private List<Vector2> currentPath = new List<Vector2>();
    private int targetIndex = 0;
    private GameObject currentMarker; // [추가] 현재 활성화된 클릭 마커 참조

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.linearDamping = 0f;
        rb.angularDamping = 0f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        mainCam = Camera.main;
    }

    void Start()
    {
        Physics2D.SyncTransforms();
        astarMap = new AstarMap(mapCenter, mapSize, nodeRadius, characterRadius, unwalkableMask);
    }

    void Update()
    {
        HandleClickInput();
    }

    void FixedUpdate()
    {
        MoveAlongPath();
    }

    private void HandleClickInput()
    {
        if (Mouse.current == null || mainCam == null) return;

        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            Vector2 worldPos = GetMouseWorldPosition();
            RequestMoveTo(worldPos, spawnEffect: true);
        }
    }

    private Vector2 GetMouseWorldPosition()
    {
        Vector2 screenPos = Mouse.current.position.ReadValue();
        Vector3 worldPos = mainCam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -mainCam.transform.position.z));
        return new Vector2(worldPos.x, worldPos.y);
    }

    public void RequestMoveTo(Vector2 destination, bool spawnEffect = false)
    {
        if (astarMap == null) return;

        // 1. 월드 좌표 -> 그리드 좌표 변환
        Vector2Int startGrid = astarMap.WorldToGrid(rb.position);
        Vector2Int targetGrid = astarMap.WorldToGrid(destination);

        if (!astarMap.IsWalkable(targetGrid.x, targetGrid.y))
        {
            targetGrid = astarMap.FindNearWalkable(targetGrid);
        }

        // 2. 순수 A* 알고리즘으로 그리드 최단 경로 계산
        List<Vector2Int> gridPath = Astar.AstarAlgorithm(astarMap, startGrid, targetGrid);

        // 3. 그리드 경로 -> 실제 이동용 월드 좌표 리스트로 변환
        if (gridPath != null && gridPath.Count > 0)
        {
            currentPath.Clear();
            foreach (Vector2Int cell in gridPath)
            {
                currentPath.Add(astarMap.GridToWorld(cell));
            }
            targetIndex = 0;

            if (spawnEffect && clickMarkerPrefab != null)
            {
                ClearClickMarker(); // 기존 마커가 남아있다면 먼저 제거
                // 실제 이동하게 될 최종 보정 위치(또는 클릭한 destination)에 마커 생성
                Vector2 markerPos = currentPath[currentPath.Count - 1];
                currentMarker = Instantiate(clickMarkerPrefab, markerPos, Quaternion.identity);
            }
        }
    }

    private void MoveAlongPath()
    {
        rb.linearVelocity = Vector2.zero;

        if (currentPath == null || targetIndex >= currentPath.Count)
            return;

        Vector2 currentWaypoint = currentPath[targetIndex];
        Vector2 toWaypoint = currentWaypoint - rb.position;
        float distance = toWaypoint.magnitude;
        float moveStep = moveSpeed * Time.fixedDeltaTime;

        if (distance <= moveStep)
        {
            rb.MovePosition(currentWaypoint);
            targetIndex++;

            if (targetIndex >= currentPath.Count)
            {
                currentPath.Clear();
                ClearClickMarker(); // 목적지 도착 시 마커 제거
            }
            return;
        }

        Vector2 nextPos = rb.position + toWaypoint.normalized * moveStep;
        rb.MovePosition(nextPos);

        if (Mathf.Abs(toWaypoint.x) > 0.01f)
        {
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * (toWaypoint.x > 0 ? 1 : -1);
            transform.localScale = scale;
        }
    }

    public void StopImmediately()
    {
        currentPath.Clear();
        targetIndex = 0;
        rb.linearVelocity = Vector2.zero;
        ClearClickMarker(); // 강제 정지 시 마커 제거
    }

    private void ClearClickMarker()
    {
        if (currentMarker != null)
        {
            Destroy(currentMarker);
            currentMarker = null;
        }
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(mapCenter, new Vector3(mapSize.x, mapSize.y, 1f));

        if (showObstacleGizmos && Application.isPlaying && astarMap != null)
        {
            float step = nodeRadius * 2f;
            for (float x = mapCenter.x - mapSize.x / 2f + nodeRadius; x < mapCenter.x + mapSize.x / 2f; x += step)
            {
                for (float y = mapCenter.y - mapSize.y / 2f + nodeRadius; y < mapCenter.y + mapSize.y / 2f; y += step)
                {
                    Vector2 pos = new Vector2(x, y);
                    Vector2Int gridPos = astarMap.WorldToGrid(pos);
                    if (!astarMap.IsWalkable(gridPos.x, gridPos.y))
                    {
                        Gizmos.color = new Color(1f, 0f, 0f, 0.35f);
                        Gizmos.DrawCube(pos, Vector3.one * (step * 0.85f));
                    }
                }
            }
        }

        if (currentPath != null && currentPath.Count > 0)
        {
            Gizmos.color = Color.green;
            for (int i = targetIndex; i < currentPath.Count; i++)
            {
                Gizmos.DrawSphere(currentPath[i], 0.08f);
                if (i == targetIndex)
                    Gizmos.DrawLine(transform.position, currentPath[i]);
                else
                    Gizmos.DrawLine(currentPath[i - 1], currentPath[i]);
            }
        }
    }
}
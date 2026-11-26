using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerScavengeMover : MonoBehaviour
{
    [Header("이동 설정")]
    public float moveSpeed = 5f;

    [Header("우클릭 이펙트 (선택 사항)")]
    public GameObject clickMarkerPrefab;

    private Rigidbody2D rb;
    private Camera mainCam;

    private List<Vector2> currentPath = new List<Vector2>();
    private int targetIndex = 0;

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

    void Update()
    {
        HandleClickInput();
    }

    void FixedUpdate()
    {
        MoveWithoutInertia();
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
        if (AStarPathfinder2D.Instance == null) return;

        List<Vector2> newPath = AStarPathfinder2D.Instance.FindPath(rb.position, destination);
        if (newPath != null && newPath.Count > 0)
        {
            currentPath = newPath;
            targetIndex = 0;

            if (spawnEffect && clickMarkerPrefab != null)
            {
                Instantiate(clickMarkerPrefab, destination, Quaternion.identity);
            }
        }
    }

    private void MoveWithoutInertia()
    {
        // 잔여 물리 속도(관성)를 매 프레임 강제로 0으로 초기화
        rb.linearVelocity = Vector2.zero;

        if (currentPath == null || targetIndex >= currentPath.Count)
            return;

        Vector2 currentWaypoint = currentPath[targetIndex];
        Vector2 toWaypoint = currentWaypoint - rb.position;
        float distance = toWaypoint.magnitude;
        float moveStep = moveSpeed * Time.fixedDeltaTime;

        // 1. 이번 프레임 이동 거리 안에 웨이포인트가 있다면 정확히 그 좌표에 스냅(Snap) 후 다음 점으로 전환
        if (distance <= moveStep)
        {
            rb.MovePosition(currentWaypoint);
            targetIndex++;

            if (targetIndex >= currentPath.Count)
            {
                currentPath.Clear();
            }
            return;
        }

        // 2. 아직 거리가 남았다면 일정 속도로 정확한 방향 이동 (관성 없음)
        Vector2 nextPos = rb.position + toWaypoint.normalized * moveStep;
        rb.MovePosition(nextPos);

        // 진행 방향에 맞춰 스프라이트 좌우 반전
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
    }

    void OnDrawGizmos()
    {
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
using UnityEngine;

public class EndingController : MonoBehaviour
{
    public static EndingController Instance { get; private set; }

    [Header("루트 A: 7~10일차 자동 반입 이벤트")]
    public SurvivalEventSO timedEvent;
    public int minTriggerDay = 7;
    public int maxTriggerDay = 10;

    [Header("루트 B: 탐사 누적 확률 반입 이벤트")]
    public SurvivalEventSO exploreEvent;

    [Header("루트 C: 모든 물자 보유 + (식수+식량 >= 20) 반입 이벤트")]
    public SurvivalEventSO hoardEvent;
    public int minTotalFoodAndWater = 20;

    // 1회: 0%, 2회: 20%, 3회: 50%, 4회 이상: 100%
    private readonly float[] exploreChances = { 0f, 0.2f, 0.5f, 1.0f };
    private readonly string[] allSupplyKeys = { "k", "h", "t", "c", "u", "a", "s", "r", "d", "m", "f", "g", "p", "l", "b" };

    private bool isTimedQueued = false;
    private int exploreCount = 0;
    private bool isExploreQueued = false;
    private bool isHoardQueued = false;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private int GetCurrentDay()
    {
        return GameManager.Instance != null ? GameManager.Instance.currentDay : 1;
    }

    // 루트 A: GameManager.Start()에서 호출
    public void ScheduleTimedEvent()
    {
        if (isTimedQueued || timedEvent == null || EventManager.Instance == null) return;

        int targetDay = Random.Range(minTriggerDay, maxTriggerDay + 1);
        EventManager.Instance.EnqueueSpecialEvent(timedEvent, targetDay);
        isTimedQueued = true;
    }

    // 루트 B: ExploreManager.CompleteExplore()에서 호출
    public void OnExploreProgressed()
    {
        exploreCount++;
        if (isExploreQueued || exploreEvent == null || EventManager.Instance == null) return;

        int index = Mathf.Clamp(exploreCount - 1, 0, exploreChances.Length - 1);
        float chance = exploreChances[index];

        if (chance > 0f && Random.value < chance)
        {
            isExploreQueued = true;
            EventManager.Instance.EnqueueSpecialEvent(exploreEvent, GetCurrentDay() + 1);
        }
    }

    // 루트 C: GameManager.ExecuteNextDayLogic()에서 호출
    public void CheckHoardCondition()
    {
        if (isHoardQueued || hoardEvent == null || EventManager.Instance == null) return;

        StateManager sm = StateManager.Instance;
        if (sm == null) return;

        if (sm.GetWater() + sm.GetFood() < minTotalFoodAndWater) return;

        foreach (string key in allSupplyKeys)
        {
            if (!sm.HasSupply(key)) return;
        }

        isHoardQueued = true;
        EventManager.Instance.EnqueueSpecialEvent(hoardEvent, GetCurrentDay() + 1);
    }
}
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class EventManager : MonoBehaviour
{
    public static EventManager Instance { get; private set; }

    [System.Serializable]
    public class ChoiceSlotUI
    {
        public Toggle choiceToggle;     // Choice1 ~ Choice4의 Toggle 컴포넌트
        public Image itemIcon;          // 아이템 스프라이트가 들어갈 Image
        public GameObject removeObj;    // 아이템 미보유 시 활성화될 Remove 오브젝트
    }

    [Header("UI 연결 (Event 패널 하위)")]
    public TMP_Text storyTextUI;          // Event/Text (TMP)
    public Toggle yesToggle;              // Event/Yes
    public List<ChoiceSlotUI> choiceSlots = new List<ChoiceSlotUI>(); // Choice1 ~ Choice4 (4개)

    [Header("1. 일반 이벤트 풀 (게임당 각 1회씩만 발생)")]
    public List<SurvivalEventSO> normalEventPool = new List<SurvivalEventSO>();

    [Header("2. 기본 이벤트 풀 (일반 이벤트 전부 소진 후 무한 반복 발생)")]
    public List<SurvivalEventSO> basicEventPool = new List<SurvivalEventSO>();

    private EventPriorityQueue eventQueue = new EventPriorityQueue();
    private HashSet<SurvivalEventSO> usedNormalEvents = new HashSet<SurvivalEventSO>();

    private SurvivalEventSO currentEvent;
    private bool isUpdatingToggles = false;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        for (int i = 0; i < choiceSlots.Count; i++)
        {
            int index = i;
            if (choiceSlots[i].choiceToggle != null)
            {
                choiceSlots[i].choiceToggle.onValueChanged.AddListener((isOn) => OnChoiceToggleChanged(index, isOn));
            }
        }
    }

    void Update()
    {
        // 치트나 외부 요인으로 아이템 보유 여부가 바뀌어도 즉시 UI 동기화
        RefreshChoiceUI();
    }

    // =========================================================
    // [추가] 일반 보급품 + 식량("e") / 식수("w") 통합 보유 여부 확인
    // =========================================================
    private bool HasRequiredItem(SupplyItemSO item)
    {
        if (item == null || StateManager.Instance == null || string.IsNullOrWhiteSpace(item.itemKey))
            return false;

        string key = item.itemKey.Trim().ToLower();

        if (key == "e") return StateManager.Instance.GetFood() > 0;
        if (key == "w") return StateManager.Instance.GetWater() > 0;

        return StateManager.Instance.HasSupply(key);
    }

    // =========================================================
    // 1. 토글 1개 선택 시 나머지 토글 자동 해제 및 실시간 UI 갱신
    // =========================================================
    private void OnChoiceToggleChanged(int changedIndex, bool isOn)
    {
        if (isUpdatingToggles) return;

        if (isOn)
        {
            isUpdatingToggles = true;
            for (int i = 0; i < choiceSlots.Count; i++)
            {
                if (i != changedIndex && choiceSlots[i].choiceToggle != null)
                {
                    choiceSlots[i].choiceToggle.isOn = false;
                }
            }
            isUpdatingToggles = false;
        }
    }

    public void RefreshChoiceUI()
    {
        if (currentEvent == null || currentEvent.eventType != EventType.ItemChoice) return;

        for (int i = 0; i < choiceSlots.Count; i++)
        {
            ChoiceSlotUI slot = choiceSlots[i];
            if (slot.choiceToggle == null) continue;

            if (i < currentEvent.itemChoices.Count)
            {
                ItemChoiceOption option = currentEvent.itemChoices[i];
                bool hasItem = HasRequiredItem(option.requiredItem);

                slot.choiceToggle.interactable = hasItem;
                if (slot.removeObj != null)
                    slot.removeObj.SetActive(!hasItem);

                if (!hasItem && slot.choiceToggle.isOn)
                {
                    isUpdatingToggles = true;
                    slot.choiceToggle.isOn = false;
                    isUpdatingToggles = false;
                }
            }
        }
    }

    private int GetSelectedChoiceIndex()
    {
        for (int i = 0; i < choiceSlots.Count; i++)
        {
            if (choiceSlots[i].choiceToggle != null &&
                choiceSlots[i].choiceToggle.gameObject.activeSelf &&
                choiceSlots[i].choiceToggle.isOn)
            {
                return i;
            }
        }
        return -1;
    }

    // =========================================================
    // 2. 플레이어 선택 결과 확정 (GameManager.NextDay에서 호출)
    // =========================================================
    public bool ResolveCurrentEvent(int currentDay)
    {
        if (currentEvent == null) return false;

        ChoiceBranch selectedBranch = null;

        if (currentEvent.eventType == EventType.YesOrNo)
        {
            bool isYes = (yesToggle != null && yesToggle.isOn);
            selectedBranch = isYes ? currentEvent.yesBranch : currentEvent.noBranch;
        }
        else if (currentEvent.eventType == EventType.ItemChoice)
        {
            int selectedIndex = GetSelectedChoiceIndex();

            if (selectedIndex >= 0 && selectedIndex < currentEvent.itemChoices.Count)
                selectedBranch = currentEvent.itemChoices[selectedIndex].branch;
            else
                selectedBranch = currentEvent.noneChoiceBranch;
        }

        bool isEndingTriggered = false;

        if (selectedBranch != null)
        {
            EventOutcome finalOutcome = selectedBranch.RollOutcome();
            ApplyOutcome(finalOutcome, currentDay);
            isEndingTriggered = finalOutcome != null && finalOutcome.triggerEnding;
        }

        currentEvent = null;
        return isEndingTriggered;
    }

    private void ApplyOutcome(EventOutcome outcome, int currentDay)
    {
        if (outcome == null) return;
        var sm = StateManager.Instance;

        // 1. 스토리 결과 보고서 먼저 출력
        if (ReportManager.Instance != null && !string.IsNullOrWhiteSpace(outcome.resultReportText))
        {
            ReportManager.Instance.AddReport(outcome.resultReportText);
        }

        if (sm != null)
        {
            List<string> resourceLogs = new List<string>();

            // [기능 1-1] 식수 증감 (실질적인 변화량만 기록)
            if (outcome.waterDelta != 0)
            {
                int beforeWater = sm.GetWater();
                sm.ChangeWater(outcome.waterDelta);
                int actualWaterDelta = sm.GetWater() - beforeWater;

                if (actualWaterDelta != 0)
                {
                    resourceLogs.Add(actualWaterDelta > 0
                        ? $"식수 +{actualWaterDelta}"
                        : $"식수 {actualWaterDelta}");
                }
            }

            // [기능 1-2] 식량 증감 (실질적인 변화량만 기록)
            if (outcome.foodDelta != 0)
            {
                int beforeFood = sm.GetFood();
                sm.ChangeFood(outcome.foodDelta);
                int actualFoodDelta = sm.GetFood() - beforeFood;

                if (actualFoodDelta != 0)
                {
                    resourceLogs.Add(actualFoodDelta > 0
                        ? $"식량 +{actualFoodDelta}"
                        : $"식량 {actualFoodDelta}");
                }
            }

            // [기능 1-3] 아이템 증감 (식량 "e" / 식수 "w" 포함 처리)
            if (outcome.itemChanges != null)
            {
                foreach (var change in outcome.itemChanges)
                {
                    if (change == null || change.item == null || string.IsNullOrWhiteSpace(change.item.itemKey))
                        continue;

                    string key = change.item.itemKey.Trim().ToLower();

                    if (key == "e")
                    {
                        int before = sm.GetFood();
                        sm.ChangeFood(change.gain ? 1 : -1);
                        int actual = sm.GetFood() - before;
                        if (actual != 0)
                            resourceLogs.Add(actual > 0 ? $"식량 +{actual}" : $"식량 {actual}");
                    }
                    else if (key == "w")
                    {
                        int before = sm.GetWater();
                        sm.ChangeWater(change.gain ? 1 : -1);
                        int actual = sm.GetWater() - before;
                        if (actual != 0)
                            resourceLogs.Add(actual > 0 ? $"식수 +{actual}" : $"식수 {actual}");
                    }
                    else
                    {
                        bool hadItem = sm.HasSupply(key);
                        sm.SetSupply(key, change.gain);

                        if (hadItem != change.gain)
                        {
                            string displayName = !string.IsNullOrWhiteSpace(change.item.itemName)
                                ? change.item.itemName
                                : key;

                            resourceLogs.Add(change.gain
                                ? $"{displayName} 획득"
                                : $"{displayName} 손실");
                        }
                    }
                }
            }

            // 실질적으로 변동된 물자가 하나라도 있으면 한 줄로 출력
            if (ReportManager.Instance != null && resourceLogs.Count > 0)
            {
                ReportManager.Instance.AddReport($"[{string.Join(", ", resourceLogs)}]");
            }

            // [기능 2] 상태 +- (1~4명 랜덤 추첨 후 추가 / 제거 / 즉사)
            ApplyStateChange(sm, outcome.stateChange);
        }

        // [기능 3] 이벤트 큐에 새로운 이벤트 반입
        if (outcome.nextEvent != null)
        {
            int targetDay = currentDay + Mathf.Max(1, outcome.delayDays);
            ScheduleEvent(outcome.nextEvent, targetDay);
        }

        // [기능 4] 엔딩 보기
        if (outcome.triggerEnding)
        {
            TriggerEnding(outcome.endingID);
        }
    }

    private void ApplyStateChange(StateManager sm, StateChangeData data)
    {
        if (data == null || data.action == StateActionType.None) return;

        string[] names = { "ethan", "oliver", "emma", "elena" };
        List<string> alive = new List<string>();
        foreach (string n in names)
        {
            if (!sm.IsDead(n)) alive.Add(n);
        }

        if (alive.Count == 0) return;

        for (int i = alive.Count - 1; i > 0; i--)
        {
            int randIndex = Random.Range(0, i + 1);
            string temp = alive[i];
            alive[i] = alive[randIndex];
            alive[randIndex] = temp;
        }

        int actualCount = Mathf.Min(data.targetCount, alive.Count);

        for (int i = 0; i < actualCount; i++)
        {
            string target = alive[i];

            switch (data.action)
            {
                case StateActionType.Add:
                    sm.AddState(target, data.targetState);
                    break;

                case StateActionType.Remove:
                    sm.RemoveState(target, data.targetState);
                    break;

                case StateActionType.Kill:
                    sm.SetDead(target, true);
                    break;
            }
        }
    }

    // =========================================================
    // 3. 외부 스크립트용 특수 이벤트 반입 & 큐 처리
    // =========================================================
    public void EnqueueSpecialEvent(SurvivalEventSO specialEvent, int triggerDay)
    {
        ScheduleEvent(specialEvent, triggerDay);
    }

    public void PrepareNextDayEvent(int currentDay)
    {
        if (eventQueue.IsEmpty || eventQueue.Peek().triggerDay > currentDay)
        {
            EnqueueFallbackEvent(currentDay);
        }

        if (!eventQueue.IsEmpty && eventQueue.Peek().triggerDay <= currentDay)
        {
            ScheduledEvent next = eventQueue.Dequeue();
            DisplayEvent(next.eventData);
        }
    }

    private void EnqueueFallbackEvent(int currentDay)
    {
        List<SurvivalEventSO> availableNormals = new List<SurvivalEventSO>();
        foreach (var ev in normalEventPool)
        {
            if (ev != null && !usedNormalEvents.Contains(ev))
                availableNormals.Add(ev);
        }

        if (availableNormals.Count > 0)
        {
            SurvivalEventSO picked = availableNormals[Random.Range(0, availableNormals.Count)];
            usedNormalEvents.Add(picked);
            ScheduleEvent(picked, currentDay);
        }
        else if (basicEventPool != null && basicEventPool.Count > 0)
        {
            SurvivalEventSO pickedBasic = basicEventPool[Random.Range(0, basicEventPool.Count)];
            ScheduleEvent(pickedBasic, currentDay);
        }
    }

    public void ScheduleEvent(SurvivalEventSO eventData, int triggerDay)
    {
        if (eventData == null) return;
        eventQueue.Enqueue(new ScheduledEvent(eventData, triggerDay));
    }

    // =========================================================
    // 4. UI 표시 및 미보유 아이템 Remove 오브젝트 제어
    // =========================================================
    private void DisplayEvent(SurvivalEventSO data)
    {
        currentEvent = data;

        if (storyTextUI != null)
            storyTextUI.text = data.storyText;

        if (yesToggle != null)
        {
            yesToggle.isOn = false;
            yesToggle.gameObject.SetActive(data.eventType == EventType.YesOrNo);
        }

        isUpdatingToggles = true;
        for (int i = 0; i < choiceSlots.Count; i++)
        {
            ChoiceSlotUI slot = choiceSlots[i];
            if (slot.choiceToggle == null) continue;

            slot.choiceToggle.isOn = false;

            if (data.eventType == EventType.ItemChoice && i < data.itemChoices.Count)
            {
                slot.choiceToggle.gameObject.SetActive(true);
                ItemChoiceOption option = data.itemChoices[i];

                if (option.requiredItem != null)
                {
                    if (slot.itemIcon != null)
                        slot.itemIcon.sprite = option.requiredItem.icon;

                    bool hasItem = HasRequiredItem(option.requiredItem);

                    slot.choiceToggle.interactable = hasItem;
                    if (slot.removeObj != null)
                        slot.removeObj.SetActive(!hasItem);
                }
                else
                {
                    slot.choiceToggle.interactable = false;
                    if (slot.removeObj != null)
                        slot.removeObj.SetActive(true);
                }
            }
            else
            {
                slot.choiceToggle.gameObject.SetActive(false);
                if (slot.removeObj != null)
                    slot.removeObj.SetActive(false);
            }
        }
        isUpdatingToggles = false;
    }

    private void TriggerEnding(string endingID)
    {
        if (!string.IsNullOrWhiteSpace(endingID))
        {
            SceneManager.LoadScene(endingID.Trim());
        }
    }

    public void ResetEventSystem()
    {
        eventQueue = new EventPriorityQueue();
        usedNormalEvents.Clear();
        currentEvent = null;
    }
}
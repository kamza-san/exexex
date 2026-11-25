using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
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
    private bool isUpdatingToggles = false; // 코드로 토글 끌 때 이벤트 중복 호출 방지

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        // 각 Choice 토글에 배타적 선택(1개만 켜짐) 리스너 등록
        for (int i = 0; i < choiceSlots.Count; i++)
        {
            int index = i;
            if (choiceSlots[i].choiceToggle != null)
            {
                choiceSlots[i].choiceToggle.onValueChanged.AddListener((isOn) => OnChoiceToggleChanged(index, isOn));
            }
        }
    }

    // =========================================================
    // 1. 토글 1개 선택 시 나머지 토글 자동 해제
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

    // 현재 켜져 있는 Choice 토글의 인덱스 반환 (전부 꺼져 있으면 -1 반환)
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
    public void ResolveCurrentEvent(int currentDay)
    {
        if (currentEvent == null) return;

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
                selectedBranch = currentEvent.noneChoiceBranch; // 아무 토글도 안 켜져 있으면 선택 안 함 처리
        }

        if (selectedBranch != null)
        {
            EventOutcome finalOutcome = selectedBranch.RollOutcome();
            ApplyOutcome(finalOutcome, currentDay);
        }

        currentEvent = null;
    }

    private void ApplyOutcome(EventOutcome outcome, int currentDay)
    {
        if (outcome == null) return;
        var sm = StateManager.Instance;

        // 결과 보고서 출력
        if (ReportManager.Instance != null && !string.IsNullOrWhiteSpace(outcome.resultReportText))
        {
            ReportManager.Instance.AddReport(outcome.resultReportText);
        }

        if (sm != null)
        {
            // [기능 1] 물자 +- (물, 식량, 도구 SO)
            if (outcome.waterDelta != 0) sm.ChangeWater(outcome.waterDelta);
            if (outcome.foodDelta != 0) sm.ChangeFood(outcome.foodDelta);

            if (outcome.targetItem != null && !string.IsNullOrWhiteSpace(outcome.targetItem.itemKey))
            {
                sm.SetSupply(outcome.targetItem.itemKey.Trim(), outcome.gainItem);
            }

            // [기능 2] 상태 +- (1~4명 랜덤 추첨 후 추가 / 제거 / 즉사)
            ApplyStateChange(sm, outcome.stateChange);
        }

        // [기능 3] 이벤트 큐에 새로운 이벤트 반입 (n일 뒤 발동, 우선순위는 nextEvent 에셋의 priority 자동 사용)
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

        // 생존자 리스트를 무작위로 섞기 (Fisher-Yates Shuffle)
        for (int i = alive.Count - 1; i > 0; i--)
        {
            int randIndex = Random.Range(0, i + 1);
            string temp = alive[i];
            alive[i] = alive[randIndex];
            alive[randIndex] = temp;
        }

        // 요청한 인원수(1~4)와 현재 생존자 수 중 더 작은 값만큼만 뽑아서 중복 없이 적용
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
    /// <summary>
    /// 외부 조건 스크립트에서 특수 이벤트를 우선순위 큐에 직접 반입할 때 호출합니다.
    /// (우선순위는 specialEvent 에셋 자체에 설정된 priority를 따릅니다.)
    /// </summary>
    public void EnqueueSpecialEvent(SurvivalEventSO specialEvent, int triggerDay)
    {
        ScheduleEvent(specialEvent, triggerDay);
    }

    public void PrepareNextDayEvent(int currentDay)
    {
        // 큐가 비어있거나 오늘 발동할 예약 이벤트가 없으면 일반/기본 이벤트 보충
        if (eventQueue.IsEmpty || eventQueue.Peek().triggerDay > currentDay)
        {
            EnqueueFallbackEvent(currentDay);
        }

        // 우선순위 큐에서 오늘 꺼낼 이벤트 추출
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

        // Yes/No 토글 초기화
        if (yesToggle != null)
        {
            yesToggle.isOn = false;
            yesToggle.gameObject.SetActive(data.eventType == EventType.YesOrNo);
        }

        // Choice1 ~ Choice4 토글 및 Remove 오브젝트 세팅
        isUpdatingToggles = true;
        for (int i = 0; i < choiceSlots.Count; i++)
        {
            ChoiceSlotUI slot = choiceSlots[i];
            if (slot.choiceToggle == null) continue;

            // 초기화: 모든 토글 체크 해제
            slot.choiceToggle.isOn = false;

            if (data.eventType == EventType.ItemChoice && i < data.itemChoices.Count)
            {
                slot.choiceToggle.gameObject.SetActive(true);
                ItemChoiceOption option = data.itemChoices[i];

                if (option.requiredItem != null)
                {
                    if (slot.itemIcon != null)
                        slot.itemIcon.sprite = option.requiredItem.icon;

                    // 아이템 보유 여부 확인
                    bool hasItem = StateManager.Instance != null &&
                                   StateManager.Instance.HasSupply(option.requiredItem.itemKey);

                    // 보유 시 선택 가능 + Remove 숨김 / 미보유 시 선택 불가 + Remove 활성화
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
        Debug.Log($"[엔딩 달성] 엔딩 ID: {endingID}");
        // TODO: 엔딩 UI 또는 씬 전환 로직 연결
    }

    public void ResetEventSystem()
    {
        eventQueue = new EventPriorityQueue();
        usedNormalEvents.Clear();
        currentEvent = null;
    }
}
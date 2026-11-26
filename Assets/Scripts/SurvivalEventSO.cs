using System.Collections.Generic;
using UnityEngine;

public enum EventType
{
    YesOrNo,    // 체크 버튼 1개 (미체크 시 No 처리)
    ItemChoice  // 아이템 선택지 (미보유 시 비활성화, 미선택 시 선택 안 함 처리)
}

public enum StateActionType
{
    None,   // 변화 없음
    Add,    // 상태 추가
    Remove, // 상태 제거
    Kill    // 즉시 사망 처리
}

[System.Serializable]
public class StateChangeData
{
    public StateActionType action = StateActionType.None;
    
    [Tooltip("Add 또는 Remove일 때 적용할 상태 (Kill일 때는 무시됨)")]
    public st targetState;

    [Tooltip("적용할 인원수 (1~4명 중 생존자 수만큼 중복 없이 랜덤 추첨)")]
    [Range(1, 4)]
    public int targetCount = 1;
}

[System.Serializable]
public class ItemChangeData
{
    public SupplyItemSO item;
    
    [Tooltip("체크(✔) = 아이템 획득, 해제(☐) = 아이템 손실")]
    public bool gain = true;
}

[System.Serializable]
public class EventOutcome
{
    [Tooltip("확률 가중치 (예: 40과 60을 넣으면 40% / 60% 확률)")]
    [Range(1, 100)]
    public int weight = 100;

    [TextArea(2, 4)]
    public string resultReportText;

    [Header("1. 물자 +- (획득 / 손실)")]
    public int waterDelta;
    public int foodDelta;
    public List<ItemChangeData> itemChanges = new List<ItemChangeData>();

    [Header("2. 상태 +- (추가 / 제거 / 즉사)")]
    public StateChangeData stateChange;

    [Header("3. 우선순위 큐에 새로운 이벤트 반입")]
    public SurvivalEventSO nextEvent;
    public int delayDays = 1;

    [Header("4. 엔딩 보기")]
    public bool triggerEnding;
    public string endingID;
}

[System.Serializable]
public class ChoiceBranch
{
    public List<EventOutcome> outcomes = new List<EventOutcome>();

    public EventOutcome RollOutcome()
    {
        if (outcomes == null || outcomes.Count == 0) return null;
        if (outcomes.Count == 1) return outcomes[0];

        int totalWeight = 0;
        foreach (var o in outcomes) totalWeight += Mathf.Max(1, o.weight);

        int rand = Random.Range(0, totalWeight);
        int current = 0;

        foreach (var o in outcomes)
        {
            current += Mathf.Max(1, o.weight);
            if (rand < current) return o;
        }

        return outcomes[0];
    }
}

[System.Serializable]
public class ItemChoiceOption
{
    public SupplyItemSO requiredItem;
    public ChoiceBranch branch;
}

[CreateAssetMenu(fileName = "NewEvent", menuName = "Survival/Event")]
public class SurvivalEventSO : ScriptableObject
{
    [Header("기본 정보")]
    [Tooltip("이벤트 고유 우선순위 (숫자가 낮을수록 큐에서 먼저 꺼냄. 예: 특수=1, 후속=5, 일반/기본=10)")]
    public int priority = 10;

    public EventType eventType;
    [TextArea(3, 6)]
    public string storyText;

    [Header("타입 1: Yes or No")]
    public ChoiceBranch yesBranch;
    public ChoiceBranch noBranch;

    [Header("타입 2: 아이템 선택")]
    public List<ItemChoiceOption> itemChoices = new List<ItemChoiceOption>();
    public ChoiceBranch noneChoiceBranch;
}
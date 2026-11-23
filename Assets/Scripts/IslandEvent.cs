using System;
using System.Collections.Generic;
using UnityEngine;

public enum EventType
{
    YesOrNo,
    ItemChoice
}

[Serializable]
public class EventOutcome
{
    public string resultText;
    public int foodChange = 0;
    public int waterChange = 0;
    public List<ItemType> gainedItems = new List<ItemType>();
    public List<ItemType> lostItems = new List<ItemType>();
    public string injuredSurvivorName; // 특정 인물 또는 "random"
    public bool isInjury = false;
    public bool isHealing = false;
}

[Serializable]
public class IslandEvent
{
    public string id;
    public string title;
    [TextArea] public string description;
    public EventType type;
    public int priority = 10;
    public int scheduledDay = 1;

    // ItemChoice 이벤트일 때 후보 아이템 4개
    public List<ItemType> itemCandidates = new List<ItemType>();

    // 선택 결과 맵핑
    // YesOrNo: yesOutcome, noOutcome
    public EventOutcome yesOutcome;
    public EventOutcome noOutcome;

    // ItemChoice: 각 아이템 선택시의 outcome, 아무것도 선택 안할 시 noneOutcome
    public List<EventOutcome> itemOutcomes = new List<EventOutcome>();
    public EventOutcome noneOutcome;
}

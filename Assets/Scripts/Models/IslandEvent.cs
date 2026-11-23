using System;
using System.Collections.Generic;

namespace IslandSurvival
{
    public enum EventType
    {
        YesOrNo,
        ItemChoice
    }

    [Serializable]
    public class EventOutcome
    {
        public float probability; // 0.0 ~ 1.0
        public string resultText;
        public Dictionary<ItemType, int> itemChanges = new Dictionary<ItemType, int>();
        public int injuredCount = 0;
        public int deadCount = 0;
        public bool specificItemDestroyed = false;
        public ItemType destroyedItem;
    }

    [Serializable]
    public class EventOption
    {
        public string optionLabel;
        public ItemType? requiredItem = null;
        public List<EventOutcome> outcomes = new List<EventOutcome>();
    }

    public class IslandEvent
    {
        public string id;
        public string title;
        public string description;
        public EventType type;
        public int priority; // 우선순위 (낮을수록 먼저 or 높을수록 먼저)
        public int scheduledDay; // 실행될 일차

        public List<EventOption> options = new List<EventOption>();
        public EventOption defaultOption; // 선택 안함 / No 기본 처리

        public IslandEvent(string id, string title, string description, EventType type, int priority = 10)
        {
            this.id = id;
            this.title = title;
            this.description = description;
            this.type = type;
            this.priority = priority;
        }
    }
}

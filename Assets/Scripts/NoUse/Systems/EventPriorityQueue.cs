using System;
using System.Collections.Generic;

namespace IslandSurvival
{
    public class EventPriorityQueue
    {
        private class Element
        {
            public IslandEvent item;
            public int priority;
            public int scheduledDay;
            public int insertOrder;
        }

        private readonly List<Element> elements = new List<Element>();
        private int orderCounter = 0;

        public int Count => elements.Count;

        public void Enqueue(IslandEvent item, int scheduledDay, int priority = 10)
        {
            item.scheduledDay = scheduledDay;
            item.priority = priority;

            elements.Add(new Element
            {
                item = item,
                priority = priority,
                scheduledDay = scheduledDay,
                insertOrder = orderCounter++
            });
        }

        public IslandEvent DequeueForDay(int currentDay)
        {
            int bestIndex = -1;

            for (int i = 0; i < elements.Count; i++)
            {
                if (elements[i].scheduledDay <= currentDay)
                {
                    if (bestIndex == -1)
                    {
                        bestIndex = i;
                    }
                    else
                    {
                        // 우선순위 높은 순 (priority 값이 작을수록 우선), 같으면 먼저 들어온 순
                        if (elements[i].priority < elements[bestIndex].priority)
                        {
                            bestIndex = i;
                        }
                        else if (elements[i].priority == elements[bestIndex].priority &&
                                 elements[i].insertOrder < elements[bestIndex].insertOrder)
                        {
                            bestIndex = i;
                        }
                    }
                }
            }

            if (bestIndex != -1)
            {
                var target = elements[bestIndex].item;
                elements.RemoveAt(bestIndex);
                return target;
            }

            return null;
        }

        public bool HasEventForDay(int currentDay)
        {
            for (int i = 0; i < elements.Count; i++)
            {
                if (elements[i].scheduledDay <= currentDay)
                    return true;
            }
            return false;
        }

        public void Clear()
        {
            elements.Clear();
        }
    }
}

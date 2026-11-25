using System;
using System.Collections.Generic;

// 우선순위 큐에 들어갈 노드 (예약된 이벤트 + 발동일 + 우선순위)
[Serializable]
public class ScheduledEvent : IComparable<ScheduledEvent>
{
    public SurvivalEventSO eventData;
    public int triggerDay; // 이 날짜가 되거나 지나면 꺼낼 수 있음

    // eventData 자체에 설정된 priority를 그대로 사용
    public int Priority => eventData != null ? eventData.priority : 10;

    public ScheduledEvent(SurvivalEventSO data, int triggerDay)
    {
        this.eventData = data;
        this.triggerDay = triggerDay;
    }

    // Min-Heap 비교 기준: 1순위 발동일(오름차순), 2순위 이벤트 고유 우선순위(오름차순)
    public int CompareTo(ScheduledEvent other)
    {
        if (this.triggerDay != other.triggerDay)
            return this.triggerDay.CompareTo(other.triggerDay);

        return this.Priority.CompareTo(other.Priority);
    }
}

// 자료구조 과제용 직접 구현 최소 힙(Min-Heap) 우선순위 큐
public class EventPriorityQueue
{
    private List<ScheduledEvent> heap = new List<ScheduledEvent>();

    public int Count => heap.Count;
    public bool IsEmpty => heap.Count == 0;

    // 1. 삽입 (Enqueue): O(log N) - 상향 이동(Heapify-Up)
    public void Enqueue(ScheduledEvent item)
    {
        heap.Add(item);
        int childIndex = heap.Count - 1;

        while (childIndex > 0)
        {
            int parentIndex = (childIndex - 1) / 2;
            if (heap[childIndex].CompareTo(heap[parentIndex]) >= 0)
                break;

            Swap(childIndex, parentIndex);
            childIndex = parentIndex;
        }
    }

    // 2. 최상단 조회 (Peek): O(1) - 꺼내지 않고 발동일 확인용
    public ScheduledEvent Peek()
    {
        if (IsEmpty) return null;
        return heap[0];
    }

    // 3. 최상단 추출 (Dequeue): O(log N) - 하향 이동(Heapify-Down)
    public ScheduledEvent Dequeue()
    {
        if (IsEmpty) return null;

        ScheduledEvent root = heap[0];
        int lastIndex = heap.Count - 1;
        heap[0] = heap[lastIndex];
        heap.RemoveAt(lastIndex);

        int parentIndex = 0;
        while (true)
        {
            int leftChild = parentIndex * 2 + 1;
            int rightChild = parentIndex * 2 + 2;
            int smallest = parentIndex;

            if (leftChild < heap.Count && heap[leftChild].CompareTo(heap[smallest]) < 0)
                smallest = leftChild;

            if (rightChild < heap.Count && heap[rightChild].CompareTo(heap[smallest]) < 0)
                smallest = rightChild;

            if (smallest == parentIndex)
                break;

            Swap(parentIndex, smallest);
            parentIndex = smallest;
        }

        return root;
    }

    private void Swap(int i, int j)
    {
        ScheduledEvent temp = heap[i];
        heap[i] = heap[j];
        heap[j] = temp;
    }
}
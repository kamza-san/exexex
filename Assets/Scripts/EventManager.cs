using System;
using System.Collections.Generic;
using UnityEngine;

public class EventManager : MonoBehaviour
{
    public static EventManager Instance { get; private set; }

    private EventPriorityQueue eventQueue = new EventPriorityQueue();
    public IslandEvent CurrentEvent { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public void InitializeDefaultEvents()
    {
        eventQueue = new EventPriorityQueue();

        // 1일차 테스트 이벤트: 4가지 아이템 중 하나 선택하여 소모/사용하는 이벤트
        IslandEvent day1ItemEvent = new IslandEvent
        {
            id = "EVT_DAY1_BEACH_DISCOVERY",
            title = "해변가의 잔해 발견",
            description = "해변가에서 파도에 떠밀려온 튼튼한 보급 상자를 발견했습니다! 겉면이 굳게 닫혀있어 도구가 필요해 보입니다. 어떤 도구를 사용하시겠습니까?",
            type = EventType.ItemChoice,
            priority = 1,
            scheduledDay = 1,
            itemCandidates = new List<ItemType>
            {
                ItemType.SwissArmyKnife,
                ItemType.FryingPan,
                ItemType.DuctTape,
                ItemType.Flashlight
            },
            itemOutcomes = new List<EventOutcome>
            {
                // SwissArmyKnife 선택 시
                new EventOutcome
                {
                    resultText = "맥가이버칼을 이용해 상자의 잠금장치를 말끔하게 열었습니다! 안에서 음식 3개와 식수 2개를 획득했습니다.",
                    foodChange = 3,
                    waterChange = 2
                },
                // FryingPan 선택 시
                new EventOutcome
                {
                    resultText = "후라이팬 모서리로 상자를 강하게 내리쳐 부수었습니다. 식량 1개를 간신히 건졌지만 큰 소리에 주변 야생동물이 놀라 도망쳤습니다.",
                    foodChange = 1
                },
                // DuctTape 선택 시
                new EventOutcome
                {
                    resultText = "상자를 덕트테이프로 단단히 묶어 캠프로 옮겨왔습니다. 테이프를 1개 소모하고 튜브를 1개 획득했습니다!",
                    lostItems = new List<ItemType> { ItemType.DuctTape },
                    gainedItems = new List<ItemType> { ItemType.Tube }
                },
                // Flashlight 선택 시
                new EventOutcome
                {
                    resultText = "손전등으로 상자 틈새를 비춰보았으나 상자를 열지는 못했습니다. 아무것도 얻지 못했습니다."
                }
            },
            noneOutcome = new EventOutcome
            {
                resultText = "도구를 사용하지 않고 지나쳤습니다. 상자는 다음 날 파도에 휩쓸려 사라졌습니다."
            }
        };

        // 2일차 테스트 이벤트: Yes or No 이벤트 (폭우 대비)
        IslandEvent day2YesNoEvent = new IslandEvent
        {
            id = "EVT_DAY2_RAIN_STORM",
            title = "갑작스러운 폭우",
            description = "먼 바다에서 먹구름이 몰려오며 거센 비바람이 몰아치기 시작합니다! 비를 막기 위해 빗물받이를 만들고 임시 거처를 보강하시겠습니까? (Yes: 보강 작업, No: 그냥 비를 피함)",
            type = EventType.YesOrNo,
            priority = 2,
            scheduledDay = 2,
            yesOutcome = new EventOutcome
            {
                resultText = "폭우 속에서 힘을 모아 빗물받이를 설치했습니다! 식수를 4개 확보했지만 누군가 가벼운 부상을 입었습니다.",
                waterChange = 4,
                isInjury = true,
                injuredSurvivorName = "random"
            },
            noOutcome = new EventOutcome
            {
                resultText = "무리하게 밖으로 나가지 않고 거처에 웅크려 비가 지나가기를 기다렸습니다. 비바람에 보관 중이던 음식 1개가 빗물에 젖어 상했습니다.",
                foodChange = -1
            }
        };

        // 3일차 테스트 이벤트: 아이템 선택 이벤트 2 (구급상자/하모니카/체스판/확성기)
        IslandEvent day3ItemEvent = new IslandEvent
        {
            id = "EVT_DAY3_STRANGE_SOUND",
            title = "숲속의 기괴한 소리",
            description = "어두워진 숲속 깊은 곳에서 정체불명의 울음소리가 들려옵니다. 누군가 다친 사람일 수도 있고 맹수일 수도 있습니다. 무엇을 챙겨 확인하러 가시겠습니까?",
            type = EventType.ItemChoice,
            priority = 2,
            scheduledDay = 3,
            itemCandidates = new List<ItemType>
            {
                ItemType.Megaphone,
                ItemType.FirstAidKit,
                ItemType.Harmonica,
                ItemType.SurvivalComic
            },
            itemOutcomes = new List<EventOutcome>
            {
                // Megaphone
                new EventOutcome
                {
                    resultText = "확성기로 경고음을 크게 울려 숲속의 맹수를 쫓아냈습니다! 안전해진 숲 근처에서 돋보기와 식수 1개를 발견했습니다.",
                    waterChange = 1,
                    gainedItems = new List<ItemType> { ItemType.MagnifyingGlass }
                },
                // FirstAidKit
                new EventOutcome
                {
                    resultText = "구급상자를 들고 조심스럽게 다가가니 다친 야생 새가 있었습니다. 상자를 사용하여 새를 치료해주었고 새가 떨어뜨린 식량을 얻었습니다.",
                    foodChange = 2
                },
                // Harmonica
                new EventOutcome
                {
                    resultText = "하모니카를 조용히 연주하자 주위가 평온해졌습니다. 대원들의 스트레스가 풀렸습니다."
                },
                // SurvivalComic
                new EventOutcome
                {
                    resultText = "만화책에서 읽은 무인도 야생동물 대처법을 복습했습니다. 아무런 피해 없이 상황이 종료되었습니다."
                }
            },
            noneOutcome = new EventOutcome
            {
                resultText = "소리를 무시하고 자리를 지켰습니다. 밤새 불안감에 떨었습니다."
            }
        };

        eventQueue.Enqueue(day1ItemEvent, 1, 1);
        eventQueue.Enqueue(day2YesNoEvent, 2, 2);
        eventQueue.Enqueue(day3ItemEvent, 3, 2);
    }

    public void EnqueueEvent(IslandEvent evt, int scheduledDay, int priority = 10)
    {
        eventQueue.Enqueue(evt, scheduledDay, priority);
    }

    public IslandEvent FetchEventForDay(int day)
    {
        CurrentEvent = eventQueue.DequeueForDay(day);
        return CurrentEvent;
    }

    // 이벤트 결과를 StateManager에 적용
    public string ApplyEventOutcome(EventOutcome outcome)
    {
        if (outcome == null) return "아무런 일도 일어나지 않았습니다.";

        var state = StateManager.Instance;

        // 식량/식수 변화
        if (outcome.foodChange > 0) state.AddItem(ItemType.Food, outcome.foodChange);
        else if (outcome.foodChange < 0) state.RemoveItem(ItemType.Food, Mathf.Abs(outcome.foodChange));

        if (outcome.waterChange > 0) state.AddItem(ItemType.Water, outcome.waterChange);
        else if (outcome.waterChange < 0) state.RemoveItem(ItemType.Water, Mathf.Abs(outcome.waterChange));

        // 아이템 획득
        if (outcome.gainedItems != null)
        {
            foreach (var item in outcome.gainedItems)
            {
                state.AddItem(item);
            }
        }

        // 아이템 소모/분실
        if (outcome.lostItems != null)
        {
            foreach (var item in outcome.lostItems)
            {
                state.RemoveItem(item);
            }
        }

        // 부상 처리
        if (outcome.isInjury)
        {
            Survivor target = null;
            if (outcome.injuredSurvivorName == "random" || string.IsNullOrEmpty(outcome.injuredSurvivorName))
            {
                var aliveSurvivors = state.survivors.FindAll(s => s.IsAlive);
                if (aliveSurvivors.Count > 0)
                {
                    target = aliveSurvivors[UnityEngine.Random.Range(0, aliveSurvivors.Count)];
                }
            }
            else
            {
                target = state.GetSurvivor(outcome.injuredSurvivorName);
            }

            if (target != null)
            {
                state.ApplyInjury(target);
            }
        }

        state.RefreshCampState();
        return outcome.resultText;
    }
}

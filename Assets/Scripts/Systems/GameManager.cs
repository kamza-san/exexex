using System;
using System.Collections.Generic;
using UnityEngine;

namespace IslandSurvival
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Game State")]
        public int currentDay = 1;
        public int foodCount = 10;
        public int waterCount = 10;

        // 베이스캠프 생존자 4인 (이든, 올리버, 엠마, 엘레나)
        public List<Survivor> survivors = new List<Survivor>();

        // 보유 물자 목록 (비누적 1개 고유)
        public HashSet<ItemType> possessedItems = new HashSet<ItemType>();

        // 우선순위 큐
        public EventPriorityQueue eventQueue = new EventPriorityQueue();

        // 오늘 등장한 이벤트
        public IslandEvent currentEvent = null;

        // 오늘 플레이어가 선택해둔 옵션 (선택 안 하면 null -> 자동으로 기본 옵션 적용)
        public EventOption chosenOptionForTomorrow = null;

        // 어제 밤/오늘 아침 보고 내용 (결과 안내)
        public List<string> morningReports = new List<string>();

        // 이벤트 로그 / 상태 변경 알림
        public event Action OnDayChanged;
        public event Action OnStateUpdated;
        public event Action<IslandEvent> OnEventStarted;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);

            InitializeGame();
        }

        private void Start()
        {
            StartDay(isFirstDay: true);
        }

        public void InitializeGame()
        {
            currentDay = 1;
            foodCount = 10;
            waterCount = 10;
            chosenOptionForTomorrow = null;
            morningReports.Clear();
            morningReports.Add("무인도 해변에 불시착했습니다. 살아남아야 합니다.");

            // 4인의 생존자: 이든, 올리버, 엠마, 엘레나
            survivors.Clear();
            survivors.Add(new Survivor("이든"));
            survivors.Add(new Survivor("올리버"));
            survivors.Add(new Survivor("엠마"));
            survivors.Add(new Survivor("엘레나"));

            // 비누적 물자 15종 우선 지급
            possessedItems.Clear();
            foreach (ItemType item in Enum.GetValues(typeof(ItemType)))
            {
                if (item != ItemType.Food && item != ItemType.Water)
                {
                    possessedItems.Add(item);
                }
            }

            eventQueue.Clear();
        }

        public void StartDay(bool isFirstDay = false)
        {
            // 배분 플래그 초기화
            foreach (var s in survivors)
            {
                s.willFeedFood = false;
                s.willFeedWater = false;
            }

            chosenOptionForTomorrow = null;

            // 오늘 등장할 이벤트 준비
            ProcessEventForToday();

            OnDayChanged?.Invoke();
            OnStateUpdated?.Invoke();
        }

        private void ProcessEventForToday()
        {
            if (!eventQueue.HasEventForDay(currentDay))
            {
                GenerateBasicEvent();
            }

            currentEvent = eventQueue.DequeueForDay(currentDay);
            if (currentEvent != null)
            {
                OnEventStarted?.Invoke(currentEvent);
            }
        }

        private void GenerateBasicEvent()
        {
            // 이벤트 3종: 0=늑대 습격, 1=곰 습격, 2=아무 일도 없는 평화로운 날
            int rand = UnityEngine.Random.Range(0, 3);
            IslandEvent newEvt;
            if (rand == 0) newEvt = CreateWolfAttackEvent();
            else if (rand == 1) newEvt = CreateBearAttackEvent();
            else newEvt = CreatePeacefulDayEvent();

            eventQueue.Enqueue(newEvt, currentDay, priority: 10);
        }

        // 60초 방식: 이벤트에서 아이템/선택지 선택 (즉시 결과X, 선택만 저장/토글)
        public void SelectEventOption(EventOption option)
        {
            if (chosenOptionForTomorrow == option)
            {
                chosenOptionForTomorrow = null;
            }
            else
            {
                chosenOptionForTomorrow = option;
            }
            OnStateUpdated?.Invoke();
        }

        // 식량 배분 토글
        public bool ToggleFeedFood(Survivor survivor)
        {
            if (!survivor.IsAlive || survivor.isExploring) return false;

            if (survivor.willFeedFood)
            {
                survivor.willFeedFood = false;
                OnStateUpdated?.Invoke();
                return true;
            }
            else
            {
                int currentAllocated = 0;
                foreach (var s in survivors) if (s.willFeedFood) currentAllocated++;

                if (currentAllocated >= foodCount) return false;

                survivor.willFeedFood = true;
                OnStateUpdated?.Invoke();
                return true;
            }
        }

        // 식수 배분 토글
        public bool ToggleFeedWater(Survivor survivor)
        {
            if (!survivor.IsAlive || survivor.isExploring) return false;

            if (survivor.willFeedWater)
            {
                survivor.willFeedWater = false;
                OnStateUpdated?.Invoke();
                return true;
            }
            else
            {
                int currentAllocated = 0;
                foreach (var s in survivors) if (s.willFeedWater) currentAllocated++;

                if (currentAllocated >= waterCount) return false;

                survivor.willFeedWater = true;
                OnStateUpdated?.Invoke();
                return true;
            }
        }

        // 탐사 준비 토글 (1명만 선택 가능)
        public bool TogglePrepareExpedition(Survivor survivor)
        {
            if (!survivor.IsAlive) return false;

            if (survivor.isPreparedForExpedition)
            {
                survivor.isPreparedForExpedition = false;
                OnStateUpdated?.Invoke();
                return true;
            }
            else
            {
                if (!survivor.CanExplore) return false;

                // 혼자 남으면 탐사 불가: 현재 베이스캠프에 남아있는 생존자가 1명 이하
                int campSurvivorsCount = 0;
                foreach (var s in survivors)
                {
                    if (s.IsAtCamp) campSurvivorsCount++;
                }

                if (campSurvivorsCount <= 1) return false;

                // 오직 1명만 선택 가능
                foreach (var s in survivors)
                {
                    s.isPreparedForExpedition = false;
                }

                survivor.isPreparedForExpedition = true;
                OnStateUpdated?.Invoke();
                return true;
            }
        }

        // 60초 방식: 하루를 마치고 다음 날로 넘어가기
        public void EndDayAndNext()
        {
            morningReports.Clear();

            // 1. 이벤트 결과 결산
            ResolveYesterdayEvent();

            // 2. 식량 및 식수 섭취 적용 & 상태 갱신
            ApplyNutritionAndHealth();

            // 3. 탐사 복귀 및 출발 처리
            ProcessExpeditions();

            // 날짜 증가
            currentDay++;

            StartDay();
        }

        private void ResolveYesterdayEvent()
        {
            if (currentEvent == null) return;

            EventOption chosen = chosenOptionForTomorrow ?? currentEvent.defaultOption;
            if (chosen == null || chosen.outcomes.Count == 0)
            {
                morningReports.Add($"[{currentEvent.title}] 아무 일도 일어나지 않았습니다.");
                currentEvent = null;
                return;
            }

            float roll = UnityEngine.Random.value;
            float cumulative = 0f;
            EventOutcome selectedOutcome = chosen.outcomes[0];

            foreach (var outcome in chosen.outcomes)
            {
                cumulative += outcome.probability;
                if (roll <= cumulative)
                {
                    selectedOutcome = outcome;
                    break;
                }
            }

            ApplyOutcome(selectedOutcome);
            morningReports.Add($"<b>[{currentEvent.title}]</b> {selectedOutcome.resultText}");

            currentEvent = null;
        }

        private void ApplyNutritionAndHealth()
        {
            foreach (var s in survivors)
            {
                if (!s.IsAlive || s.isExploring) continue;

                // 음식 섭취
                if (s.willFeedFood && foodCount > 0)
                {
                    foodCount--;
                    s.daysWithoutFood = 0;
                    s.isHungry = false;
                    s.hungryDeathTimer = 0;
                }
                else
                {
                    s.daysWithoutFood++;
                    if (s.daysWithoutFood >= 4 && !s.isHungry)
                    {
                        s.isHungry = true;
                        s.hungryDeathTimer = UnityEngine.Random.Range(2, 4);
                        morningReports.Add($"<color=#E67E22>{s.name}님이 극심한 [허기] 상태에 빠졌습니다!</color>");
                    }
                    else if (s.isHungry)
                    {
                        s.hungryDeathTimer--;
                        if (s.hungryDeathTimer <= 0)
                        {
                            s.health = CharacterHealthCondition.Dead;
                            morningReports.Add($"<color=#C0392B>{s.name}님이 아사(굶주림)로 사망했습니다...</color>");
                            continue;
                        }
                    }
                }

                // 식수 섭취
                if (s.willFeedWater && waterCount > 0)
                {
                    waterCount--;
                    s.daysWithoutWater = 0;
                    s.isDehydrated = false;
                    s.dehydratedDeathTimer = 0;
                }
                else
                {
                    s.daysWithoutWater++;
                    if (s.daysWithoutWater >= 3 && !s.isDehydrated)
                    {
                        s.isDehydrated = true;
                        s.dehydratedDeathTimer = UnityEngine.Random.Range(1, 3);
                        morningReports.Add($"<color=#9B59B6>{s.name}님이 [탈수] 증세를 보이기 시작했습니다!</color>");
                    }
                    else if (s.isDehydrated)
                    {
                        s.dehydratedDeathTimer--;
                        if (s.dehydratedDeathTimer <= 0)
                        {
                            s.health = CharacterHealthCondition.Dead;
                            morningReports.Add($"<color=#C0392B>{s.name}님이 탈수로 사망했습니다...</color>");
                            continue;
                        }
                    }
                }

                // 부상 및 중상 회복 타이머
                if (s.health == CharacterHealthCondition.Injured || s.health == CharacterHealthCondition.Critical)
                {
                    s.healthRecoveryDays--;
                    if (s.healthRecoveryDays <= 0)
                    {
                        if (s.health == CharacterHealthCondition.Critical)
                        {
                            if (UnityEngine.Random.value < 0.5f)
                            {
                                s.health = CharacterHealthCondition.Injured;
                                s.healthRecoveryDays = UnityEngine.Random.Range(2, 4);
                                morningReports.Add($"{s.name}님의 중상 고비가 지나 부상 상태로 호전되었습니다.");
                            }
                            else
                            {
                                s.health = CharacterHealthCondition.Dead;
                                morningReports.Add($"<color=#C0392B>{s.name}님이 중상을 이기지 못하고 사망했습니다...</color>");
                            }
                        }
                        else
                        {
                            s.health = CharacterHealthCondition.Healthy;
                            morningReports.Add($"<color=#2ECC71>{s.name}님의 부상이 완치되어 건강을 되찾았습니다!</color>");
                        }
                    }
                }
            }
        }

        private void ProcessExpeditions()
        {
            int nextDay = currentDay + 1;

            // 1. 현재 탐사 중인 대원의 복귀 체크
            foreach (var s in survivors)
            {
                if (s.isExploring && nextDay >= s.expectedReturnDay)
                {
                    s.isExploring = false;

                    // 규칙:
                    // 떠난 날이 15일차 이하면 확정 복귀
                    // 30일 초과면 무조건 사망
                    // 16~30일 사이는 50% 확률 복귀
                    bool survived = false;
                    if (s.departedDay <= 15)
                    {
                        survived = true;
                    }
                    else if (s.departedDay > 30)
                    {
                        survived = false;
                    }
                    else
                    {
                        survived = (UnityEngine.Random.value < 0.5f);
                    }

                    if (survived)
                    {
                        // 음식/물 약간 획득
                        int gainedFood = UnityEngine.Random.Range(1, 4);
                        int gainedWater = UnityEngine.Random.Range(1, 4);
                        foodCount += gainedFood;
                        waterCount += gainedWater;

                        morningReports.Add($"<color=#3498DB>{s.name}님이 무인도 탐사에서 생환했습니다! (식량 +{gainedFood}, 식수 +{gainedWater} 획득)</color>");
                    }
                    else
                    {
                        s.health = CharacterHealthCondition.Dead;
                        morningReports.Add($"<color=#C0392B>{s.name}님이 탐사 도중 실종되어 돌아오지 못했습니다...</color>");
                    }
                }
            }

            // 2. 어제 탐사를 준비했던 대원 출발 (n+1일차 아침에 캠프를 떠남)
            foreach (var s in survivors)
            {
                if (s.isPreparedForExpedition)
                {
                    s.isPreparedForExpedition = false;
                    s.isExploring = true;
                    s.departedDay = nextDay; // 출발 날짜
                    int duration = UnityEngine.Random.Range(3, 7); // 3~6일 뒤
                    s.expectedReturnDay = nextDay + duration;

                    morningReports.Add($"<color=#F39C12>{s.name}님이 무인도 깊은 곳으로 탐사를 떠났습니다. (예상 귀환: {s.expectedReturnDay}일차)</color>");
                }
            }
        }

        private void ApplyOutcome(EventOutcome outcome)
        {
            if (outcome.specificItemDestroyed)
            {
                possessedItems.Remove(outcome.destroyedItem);
            }

            if (outcome.injuredCount > 0)
            {
                InjureRandomSurvivors(outcome.injuredCount);
            }

            if (outcome.deadCount > 0)
            {
                KillRandomSurvivors(outcome.deadCount);
            }
        }

        public void InjureRandomSurvivors(int count)
        {
            var alive = survivors.FindAll(s => s.IsAtCamp);
            for (int i = 0; i < count && alive.Count > 0; i++)
            {
                int idx = UnityEngine.Random.Range(0, alive.Count);
                var target = alive[idx];
                if (target.health == CharacterHealthCondition.Injured)
                {
                    target.health = CharacterHealthCondition.Critical;
                    target.healthRecoveryDays = UnityEngine.Random.Range(1, 4);
                    morningReports.Add($"{target.name}님이 추가 부상을 입어 [중상]에 빠졌습니다!");
                }
                else
                {
                    target.health = CharacterHealthCondition.Injured;
                    target.healthRecoveryDays = UnityEngine.Random.Range(2, 5);
                    morningReports.Add($"{target.name}님이 부상을 입었습니다.");
                }
            }
        }

        public void KillRandomSurvivors(int count)
        {
            var alive = survivors.FindAll(s => s.IsAtCamp);
            for (int i = 0; i < count && alive.Count > 0; i++)
            {
                int idx = UnityEngine.Random.Range(0, alive.Count);
                var target = alive[idx];
                target.health = CharacterHealthCondition.Dead;
                morningReports.Add($"<color=#C0392B>{target.name}님이 사망했습니다...</color>");
                alive.RemoveAt(idx);
            }
        }

        #region 기본 이벤트 생성자
        private IslandEvent CreatePeacefulDayEvent()
        {
            var evt = new IslandEvent("peaceful_day", "평화로운 하루", "오늘은 섬 주변에 아무런 위협도 없었습니다. 고요한 파도 소리만이 들려옵니다.", EventType.YesOrNo);

            var okOpt = new EventOption { optionLabel = "확인" };
            okOpt.outcomes.Add(new EventOutcome {
                probability = 1.0f,
                resultText = "평화로운 하루가 지나갔습니다."
            });
            evt.options.Add(okOpt);
            evt.defaultOption = okOpt;

            return evt;
        }

        private IslandEvent CreateWolfAttackEvent()
        {
            var evt = new IslandEvent("wolf_attack", "늑대의 습격", "한 무리의 굶주린 늑대들이 캠프로 들이닥쳤습니다! 어떤 물건으로 대처하시겠습니까?", EventType.ItemChoice);

            var knifeOpt = new EventOption { optionLabel = "맥가이버칼", requiredItem = ItemType.SwissArmyKnife };
            knifeOpt.outcomes.Add(new EventOutcome {
                probability = 0.75f,
                resultText = "칼을 휘둘러 늑대를 쫓아냈으나, 칼날이 부러져 쓸모없게 되었습니다. (맥가이버칼 파괴)",
                specificItemDestroyed = true,
                destroyedItem = ItemType.SwissArmyKnife
            });
            knifeOpt.outcomes.Add(new EventOutcome {
                probability = 0.25f,
                resultText = "맥가이버칼로 늑대를 성공적으로 위협하여 아무 피해 없이 쫓아냈습니다!"
            });
            evt.options.Add(knifeOpt);

            var panOpt = new EventOption { optionLabel = "후라이팬", requiredItem = ItemType.FryingPan };
            panOpt.outcomes.Add(new EventOutcome {
                probability = 0.75f,
                resultText = "후라이팬으로 맞서 싸우다 팀원 한 명이 부상을 입었습니다. (랜덤 팀원 1명 부상)",
                injuredCount = 1
            });
            panOpt.outcomes.Add(new EventOutcome {
                probability = 0.25f,
                resultText = "후라이팬을 냄비 뚜껑처럼 시끄럽게 두들겨 늑대들을 기적적으로 쫓아냈습니다!"
            });
            evt.options.Add(panOpt);

            var harOpt = new EventOption { optionLabel = "하모니카", requiredItem = ItemType.Harmonica };
            harOpt.outcomes.Add(new EventOutcome {
                probability = 1.0f,
                resultText = "필사적으로 하모니카를 불어 늑대들의 귀를 찢었습니다. 늑대는 물러갔지만 하모니카는 망가졌습니다. (하모니카 파괴)",
                specificItemDestroyed = true,
                destroyedItem = ItemType.Harmonica
            });
            evt.options.Add(harOpt);

            var scrOpt = new EventOption { optionLabel = "효자손", requiredItem = ItemType.BackScratcher };
            scrOpt.outcomes.Add(new EventOutcome {
                probability = 0.75f,
                resultText = "효자손을 휘두르자 늑대들이 당황하여 슬금슬금 물러났습니다. 아무 일도 없었습니다!"
            });
            scrOpt.outcomes.Add(new EventOutcome {
                probability = 0.25f,
                resultText = "효자손이 부러지며 팀원 한 명이 물려 부상을 입었습니다. (효자손 파괴, 팀원 1명 부상)",
                injuredCount = 1,
                specificItemDestroyed = true,
                destroyedItem = ItemType.BackScratcher
            });
            evt.options.Add(scrOpt);

            var noneOpt = new EventOption { optionLabel = "선택 안 함" };
            noneOpt.outcomes.Add(new EventOutcome {
                probability = 1.0f,
                resultText = "아무런 조치도 취하지 못해 늑대 무리가 캠프를 덮쳤습니다! (랜덤 팀원 3명 부상)",
                injuredCount = 3
            });
            evt.defaultOption = noneOpt;

            return evt;
        }

        private IslandEvent CreateBearAttackEvent()
        {
            var evt = new IslandEvent("bear_attack", "곰의 습격", "거대한 곰이 숲에서 어슬렁거리며 나타났습니다! 어떻게 대처하시겠습니까?", EventType.ItemChoice);

            var megOpt = new EventOption { optionLabel = "확성기", requiredItem = ItemType.Megaphone };
            megOpt.outcomes.Add(new EventOutcome {
                probability = 0.75f,
                resultText = "확성기로 큰 소리를 질렀으나 흥분한 곰의 앞발에 팀원 1명이 부상을 입었습니다. (팀원 1명 부상)",
                injuredCount = 1
            });
            megOpt.outcomes.Add(new EventOutcome {
                probability = 0.25f,
                resultText = "확성기 소리에 곰이 크게 흥분하여 날뛰었습니다. (팀원 2명 부상)",
                injuredCount = 2
            });
            evt.options.Add(megOpt);

            var flaOpt = new EventOption { optionLabel = "손전등", requiredItem = ItemType.Flashlight };
            flaOpt.outcomes.Add(new EventOutcome {
                probability = 0.5f,
                resultText = "손전등 불빛으로 눈을 가렸으나 팀원 1명이 상처를 입었습니다. (팀원 1명 부상)",
                injuredCount = 1
            });
            flaOpt.outcomes.Add(new EventOutcome {
                probability = 0.5f,
                resultText = "손전등을 던져 곰의 시선을 돌렸지만 손전등을 잃어버렸습니다. (손전등 파괴)",
                specificItemDestroyed = true,
                destroyedItem = ItemType.Flashlight
            });
            evt.options.Add(flaOpt);

            var umbOpt = new EventOption { optionLabel = "우산", requiredItem = ItemType.Umbrella };
            umbOpt.outcomes.Add(new EventOutcome {
                probability = 1.0f,
                resultText = "곰 앞에서 갑자기 우산을 팍 펼쳐 놀라게 했습니다! 곰은 도망쳤으나 우산은 박살났습니다. (우산 파괴)",
                specificItemDestroyed = true,
                destroyedItem = ItemType.Umbrella
            });
            evt.options.Add(umbOpt);

            var noneOpt = new EventOption { optionLabel = "선택 안 함" };
            noneOpt.outcomes.Add(new EventOutcome {
                probability = 1.0f,
                resultText = "무방비 상태로 곰의 일격을 받았습니다! (랜덤 팀원 1명 사망)",
                deadCount = 1
            });
            evt.defaultOption = noneOpt;

            return evt;
        }
        #endregion
    }
}

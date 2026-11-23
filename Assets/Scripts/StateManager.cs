using System;
using System.Collections.Generic;
using UnityEngine;

public class StateManager : MonoBehaviour
{
    public static StateManager Instance { get; private set; }

    [Header("Current Resources")]
    [SerializeField] private int foodCount = 5;
    [SerializeField] private int waterCount = 5;
    [SerializeField] private List<ItemType> ownedNonStackableItems = new List<ItemType>();

    [Header("Survivors")]
    public List<Survivor> survivors = new List<Survivor>();

    [Header("Item Database (ScriptableObjects)")]
    public List<ItemData> itemDatabase = new List<ItemData>();

    // 상태 변경 이벤트 (UI 갱신용)
    public event Action OnStateChanged;

    public int FoodCount => foodCount;
    public int WaterCount => waterCount;
    public IReadOnlyList<ItemType> OwnedItems => ownedNonStackableItems;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        InitializeSurvivors();
    }

    private void InitializeSurvivors()
    {
        if (survivors == null || survivors.Count == 0)
        {
            survivors = new List<Survivor>
            {
                new Survivor("Ethan"),
                new Survivor("Oliver"),
                new Survivor("Emma"),
                new Survivor("Elena")
            };
        }
    }

    public ItemData GetItemData(ItemType type)
    {
        return itemDatabase.Find(x => x != null && x.itemType == type);
    }

    public bool HasItem(ItemType type)
    {
        if (type == ItemType.Food) return foodCount > 0;
        if (type == ItemType.Water) return waterCount > 0;
        return ownedNonStackableItems.Contains(type);
    }

    public void AddItem(ItemType type, int count = 1)
    {
        if (type == ItemType.Food)
        {
            foodCount += count;
        }
        else if (type == ItemType.Water)
        {
            waterCount += count;
        }
        else
        {
            if (!ownedNonStackableItems.Contains(type))
            {
                ownedNonStackableItems.Add(type);
            }
        }
        RefreshCampState();
    }

    public bool RemoveItem(ItemType type, int count = 1)
    {
        if (type == ItemType.Food)
        {
            if (foodCount >= count)
            {
                foodCount -= count;
                RefreshCampState();
                return true;
            }
            return false;
        }
        else if (type == ItemType.Water)
        {
            if (waterCount >= count)
            {
                waterCount -= count;
                RefreshCampState();
                return true;
            }
            return false;
        }
        else
        {
            bool removed = ownedNonStackableItems.Remove(type);
            if (removed) RefreshCampState();
            return removed;
        }
    }

    public Survivor GetSurvivor(string name)
    {
        return survivors.Find(s => s.name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    // 부상 처리: 이미 부상이면 중상, 건강하면 부상 (2~3일 뒤 회복)
    public void ApplyInjury(Survivor survivor)
    {
        if (!survivor.IsAlive) return;

        if (survivor.health == CharacterHealthCondition.Healthy)
        {
            survivor.health = CharacterHealthCondition.Injured;
            survivor.healthRecoveryDays = UnityEngine.Random.Range(2, 4); // 2~3일
        }
        else if (survivor.health == CharacterHealthCondition.Injured)
        {
            survivor.health = CharacterHealthCondition.Critical;
            survivor.healthRecoveryDays = UnityEngine.Random.Range(1, 4); // 1~3일
        }
        RefreshCampState();
    }

    public void HealSurvivor(Survivor survivor)
    {
        if (!survivor.IsAlive) return;

        if (survivor.health == CharacterHealthCondition.Critical)
        {
            survivor.health = CharacterHealthCondition.Injured;
            survivor.healthRecoveryDays = UnityEngine.Random.Range(2, 4);
        }
        else if (survivor.health == CharacterHealthCondition.Injured)
        {
            survivor.health = CharacterHealthCondition.Healthy;
            survivor.healthRecoveryDays = 0;
        }
        RefreshCampState();
    }

    // 날짜 경과 시 생존자 상태 업데이트 (허기, 탈수, 부상/중상 회복 및 사망 판정)
    public List<string> ProcessDailySurvivorSurvival()
    {
        List<string> logs = new List<string>();

        foreach (var s in survivors)
        {
            if (!s.IsAlive) continue;

            // 1. 음식 섭취 여부
            if (s.willFeedFood)
            {
                s.daysWithoutFood = 0;
                s.isHungry = false;
                s.hungryDeathTimer = 0;
            }
            else
            {
                s.daysWithoutFood++;
                if (!s.isHungry && s.daysWithoutFood >= UnityEngine.Random.Range(4, 6)) // 4~5일
                {
                    s.isHungry = true;
                    s.hungryDeathTimer = UnityEngine.Random.Range(2, 4); // 2~3일 뒤 사망 위험
                    logs.Add($"[경고] {s.name}이(가) 극심한 허기를 느끼기 시작했습니다!");
                }
                else if (s.isHungry)
                {
                    s.hungryDeathTimer--;
                    if (s.hungryDeathTimer <= 0)
                    {
                        s.health = CharacterHealthCondition.Dead;
                        logs.Add($"[사망] {s.name}이(가) 굶주림을 버티지 못하고 사망했습니다.");
                        continue;
                    }
                }
            }

            // 2. 물 섭취 여부
            if (s.willFeedWater)
            {
                s.daysWithoutWater = 0;
                s.isDehydrated = false;
                s.dehydratedDeathTimer = 0;
            }
            else
            {
                s.daysWithoutWater++;
                if (!s.isDehydrated && s.daysWithoutWater >= UnityEngine.Random.Range(3, 5)) // 3~4일
                {
                    s.isDehydrated = true;
                    s.dehydratedDeathTimer = UnityEngine.Random.Range(1, 3); // 1~2일 뒤 사망 위험
                    logs.Add($"[경고] {s.name}이(가) 심각한 탈수 증세를 보입니다!");
                }
                else if (s.isDehydrated)
                {
                    s.dehydratedDeathTimer--;
                    if (s.dehydratedDeathTimer <= 0)
                    {
                        s.health = CharacterHealthCondition.Dead;
                        logs.Add($"[사망] {s.name}이(가) 탈수로 인해 숨을 거두었습니다.");
                        continue;
                    }
                }
            }

            // 3. 부상 및 중상 회복 판정
            if (s.health == CharacterHealthCondition.Injured)
            {
                s.healthRecoveryDays--;
                if (s.healthRecoveryDays <= 0)
                {
                    s.health = CharacterHealthCondition.Healthy;
                    logs.Add($"[회복] {s.name}의 부상이 완전히 나았습니다.");
                }
            }
            else if (s.health == CharacterHealthCondition.Critical)
            {
                s.healthRecoveryDays--;
                if (s.healthRecoveryDays <= 0)
                {
                    // 1~3일 뒤 랜덤으로 부상으로 호전되거나 사망
                    if (UnityEngine.Random.value < 0.5f)
                    {
                        s.health = CharacterHealthCondition.Injured;
                        s.healthRecoveryDays = UnityEngine.Random.Range(2, 4);
                        logs.Add($"[호전] {s.name}의 고비를 넘겨 중상에서 단순 부상 상태로 회복되었습니다.");
                    }
                    else
                    {
                        s.health = CharacterHealthCondition.Dead;
                        logs.Add($"[사망] {s.name}이(가) 치명적인 부상을 극복하지 못하고 사망했습니다.");
                    }
                }
            }

            // 배분 토글 초기화
            s.willFeedFood = false;
            s.willFeedWater = false;
        }

        RefreshCampState();
        return logs;
    }

    public bool IsGameOver()
    {
        return survivors.TrueForAll(s => !s.IsAlive);
    }

    public void RefreshCampState()
    {
        OnStateChanged?.Invoke();
    }
}

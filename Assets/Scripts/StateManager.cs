using System;
using System.Collections.Generic;
using UnityEngine;

public enum st
{
    Thirsty,    // 탈수 (1~2일 뒤 사망)
    Hunger,     // 허기 (2~3일 뒤 사망)
    Hurt,       // 부상 (2~3일 뒤 치유, 중첩 시 중상 전환)
    SevereHurt  // 중상 (1~3일 뒤 50% 사망 / 50% 부상 전환)
}

[System.Serializable]
public class state
{
    public st stat;
    public int timeleft;

    public state(st stat, int timeleft)
    {
        this.stat = stat;
        this.timeleft = timeleft;
    }
}

public class StateManager : MonoBehaviour
{
    public static StateManager Instance { get; private set; }

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }
    
    private List<state> ethan = new List<state>();
    private List<state> oliver = new List<state>();
    private List<state> emma = new List<state>();
    private List<state> elena = new List<state>();

    private Dictionary<string, bool> isDead = new Dictionary<string, bool>()
    {
        { "ethan", false },
        { "oliver", false },
        { "emma", false },
        { "elena", false }
    };

    private Dictionary<string, bool> supplies = new Dictionary<string, bool>()
    {
        { "k", false }, { "h", false }, { "t", false }, { "c", false }, { "u", false },
        { "a", false }, { "s", false }, { "r", false }, { "d", false }, { "m", false },
        { "f", false }, { "g", false }, { "p", false }, { "l", false }, { "b", false }
    };

    private int water;
    private int food;
    private readonly string[] charNames = { "ethan", "oliver", "emma", "elena" };

    public List<state> ReturnState(string name)
    {
        switch (name.ToLower())
        {
            case "ethan": return ethan;
            case "oliver": return oliver;
            case "emma": return emma;
            case "elena": return elena;
            default: return new List<state>();
        }
    }

    // ==========================================
    // 1. 하루 경과 및 상태 만료(사망/치유) 판정
    // ==========================================
    public void NextDay()
    {
        foreach (string name in charNames)
        {
            if (IsDead(name)) continue;
            UpdateCharacterStates(name);
        }
    }

    private void UpdateCharacterStates(string charName)
    {
        List<state> charStates = ReturnState(charName);

        for (int i = charStates.Count - 1; i >= 0; i--)
        {
            charStates[i].timeleft -= 1;

            if (charStates[i].timeleft <= 0)
            {
                st expiredStat = charStates[i].stat;
                charStates.RemoveAt(i); // 만료된 상태 제거

                switch (expiredStat)
                {
                    case st.Hurt:
                        // 부상: 2~3일 후 자연 치유 완료
                        break;

                    case st.SevereHurt:
                        // 중상: 50% 확률 사망, 50% 확률 부상(2~3일)으로 호전
                        if (UnityEngine.Random.value < 0.5f)
                        {
                            SetDead(charName, true);
                            return;
                        }
                        else
                        {
                            AddState(charName, st.Hurt);
                        }
                        break;

                    case st.Thirsty:
                    case st.Hunger:
                        // 탈수(1~2일), 허기(2~3일) 만료 시 사망
                        SetDead(charName, true);
                        return;
                }
            }
        }
    }

    // ==========================================
    // 2. 상태 추가 (자동 일수 할당 + 덮어쓰기 방지)
    // ==========================================
    
    // 일수를 직접 지정하지 않고 상태만 넘기면 규칙에 맞는 랜덤 일수를 자동 할당
    public void AddState(string charName, st targetStat)
    {
        int autoDuration = GetDefaultDuration(targetStat);
        AddState(charName, targetStat, autoDuration);
    }

    // 일수를 직접 지정하고 싶을 때 사용하는 오버로딩 메서드
    public void AddState(string charName, st targetStat, int duration)
    {
        string key = charName.ToLower();
        if (IsDead(key)) return;

        // [예외 규칙] 부상(Hurt) 상태에서 부상(Hurt)을 또 입으면 중상(SevereHurt)으로 승급
        if (targetStat == st.Hurt && HasState(key, st.Hurt))
        {
            RemoveState(key, st.Hurt);
            AddState(key, st.SevereHurt); // 1~3일 자동 할당
            return;
        }

        // [예외 규칙] 이미 중상(SevereHurt)인데 부상(Hurt)이 들어오면 무시
        if (targetStat == st.Hurt && HasState(key, st.SevereHurt))
        {
            return;
        }

        // [핵심] 이미 동일한 상태가 존재하면 덮어쓰지 않고 그대로 유지
        if (HasState(key, targetStat))
        {
            return;
        }

        ReturnState(key).Add(new state(targetStat, duration));
    }

    // 상태별 기본 랜덤 일수 계산
    private int GetDefaultDuration(st targetStat)
    {
        switch (targetStat)
        {
            case st.Thirsty:    return UnityEngine.Random.Range(2, 4); // 2~3일 -> 당일 차감 후 다음 날 1~2일 표시
            case st.Hunger:     return UnityEngine.Random.Range(2, 4); // 2~3일 -> 당일 차감 후 다음 날 1~2일 표시
            case st.Hurt:       return UnityEngine.Random.Range(3, 5); // 3~4일 -> 당일 차감 후 다음 날 2~3일 표시
            case st.SevereHurt: return UnityEngine.Random.Range(2, 5); // 2~4일 -> 당일 차감 후 다음 날 1~3일 표시
            default:            return 1;
        }
    }

    // ==========================================
    // 3. 상태 제거 / 생사 / 물자 유틸리티
    // ==========================================
    public void RemoveState(string charName, st targetStat)
    {
        ReturnState(charName).RemoveAll(x => x.stat == targetStat);
    }

    public bool HasState(string charName, st targetStat)
    {
        return ReturnState(charName).Exists(x => x.stat == targetStat);
    }

    public void SetDead(string charName, bool dead = true)
    {
        string key = charName.ToLower();
        if (isDead.ContainsKey(key))
        {
            isDead[key] = dead;
            if (dead) ReturnState(key).Clear();
        }
    }

    public bool IsDead(string charName)
    {
        string key = charName.ToLower();
        return isDead.ContainsKey(key) && isDead[key];
    }

    public void ChangeWater(int amount) => water = Mathf.Max(0, water + amount);
    public void ChangeFood(int amount) => food = Mathf.Max(0, food + amount);
    public int GetWater() => water;
    public int GetFood() => food;

    public void SetSupply(string itemKey, bool isOwned)
    {
        if (supplies.ContainsKey(itemKey)) supplies[itemKey] = isOwned;
    }

    public bool HasSupply(string itemKey)
    {
        return supplies.ContainsKey(itemKey) && supplies[itemKey];
    }

    public bool IsAllDead()
    {
        foreach (string name in charNames)
        {
            if (!IsDead(name))
                return false;
        }
        return true;
    }
}
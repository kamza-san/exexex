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

    // =========================================================
    // [핵심] static 데이터: 씬이 바뀌어 오브젝트가 파괴되어도 값은 그대로 유지됨
    // =========================================================
    private static List<state> ethan = new List<state>();
    private static List<state> oliver = new List<state>();
    private static List<state> emma = new List<state>();
    private static List<state> elena = new List<state>();

    private static Dictionary<string, bool> isDead = new Dictionary<string, bool>()
    {
        { "ethan", false },
        { "oliver", false },
        { "emma", false },
        { "elena", false }
    };

    private static Dictionary<string, bool> supplies = new Dictionary<string, bool>()
    {
        { "k", false }, { "h", false }, { "t", false }, { "c", false }, { "u", false },
        { "a", false }, { "s", false }, { "r", false }, { "d", false }, { "m", false },
        { "f", false }, { "g", false }, { "p", false }, { "l", false }, { "b", false }
    };

    private static int water;
    private static int food;
    private readonly string[] charNames = { "ethan", "oliver", "emma", "elena" };

    void Awake()
    {
        // 씬마다 각자의 StateManager가 자연스럽게 Instance가 됨 (DontDestroyOnLoad 불필요)
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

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
                charStates.RemoveAt(i);

                switch (expiredStat)
                {
                    case st.Hurt:
                        break;

                    case st.SevereHurt:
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
                        SetDead(charName, true);
                        return;
                }
            }
        }
    }

    // ==========================================
    // 2. 상태 추가 (자동 일수 할당 + 덮어쓰기 방지)
    // ==========================================
    public void AddState(string charName, st targetStat)
    {
        int autoDuration = GetDefaultDuration(targetStat);
        AddState(charName, targetStat, autoDuration);
    }

    public void AddState(string charName, st targetStat, int duration)
    {
        string key = charName.ToLower();
        if (IsDead(key)) return;

        if (targetStat == st.Hurt && HasState(key, st.Hurt))
        {
            RemoveState(key, st.Hurt);
            AddState(key, st.SevereHurt);
            return;
        }

        if (targetStat == st.Hurt && HasState(key, st.SevereHurt))
        {
            return;
        }

        if (HasState(key, targetStat))
        {
            return;
        }

        ReturnState(key).Add(new state(targetStat, duration));
    }

    private int GetDefaultDuration(st targetStat)
    {
        switch (targetStat)
        {
            case st.Thirsty:    return UnityEngine.Random.Range(1, 2);
            case st.Hunger:     return UnityEngine.Random.Range(2, 4);
            case st.Hurt:       return UnityEngine.Random.Range(3, 5);
            case st.SevereHurt: return UnityEngine.Random.Range(2, 5);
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

    // ==========================================
    // 4. 새 게임 시작 시 정적 데이터 전체 초기화용
    // ==========================================
    public static void ResetAllData()
    {
        ethan.Clear();
        oliver.Clear();
        emma.Clear();
        elena.Clear();

        isDead["ethan"] = false;
        isDead["oliver"] = false;
        isDead["emma"] = false;
        isDead["elena"] = false;

        var keys = new List<string>(supplies.Keys);
        foreach (string k in keys)
            supplies[k] = false;

        water = 0;
        food = 0;
    }
}
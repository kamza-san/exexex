using System;
using System.Collections.Generic;

[Serializable]
public class Survivor
{
    public string name;
    public CharacterHealthCondition health = CharacterHealthCondition.Healthy;
    public int healthRecoveryDays = 0; // 부상/중상 지속/판정 일수

    public int daysWithoutFood = 0;   // 4~5일 안먹으면 허기
    public int daysWithoutWater = 0;  // 3~4일 안마시면 탈수

    public bool isHungry = false;
    public int hungryDeathTimer = 0;  // 허기 후 2~3일 뒤 사망

    public bool isDehydrated = false;
    public int dehydratedDeathTimer = 0; // 탈수 후 1~2일 뒤 사망

    // 오늘 식량/물 배분 토글
    public bool willFeedFood = false;
    public bool willFeedWater = false;

    public bool IsAlive => health != CharacterHealthCondition.Dead;

    public Survivor(string name)
    {
        this.name = name;
        this.health = CharacterHealthCondition.Healthy;
    }

    public string GetStatusString()
    {
        if (!IsAlive) return "<color=#7F8C8D>[사망]</color>";

        List<string> states = new List<string>();

        if (health == CharacterHealthCondition.Injured)
            states.Add($"<color=#E67E22>부상({healthRecoveryDays}일)</color>");
        else if (health == CharacterHealthCondition.Critical)
            states.Add($"<color=#C0392B>중상({healthRecoveryDays}일)</color>");

        if (isHungry)
            states.Add($"<color=#D35400>허기({hungryDeathTimer}일 위험)</color>");
        else if (daysWithoutFood > 0)
            states.Add($"굶음 {daysWithoutFood}일");

        if (isDehydrated)
            states.Add($"<color=#9B59B6>탈수({dehydratedDeathTimer}일 위험)</color>");
        else if (daysWithoutWater > 0)
            states.Add($"목마름 {daysWithoutWater}일");

        if (states.Count == 0)
            return "<color=#2ECC71>건강 (양호)</color>";

        return string.Join(" | ", states);
    }
}

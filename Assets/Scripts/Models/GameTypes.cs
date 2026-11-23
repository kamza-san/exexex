using System;

namespace IslandSurvival
{
    public enum ItemType
    {
        // Stackable
        Food,
        Water,

        // Non-stackable (Only 1 exists)
        SwissArmyKnife,   // 맥가이버칼
        Harmonica,        // 하모니카
        Tube,             // 튜브
        Chessboard,       // 체스판
        Umbrella,         // 우산
        FirstAidKit,      // 구급상자
        SurvivalComic,    // 무인도에서 살아남기(만화)
        RubberDuck,       // 고무 오리
        DuctTape,         // 덕트테이프
        Megaphone,        // 확성기
        Flashlight,       // 손전등
        Gloves,           // 장갑
        FryingPan,        // 후라이팬
        MagnifyingGlass,  // 돋보기
        BackScratcher     // 효자손
    }

    public enum CharacterHealthCondition
    {
        Healthy,    // 정상
        Injured,    // 부상 (탐색불가, 2~4일 지속)
        Critical,   // 중상 (부상 중 재부상, 1~3일 후 회복 or 사망)
        Dead        // 사망
    }

    [Serializable]
    public class Survivor
    {
        public string name;
        public CharacterHealthCondition health = CharacterHealthCondition.Healthy;
        public int healthRecoveryDays = 0; // 부상/중상 회복까지 남은 일수

        public int daysWithoutFood = 0;  // 4~5일 굶으면 허기, 허기 후 2~3일 뒤 사망
        public int daysWithoutWater = 0; // 3~4일 물 못 마시면 탈수, 탈수 후 1~2일 뒤 사망

        public bool isHungry = false;
        public int hungryDeathTimer = 0;

        public bool isDehydrated = false;
        public int dehydratedDeathTimer = 0;

        // 탐사 관련 변수
        public bool isExploring = false;               // 현재 탐사 나가있는 상태 (캠프 부재)
        public bool isPreparedForExpedition = false;   // n일차에 탐사 준비 (n+1일차 출발)
        public int departedDay = 0;                    // 탐사를 떠난 날짜 (n+1일차 시점)
        public int expectedReturnDay = 0;              // 귀환 예정 날짜 (departedDay + 3~6일)

        // 오늘 식량/물 배분 예정 체크 (토글)
        public bool willFeedFood = false;
        public bool willFeedWater = false;

        public bool IsAlive => health != CharacterHealthCondition.Dead;
        public bool IsAtCamp => IsAlive && !isExploring;
        public bool CanExplore => IsAtCamp && !isPreparedForExpedition && health == CharacterHealthCondition.Healthy;

        public Survivor(string name)
        {
            this.name = name;
            this.health = CharacterHealthCondition.Healthy;
        }

        // 상태 확인 칸: 탈수, 허기, 부상, 중상, 탐사 등 핵심 상태만 깔끔하게 표시
        public string GetSimpleStatusString()
        {
            if (!IsAlive) return "<color=#7F8C8D>[사망]</color>";

            System.Collections.Generic.List<string> states = new System.Collections.Generic.List<string>();

            if (isExploring)
                states.Add($"<color=#3498DB>[탐사 중 - 귀환예정 {expectedReturnDay}일차]</color>");
            else if (isPreparedForExpedition)
                states.Add("<color=#F39C12>[내일 탐사 출발 대기]</color>");

            if (health == CharacterHealthCondition.Injured)
                states.Add($"<color=#E67E22>부상({healthRecoveryDays}일 남음)</color>");
            else if (health == CharacterHealthCondition.Critical)
                states.Add($"<color=#C0392B>중상({healthRecoveryDays}일 위독)</color>");

            if (isHungry)
                states.Add($"<color=#D35400>허기({hungryDeathTimer}일 위험)</color>");

            if (isDehydrated)
                states.Add($"<color=#9B59B6>탈수({dehydratedDeathTimer}일 위험)</color>");

            if (states.Count == 0)
                return "<color=#2ECC71>양호 (정상)</color>";

            return string.Join(" | ", states);
        }
    }
}

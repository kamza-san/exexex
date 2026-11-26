using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class DivideManager : MonoBehaviour
{
    public static DivideManager Instance { get; private set; }

    [System.Serializable]
    public class CharacterDivideUI
    {
        public string charName;       // "ethan", "oliver", "emma", "elena"
        public GameObject removeObj;  // 캐릭터 하위 Remove 오브젝트 (사망 시 활성화)
        public Toggle foodToggle;     // 캐릭터 하위 Food 토글
        public Toggle waterToggle;    // 캐릭터 하위 Water 토글

        [HideInInspector] public int daysWithoutFood = 0;   // 연속으로 음식을 안 먹은 일수
        [HideInInspector] public int daysWithoutWater = 0;  // 연속으로 물을 안 마신 일수

        [HideInInspector] public int currentHungerLimit;    // 이번 허기 발동 목표 일수 (4~5일 랜덤)
        [HideInInspector] public int currentThirstyLimit;   // 이번 탈수 발동 목표 일수 (3~4일 랜덤)
    }

    [Header("캐릭터별 분배 UI 연결 (4명)")]
    public List<CharacterDivideUI> characterUIs = new List<CharacterDivideUI>();

    private bool isResetting = false;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        foreach (var ui in characterUIs)
        {
            // 시작 시 각 캐릭터의 첫 허기(4~5일) / 탈수(3~4일) 목표 일수 랜덤 설정
            RollNewLimits(ui);

            if (ui.foodToggle != null)
                ui.foodToggle.onValueChanged.AddListener((isOn) => OnFoodToggleChanged(ui, isOn));

            if (ui.waterToggle != null)
                ui.waterToggle.onValueChanged.AddListener((isOn) => OnWaterToggleChanged(ui, isOn));
        }
    }
    void Start()
    {
        ResetToggles();
    }
    void Update()
    {
        RefreshToggleInteractable();
    }

    void OnEnable()
    {
        RefreshToggleInteractable();
    }

    // 캐릭터별 허기(4~7일), 탈수(3~5일) 발동 목표 일수 랜덤 재설정
    private void RollNewLimits(CharacterDivideUI ui)
    {
        ui.currentHungerLimit = Random.Range(4, 8);   // 4 ~ 7일
        ui.currentThirstyLimit = Random.Range(3, 6);  // 3 ~ 5일
    }

    // =========================================================
    // 1. 실시간 토글 감지 (재고 부족 시 선택 즉시 취소)
    // =========================================================
    private void OnFoodToggleChanged(CharacterDivideUI target, bool isOn)
    {
        if (isResetting) return;

        if (isOn)
        {
            if (GetSelectedFoodCount() > StateManager.Instance.GetFood())
            {
                target.foodToggle.isOn = false;
                return;
            }
        }

        RefreshToggleInteractable();
    }

    private void OnWaterToggleChanged(CharacterDivideUI target, bool isOn)
    {
        if (isResetting) return;

        if (isOn)
        {
            if (GetSelectedWaterCount() > StateManager.Instance.GetWater())
            {
                target.waterToggle.isOn = false;
                return;
            }
        }

        RefreshToggleInteractable();
    }

    // =========================================================
    // 2. 토글 활성화 여부 & 사망 시 Remove 오브젝트 제어
    // =========================================================
    public void RefreshToggleInteractable()
    {
        var sm = StateManager.Instance;
        if (sm == null) return;

        int remainingFood = sm.GetFood() - GetSelectedFoodCount();
        int remainingWater = sm.GetWater() - GetSelectedWaterCount();

        foreach (var ui in characterUIs)
        {
            bool dead = sm.IsDead(ui.charName);

            if (ui.removeObj != null)
            {
                ui.removeObj.SetActive(dead);
            }

            if (ui.foodToggle != null)
            {
                ui.foodToggle.interactable = !dead && (ui.foodToggle.isOn || remainingFood > 0);
            }

            if (ui.waterToggle != null)
            {
                ui.waterToggle.interactable = !dead && (ui.waterToggle.isOn || remainingWater > 0);
            }
        }
    }

    // =========================================================
    // 3. 초기화 기능 (토글 해제 / 게임 재시작 시 카운터 초기화)
    // =========================================================
    public void ResetToggles()
    {
        isResetting = true;

        foreach (var ui in characterUIs)
        {
            if (ui.foodToggle != null) ui.foodToggle.isOn = false;
            if (ui.waterToggle != null) ui.waterToggle.isOn = false;
        }

        isResetting = false;
        RefreshToggleInteractable();
    }

    public void ResetAllCounters()
    {
        foreach (var ui in characterUIs)
        {
            ui.daysWithoutFood = 0;
            ui.daysWithoutWater = 0;
            RollNewLimits(ui);
        }
        ResetToggles();
    }

    // =========================================================
    // 4. 다음 날 넘어갈 때 실제 분배 및 디버프 판정 (GameManager에서 호출)
    // =========================================================
    public void ApplyDivide()
    {
        var sm = StateManager.Instance;
        if (sm == null) return;

        foreach (var ui in characterUIs)
        {
            if (sm.IsDead(ui.charName)) continue;

            // --- [음식 분배 및 허기 판정 (4~5일 미섭취 시 발동)] ---
            if (ui.foodToggle != null && ui.foodToggle.isOn)
            {
                sm.ChangeFood(-1);
                ui.daysWithoutFood = 0;
                ui.currentHungerLimit = Random.Range(4, 6); // 다음 허기까지 4~5일 랜덤 재설정
                sm.RemoveState(ui.charName, st.Hunger);
            }
            else
            {
                ui.daysWithoutFood++;
                if (ui.daysWithoutFood >= ui.currentHungerLimit)
                {
                    sm.AddState(ui.charName, st.Hunger); // 허기 발동 (2~3일 뒤 사망)
                }
            }

            // --- [물 분배 및 탈수 판정 (3~4일 미섭취 시 발동)] ---
            if (ui.waterToggle != null && ui.waterToggle.isOn)
            {
                sm.ChangeWater(-1);
                ui.daysWithoutWater = 0;
                ui.currentThirstyLimit = Random.Range(3, 5); // 다음 탈수까지 3~4일 랜덤 재설정
                sm.RemoveState(ui.charName, st.Thirsty);
            }
            else
            {
                ui.daysWithoutWater++;
                if (ui.daysWithoutWater >= ui.currentThirstyLimit)
                {
                    sm.AddState(ui.charName, st.Thirsty); // 탈수 발동 (1~2일 뒤 사망)
                }
            }
        }

        ResetToggles();
    }

    public int GetSelectedFoodCount()
    {
        int count = 0;
        foreach (var ui in characterUIs)
            if (ui.foodToggle != null && ui.foodToggle.isOn) count++;
        return count;
    }

    public int GetSelectedWaterCount()
    {
        int count = 0;
        foreach (var ui in characterUIs)
            if (ui.waterToggle != null && ui.waterToggle.isOn) count++;
        return count;
    }
}
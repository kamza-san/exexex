using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Current Progress")]
    [SerializeField] private int currentDay = 1;

    [Header("Top / Day Display")]
    [SerializeField] private TextMeshProUGUI dayText; // Daypannel

    [Header("Panels")]
    [SerializeField] private GameObject reportPanel;  // Report (일기)
    [SerializeField] private GameObject dividePanel;  // Divide (식량배분)
    [SerializeField] private GameObject explorePanel; // Explore (탐사진행)
    [SerializeField] private GameObject eventPanel;   // Event (사건사고)
    [SerializeField] private GameObject logPanel;     // Log (정산/결과)

    [Header("Tab Buttons")]
    [SerializeField] private Button reportTabButton;   // ReportButton ("일기")
    [SerializeField] private Button divideTabButton;   // Button (1) ("식량배분")
    [SerializeField] private Button exploreTabButton;  // Button (2) ("탐사진행")
    [SerializeField] private Button eventTabButton;    // Button (3) ("사건사고")

    [Header("Event UI Elements")]
    [SerializeField] private TextMeshProUGUI eventDescText;
    [SerializeField] private Toggle[] choiceToggles; // Choice1, Choice2, Choice3, Choice4
    private Image[] choiceBackgroundImages;
    private Image[] choiceRemoveImages;

    [Header("Divide UI Elements (Ethan, Oliver, Emma, Elena)")]
    [SerializeField] private SurvivorSlotUI[] survivorSlots;

    [Header("Debug / State Overlay View")]
    private GameObject stateOverlayUI;
    private TextMeshProUGUI resourceInfoText;
    private TextMeshProUGUI survivorInfoText;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        // 필드가 비어있으면 런타임에 Back 하위에서 이름으로 자동 탐색하여 연결 (안전장치)
        AutoBindPanelsAndButtons();

        InitializeChoiceElements();
        SetupTabButtons();
        SetupSurvivorSlots();
        CreateStateOverlayUI();

        if (EventManager.Instance != null)
        {
            EventManager.Instance.InitializeDefaultEvents();
        }

        if (StateManager.Instance != null)
        {
            StateManager.Instance.OnStateChanged += UpdateStateUI;
        }

        StartDay(currentDay);
    }

    private void AutoBindPanelsAndButtons()
    {
        Transform back = null;
        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas != null)
        {
            back = canvas.transform.Find("Back");
        }

        if (back != null)
        {
            if (reportPanel == null) reportPanel = back.Find("Report")?.gameObject;
            if (dividePanel == null) dividePanel = back.Find("Divide")?.gameObject;
            if (explorePanel == null) explorePanel = back.Find("Explore")?.gameObject;
            if (eventPanel == null) eventPanel = back.Find("Event")?.gameObject;
            if (logPanel == null) logPanel = back.Find("Log")?.gameObject;

            if (reportTabButton == null) reportTabButton = back.Find("ReportButton")?.GetComponent<Button>();
            if (divideTabButton == null) divideTabButton = back.Find("Button (1)")?.GetComponent<Button>();
            if (exploreTabButton == null) exploreTabButton = back.Find("Button (2)")?.GetComponent<Button>();
            if (eventTabButton == null) eventTabButton = back.Find("Button (3)")?.GetComponent<Button>();

            if (dayText == null) dayText = back.Find("Daypannel")?.GetComponent<TextMeshProUGUI>();
        }

        // 버튼 하위 Text의 raycastTarget 강제 false
        Button[] allButtons = new Button[] { reportTabButton, divideTabButton, exploreTabButton, eventTabButton };
        foreach (var btn in allButtons)
        {
            if (btn != null)
            {
                var tmps = btn.GetComponentsInChildren<TextMeshProUGUI>(true);
                foreach (var t in tmps) t.raycastTarget = false;
            }
        }
    }

    private void OnDestroy()
    {
        if (StateManager.Instance != null)
        {
            StateManager.Instance.OnStateChanged -= UpdateStateUI;
        }
    }

    private void InitializeChoiceElements()
    {
        if (choiceToggles != null && choiceToggles.Length > 0)
        {
            choiceBackgroundImages = new Image[choiceToggles.Length];
            choiceRemoveImages = new Image[choiceToggles.Length];

            for (int i = 0; i < choiceToggles.Length; i++)
            {
                if (choiceToggles[i] == null) continue;

                // Toggle 자체를 토글 그룹처럼 하나만 켜지거나 단독 온오프되도록 처리
                int index = i;
                choiceToggles[i].onValueChanged.AddListener((isOn) => OnChoiceToggleChanged(index, isOn));

                // Background Image
                Transform bg = choiceToggles[i].transform.Find("Background");
                if (bg != null)
                {
                    choiceBackgroundImages[i] = bg.GetComponent<Image>();
                    Transform rem = bg.Find("Remove");
                    if (rem != null)
                    {
                        choiceRemoveImages[i] = rem.GetComponent<Image>();
                    }
                }
            }
        }
    }

    private void OnChoiceToggleChanged(int changedIndex, bool isOn)
    {
        if (isOn)
        {
            // 다른 토글들은 모두 해제 (단일 선택 규칙)
            for (int i = 0; i < choiceToggles.Length; i++)
            {
                if (i != changedIndex && choiceToggles[i] != null && choiceToggles[i].isOn)
                {
                    choiceToggles[i].isOn = false;
                }
            }
        }
    }

    private void SetupTabButtons()
    {
        // 상단 탭 버튼 클릭 시 각각의 패널 토글 (켜져 있으면 끄거나 전환)
        if (reportTabButton != null)
        {
            reportTabButton.onClick.RemoveAllListeners();
            reportTabButton.onClick.AddListener(() => TogglePanel(reportPanel));
        }
        if (divideTabButton != null)
        {
            divideTabButton.onClick.RemoveAllListeners();
            divideTabButton.onClick.AddListener(() => TogglePanel(dividePanel));
        }
        if (exploreTabButton != null)
        {
            exploreTabButton.onClick.RemoveAllListeners();
            exploreTabButton.onClick.AddListener(() => TogglePanel(explorePanel));
        }
        if (eventTabButton != null)
        {
            eventTabButton.onClick.RemoveAllListeners();
            eventTabButton.onClick.AddListener(() => TogglePanel(eventPanel));
        }
    }

    public void TogglePanel(GameObject targetPanel)
    {
        Debug.Log($"[GameManager] TogglePanel called for: {(targetPanel != null ? targetPanel.name : "NULL")}");

        if (targetPanel == null)
        {
            Debug.LogWarning("[GameManager] targetPanel is null! Attempting to re-bind...");
            AutoBindPanelsAndButtons();
            return;
        }

        bool willActive = !targetPanel.activeSelf;
        Debug.Log($"[GameManager] targetPanel {targetPanel.name} activeSelf was {targetPanel.activeSelf}, changing to {willActive}");

        if (reportPanel != null) reportPanel.SetActive(targetPanel == reportPanel && willActive);
        if (dividePanel != null) dividePanel.SetActive(targetPanel == dividePanel && willActive);
        if (explorePanel != null) explorePanel.SetActive(targetPanel == explorePanel && willActive);
        if (eventPanel != null) eventPanel.SetActive(targetPanel == eventPanel && willActive);
    }

    private void SetupSurvivorSlots()
    {
        if (survivorSlots != null)
        {
            for (int i = 0; i < survivorSlots.Length; i++)
            {
                if (survivorSlots[i] != null)
                {
                    survivorSlots[i].Initialize(this);
                }
            }
        }
    }

    public void StartDay(int day)
    {
        currentDay = day;
        if (dayText != null)
        {
            dayText.text = $"{currentDay} Day";
        }

        // 새 이벤트 가져오기
        var evt = EventManager.Instance.FetchEventForDay(currentDay);
        DisplayEvent(evt);

        // 일차 시작 시 이벤트 탭을 켜줌
        if (eventPanel != null) eventPanel.SetActive(true);
        if (reportPanel != null) reportPanel.SetActive(false);
        if (dividePanel != null) dividePanel.SetActive(false);
        if (explorePanel != null) explorePanel.SetActive(false);
        UpdateStateUI();
    }

    private void DisplayEvent(IslandEvent evt)
    {
        if (evt == null)
        {
            if (eventDescText != null) eventDescText.text = "오늘은 특별한 사건 없이 평온한 하루가 지나갑니다.";
            for (int i = 0; i < choiceToggles.Length; i++)
            {
                if (choiceToggles[i] != null) choiceToggles[i].gameObject.SetActive(false);
            }
            return;
        }

        if (eventDescText != null)
        {
            eventDescText.text = $"<b>[{evt.title}]</b>\n\n{evt.description}";
        }

        if (evt.type == EventType.YesOrNo)
        {
            // Choice1 하나만 켜두고 Yes용으로 사용
            for (int i = 0; i < choiceToggles.Length; i++)
            {
                if (choiceToggles[i] == null) continue;

                if (i == 0)
                {
                    choiceToggles[i].gameObject.SetActive(true);
                    choiceToggles[i].isOn = false;
                    choiceToggles[i].interactable = true;
                    if (choiceRemoveImages[i] != null) choiceRemoveImages[i].gameObject.SetActive(false);
                }
                else
                {
                    choiceToggles[i].gameObject.SetActive(false);
                }
            }
        }
        else if (evt.type == EventType.ItemChoice)
        {
            // 최대 4개 아이템 후보 나열
            for (int i = 0; i < choiceToggles.Length; i++)
            {
                if (choiceToggles[i] == null) continue;

                if (i < evt.itemCandidates.Count)
                {
                    choiceToggles[i].gameObject.SetActive(true);
                    choiceToggles[i].isOn = false;

                    ItemType item = evt.itemCandidates[i];
                    bool hasItem = StateManager.Instance.HasItem(item);
                    var itemData = StateManager.Instance.GetItemData(item);

                    // 아이콘 세팅
                    if (choiceBackgroundImages[i] != null && itemData != null && itemData.itemIcon != null)
                    {
                        choiceBackgroundImages[i].sprite = itemData.itemIcon;
                    }

                    // 아이템이 없으면 Remove 표시 및 비활성화
                    if (hasItem)
                    {
                        choiceToggles[i].interactable = true;
                        if (choiceRemoveImages[i] != null) choiceRemoveImages[i].gameObject.SetActive(false);
                    }
                    else
                    {
                        choiceToggles[i].interactable = false;
                        if (choiceRemoveImages[i] != null) choiceRemoveImages[i].gameObject.SetActive(true);
                    }
                }
                else
                {
                    choiceToggles[i].gameObject.SetActive(false);
                }
            }
        }
    }

    // 식량/물 배분 토글 제어: 보유 식량 초과 배분 방지
    public bool CanAllocateFood()
    {
        int allocated = 0;
        foreach (var s in StateManager.Instance.survivors)
        {
            if (s.willFeedFood) allocated++;
        }
        return allocated < StateManager.Instance.FoodCount;
    }

    public bool CanAllocateWater()
    {
        int allocated = 0;
        foreach (var s in StateManager.Instance.survivors)
        {
            if (s.willFeedWater) allocated++;
        }
        return allocated < StateManager.Instance.WaterCount;
    }

    // 다음 날로 넘어가기 버튼 (Log / Next Day)
    public void OnLogOrNextDayClicked()
    {
        if (StateManager.Instance.IsGameOver())
        {
            ShowLogMessage("<color=red><b>GAME OVER</b></color>\n모든 생존자가 사망했습니다...");
            return;
        }

        // 1. 현재 이벤트 처리
        StringBuilder dayLog = new StringBuilder();
        dayLog.AppendLine($"<b>=== {currentDay}일차 정산 보고 ===</b>\n");

        var curEvt = EventManager.Instance.CurrentEvent;
        if (curEvt != null)
        {
            EventOutcome chosenOutcome = null;

            if (curEvt.type == EventType.YesOrNo)
            {
                bool isYes = (choiceToggles[0] != null && choiceToggles[0].isOn);
                chosenOutcome = isYes ? curEvt.yesOutcome : curEvt.noOutcome;
                dayLog.AppendLine($"[사건 선택] {(isYes ? "Yes 선택" : "No (선택 안함)")}");
            }
            else if (curEvt.type == EventType.ItemChoice)
            {
                int selectedIdx = -1;
                for (int i = 0; i < choiceToggles.Length; i++)
                {
                    if (choiceToggles[i] != null && choiceToggles[i].gameObject.activeSelf && choiceToggles[i].isOn)
                    {
                        selectedIdx = i;
                        break;
                    }
                }

                if (selectedIdx >= 0 && selectedIdx < curEvt.itemOutcomes.Count)
                {
                    chosenOutcome = curEvt.itemOutcomes[selectedIdx];
                    var itemData = StateManager.Instance.GetItemData(curEvt.itemCandidates[selectedIdx]);
                    string itemName = itemData != null ? itemData.itemName : curEvt.itemCandidates[selectedIdx].ToString();
                    dayLog.AppendLine($"[도구 사용] {itemName} 사용");
                }
                else
                {
                    chosenOutcome = curEvt.noneOutcome;
                    dayLog.AppendLine("[도구 사용] 선택하지 않음");
                }
            }

            string outcomeText = EventManager.Instance.ApplyEventOutcome(chosenOutcome);
            dayLog.AppendLine($"결과: {outcomeText}\n");
        }

        // 2. 생존자 식량/식수 소모 및 일일 생존 판정
        int foodConsumed = 0;
        int waterConsumed = 0;
        foreach (var s in StateManager.Instance.survivors)
        {
            if (s.willFeedFood) foodConsumed++;
            if (s.willFeedWater) waterConsumed++;
        }

        StateManager.Instance.RemoveItem(ItemType.Food, foodConsumed);
        StateManager.Instance.RemoveItem(ItemType.Water, waterConsumed);
        dayLog.AppendLine($"[물자 소비] 식량 {foodConsumed}개 소모, 식수 {waterConsumed}개 소모");

        var survivalLogs = StateManager.Instance.ProcessDailySurvivorSurvival();
        foreach (var sl in survivalLogs)
        {
            dayLog.AppendLine(sl);
        }

        // 결과 일지 출력
        ShowLogMessage(dayLog.ToString());

        // 다음 날 시작 준비
        currentDay++;
        if (dayText != null) dayText.text = $"{currentDay} Day";

        // 새 이벤트 세팅
        var nextEvt = EventManager.Instance.FetchEventForDay(currentDay);
        DisplayEvent(nextEvt);

        // UI 갱신
        UpdateStateUI();
    }

    private void ShowLogMessage(string msg)
    {
        if (logPanel != null)
        {
            var tmp = logPanel.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null) tmp.text = msg;
        }
    }

    // 독립적인 물자/캐릭터 상태 확인용 온스크린 뷰어 생성
    [Header("Font Settings")]
    [SerializeField] private TMP_FontAsset customFont;

    private void CreateStateOverlayUI()
    {
        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        stateOverlayUI = new GameObject("StateOverlayUI", typeof(RectTransform));
        stateOverlayUI.transform.SetParent(canvas.transform, false);

        RectTransform rt = stateOverlayUI.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0.28f);
        rt.offsetMin = new Vector2(30, 20);
        rt.offsetMax = new Vector2(-30, -10);

        Image bg = stateOverlayUI.AddComponent<Image>();
        bg.color = new Color(0.08f, 0.1f, 0.14f, 0.9f);

        // 물자 텍스트
        GameObject resObj = new GameObject("ResourceText", typeof(RectTransform));
        resObj.transform.SetParent(stateOverlayUI.transform, false);
        RectTransform resRt = resObj.GetComponent<RectTransform>();
        resRt.anchorMin = new Vector2(0.02f, 0.05f);
        resRt.anchorMax = new Vector2(0.38f, 0.95f);
        resRt.offsetMin = Vector2.zero;
        resRt.offsetMax = Vector2.zero;
        resourceInfoText = resObj.AddComponent<TextMeshProUGUI>();
        if (customFont != null) resourceInfoText.font = customFont;
        resourceInfoText.fontSize = 17;
        resourceInfoText.color = Color.white;

        // 생존자 텍스트
        GameObject survObj = new GameObject("SurvivorText", typeof(RectTransform));
        survObj.transform.SetParent(stateOverlayUI.transform, false);
        RectTransform survRt = survObj.GetComponent<RectTransform>();
        survRt.anchorMin = new Vector2(0.40f, 0.05f);
        survRt.anchorMax = new Vector2(0.98f, 0.95f);
        survRt.offsetMin = Vector2.zero;
        survRt.offsetMax = Vector2.zero;
        survivorInfoText = survObj.AddComponent<TextMeshProUGUI>();
        if (customFont != null) survivorInfoText.font = customFont;
        survivorInfoText.fontSize = 17;
        survivorInfoText.color = Color.white;
    }

    public void UpdateStateUI()
    {
        if (StateManager.Instance == null) return;

        // 1. 물자 상태
        if (resourceInfoText != null)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("<b>[캠프 보유 물자]</b>");
            sb.AppendLine($"<color=#F1C40F>음식(Food)</color>: {StateManager.Instance.FoodCount}개");
            sb.AppendLine($"<color=#3498DB>식수(Water)</color>: {StateManager.Instance.WaterCount}개");
            sb.Append("<color=#2ECC71>보유 도구</color>: ");

            var items = StateManager.Instance.OwnedItems;
            if (items.Count == 0)
            {
                sb.Append("없음");
            }
            else
            {
                List<string> names = new List<string>();
                foreach (var it in items)
                {
                    var data = StateManager.Instance.GetItemData(it);
                    names.Add(data != null ? data.itemName : it.ToString());
                }
                sb.Append(string.Join(", ", names));
            }
            resourceInfoText.text = sb.ToString();
        }

        // 2. 생존자 상태
        if (survivorInfoText != null)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("<b>[생존자 상태 및 배분]</b>");
            foreach (var s in StateManager.Instance.survivors)
            {
                string alloc = $"[음식:{(s.willFeedFood ? "O" : "X")}, 물:{(s.willFeedWater ? "O" : "X")}]";
                sb.AppendLine($"• <b>{s.name}</b> {alloc} : {s.GetStatusString()}");
            }
            survivorInfoText.text = sb.ToString();
        }

        // 3. Divide 패널 슬롯 업데이트
        if (survivorSlots != null)
        {
            foreach (var slot in survivorSlots)
            {
                if (slot != null) slot.Refresh();
            }
        }
    }
}

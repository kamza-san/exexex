using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace IslandSurvival
{
    public class SurvivalUIManager : MonoBehaviour
    {
        [Header("Main Panels")]
        [Tooltip("60초 일지 스타일의 메인 창")]
        public GameObject journalWindow;
        public Button toggleJournalButton;

        [Header("Header Info")]
        public TextMeshProUGUI dayHeaderText;
        public TextMeshProUGUI resourceOverviewText;
        public TextMeshProUGUI inventoryText;

        [Header("60s Tab Navigation Buttons")]
        public Button tabReportButton;       // 1. 결과 보고 칸
        public Button tabRationButton;       // 2. 식량 배분 칸
        public Button tabStatusButton;       // 3. 상태 확인 칸
        public Button tabEventButton;        // 4. 이벤트 선택 칸
        public Button tabExpeditionButton;   // 5. 탐사 준비 칸

        [Header("60s Content Panels")]
        public GameObject reportPanel;
        public GameObject rationPanel;
        public GameObject statusPanel;
        public GameObject eventPanel;
        public GameObject expeditionPanel;

        [Header("1. Report Tab Components")]
        public TextMeshProUGUI reportLogContentText;

        [Header("2. Ration Tab Components")]
        public Transform rationSurvivorsContainer;
        public TextMeshProUGUI rationSummaryText;

        [Header("3. Status Tab Components")]
        public TextMeshProUGUI statusListContentText;

        [Header("4. Event Tab Components")]
        public TextMeshProUGUI eventTitleText;
        public TextMeshProUGUI eventDescText;
        public Transform optionsContainer;
        public TextMeshProUGUI currentSelectionStatusText;

        [Header("5. Expedition Tab Components")]
        public Transform expeditionSurvivorsContainer;
        public TextMeshProUGUI expeditionSummaryText;

        [Header("Common Next Day Button (Footer)")]
        public Button nextDayButton;

        [Header("Font Settings")]
        public TMP_FontAsset customFont;

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnDayChanged += RefreshAllUI;
                GameManager.Instance.OnStateUpdated += RefreshAllUI;
                GameManager.Instance.OnEventStarted += DisplayEvent;
            }

            if (toggleJournalButton != null)
            {
                toggleJournalButton.onClick.AddListener(ToggleJournal);
            }

            // 5개 탭 전환 버튼 바인딩
            if (tabReportButton != null) tabReportButton.onClick.AddListener(() => SwitchTab(0));
            if (tabRationButton != null) tabRationButton.onClick.AddListener(() => SwitchTab(1));
            if (tabStatusButton != null) tabStatusButton.onClick.AddListener(() => SwitchTab(2));
            if (tabEventButton != null) tabEventButton.onClick.AddListener(() => SwitchTab(3));
            if (tabExpeditionButton != null) tabExpeditionButton.onClick.AddListener(() => SwitchTab(4));

            // 하단 항상 노출되는 '다음 날로 넘어가기' 버튼
            if (nextDayButton != null) nextDayButton.onClick.AddListener(OnNextDayClicked);

            // 초기 탭: 1. 결과 보고
            SwitchTab(0);
            RefreshAllUI();
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (Keyboard.current.tabKey.wasPressedThisFrame || Keyboard.current.jKey.wasPressedThisFrame)
                {
                    ToggleJournal();
                }
            }
#else
            if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.J))
            {
                ToggleJournal();
            }
#endif
        }

        public void ToggleJournal()
        {
            if (journalWindow != null)
            {
                journalWindow.SetActive(!journalWindow.activeSelf);
            }
        }

        public void SwitchTab(int tabIndex)
        {
            if (reportPanel != null) reportPanel.SetActive(tabIndex == 0);
            if (rationPanel != null) rationPanel.SetActive(tabIndex == 1);
            if (statusPanel != null) statusPanel.SetActive(tabIndex == 2);
            if (eventPanel != null) eventPanel.SetActive(tabIndex == 3);
            if (expeditionPanel != null) expeditionPanel.SetActive(tabIndex == 4);

            HighlightActiveTabButton(tabIndex);
            RefreshAllUI();
        }

        private void HighlightActiveTabButton(int activeIndex)
        {
            Button[] buttons = { tabReportButton, tabRationButton, tabStatusButton, tabEventButton, tabExpeditionButton };
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] != null)
                {
                    var img = buttons[i].GetComponent<Image>();
                    if (img != null)
                    {
                        img.color = (i == activeIndex) ? new Color(0.85f, 0.65f, 0.25f, 1f) : new Color(0.3f, 0.35f, 0.4f, 1f);
                    }
                }
            }
        }

        public void RefreshAllUI()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            // 상단 공통 정보 (식재료 제거)
            if (dayHeaderText != null)
            {
                dayHeaderText.text = $"[ {gm.currentDay}일차 ]";
            }

            if (resourceOverviewText != null)
            {
                resourceOverviewText.text = $"보유 식량: {gm.foodCount}개  |  보유 식수: {gm.waterCount}개";
            }

            if (inventoryText != null)
            {
                string inv = "<b>[보유 물자]</b>: ";
                foreach (var it in gm.possessedItems) inv += $"{it}, ";
                inventoryText.text = inv.TrimEnd(' ', ',');
            }

            // 1. 결과 보고 칸 ("1일차 어쩌구" 머리말 없이 내용만 자연스럽게 안내)
            if (reportLogContentText != null)
            {
                reportLogContentText.text = string.Join("\n\n", gm.morningReports);
            }

            // 2. 식량 배분 칸
            RefreshRationPanel();

            // 3. 상태 확인 칸 (핵심 상태만 노출)
            if (statusListContentText != null)
            {
                string info = "";
                foreach (var s in gm.survivors)
                {
                    string colorTag = s.IsAlive ? "#2ECC71" : "#E74C3C";
                    info += $"<size=22><color={colorTag}>● {s.name}</color></size> : <b>{s.GetSimpleStatusString()}</b>\n\n";
                }
                statusListContentText.text = info;
            }

            // 4. 이벤트 선택 칸 현재 상태
            if (currentSelectionStatusText != null)
            {
                if (gm.chosenOptionForTomorrow != null)
                {
                    currentSelectionStatusText.text = $"현재 선택됨: <color=#F39C12><b>[{gm.chosenOptionForTomorrow.optionLabel}]</b></color> (내일 아침 결과 반영)";
                }
                else
                {
                    currentSelectionStatusText.text = "현재 선택됨: <color=#BDC3C7><b>[선택 안 함 (기본)]</b></color> (아무것도 안 누르면 자동 적용)";
                }
            }

            // 5. 탐사 준비 칸
            RefreshExpeditionPanel();
        }

        private void RefreshRationPanel()
        {
            var gm = GameManager.Instance;
            if (gm == null || rationSurvivorsContainer == null) return;

            int childCount = rationSurvivorsContainer.childCount;
            int totalFeedFood = 0;
            int totalFeedWater = 0;

            for (int i = 0; i < gm.survivors.Count; i++)
            {
                var s = gm.survivors[i];
                if (s.willFeedFood) totalFeedFood++;
                if (s.willFeedWater) totalFeedWater++;

                if (i < childCount)
                {
                    Transform rowTrans = rationSurvivorsContainer.GetChild(i);
                    var nameTxt = rowTrans.Find("NameText")?.GetComponent<TextMeshProUGUI>();
                    var foodBtn = rowTrans.Find("FoodButton")?.GetComponent<Button>();
                    var waterBtn = rowTrans.Find("WaterButton")?.GetComponent<Button>();

                    if (nameTxt != null)
                    {
                        nameTxt.text = $"{s.name} ({s.health})";
                        if (customFont != null) nameTxt.font = customFont;
                    }

                    if (foodBtn != null)
                    {
                        foodBtn.interactable = s.IsAlive && (!s.isExploring);
                        var img = foodBtn.GetComponent<Image>();
                        if (img != null)
                        {
                            img.color = s.willFeedFood ? new Color(0.2f, 0.75f, 0.35f, 1f) : new Color(0.4f, 0.4f, 0.4f, 1f);
                        }
                        var txt = foodBtn.GetComponentInChildren<TextMeshProUGUI>();
                        if (txt != null)
                        {
                            txt.text = s.willFeedFood ? "음식 배분됨 [V]" : "음식 배분하기";
                            if (customFont != null) txt.font = customFont;
                        }
                    }

                    if (waterBtn != null)
                    {
                        waterBtn.interactable = s.IsAlive && (!s.isExploring);
                        var img = waterBtn.GetComponent<Image>();
                        if (img != null)
                        {
                            img.color = s.willFeedWater ? new Color(0.2f, 0.55f, 0.95f, 1f) : new Color(0.4f, 0.4f, 0.4f, 1f);
                        }
                        var txt = waterBtn.GetComponentInChildren<TextMeshProUGUI>();
                        if (txt != null)
                        {
                            txt.text = s.willFeedWater ? "식수 배분됨 [V]" : "식수 배분하기";
                            if (customFont != null) txt.font = customFont;
                        }
                    }
                }
            }

            if (rationSummaryText != null)
            {
                rationSummaryText.text = $"오늘 배분 예정: 음식 {totalFeedFood}개 (남음: {gm.foodCount - totalFeedFood})  |  식수 {totalFeedWater}개 (남음: {gm.waterCount - totalFeedWater})";
            }
        }

        private void RefreshExpeditionPanel()
        {
            var gm = GameManager.Instance;
            if (gm == null || expeditionSurvivorsContainer == null) return;

            int childCount = expeditionSurvivorsContainer.childCount;
            Survivor preparedOne = null;

            for (int i = 0; i < gm.survivors.Count; i++)
            {
                var s = gm.survivors[i];
                if (s.isPreparedForExpedition) preparedOne = s;

                if (i < childCount)
                {
                    Transform rowTrans = expeditionSurvivorsContainer.GetChild(i);
                    var nameTxt = rowTrans.Find("NameText")?.GetComponent<TextMeshProUGUI>();
                    var prepBtn = rowTrans.Find("PrepButton")?.GetComponent<Button>();

                    if (nameTxt != null)
                    {
                        nameTxt.text = $"{s.name} : {s.GetSimpleStatusString()}";
                        if (customFont != null) nameTxt.font = customFont;
                    }

                    if (prepBtn != null)
                    {
                        prepBtn.interactable = s.CanExplore || s.isPreparedForExpedition;
                        var img = prepBtn.GetComponent<Image>();
                        if (img != null)
                        {
                            img.color = s.isPreparedForExpedition ? new Color(0.9f, 0.6f, 0.1f, 1f) : new Color(0.35f, 0.4f, 0.45f, 1f);
                        }
                        var txt = prepBtn.GetComponentInChildren<TextMeshProUGUI>();
                        if (txt != null)
                        {
                            txt.text = s.isPreparedForExpedition ? "탐사 대원 선택됨 [V]" : "탐사 대원으로 선택";
                            if (customFont != null) txt.font = customFont;
                        }
                    }
                }
            }

            if (expeditionSummaryText != null)
            {
                if (preparedOne != null)
                {
                    expeditionSummaryText.text = $"내일 탐사 출발 예정: <color=#F39C12><b>[{preparedOne.name}]</b></color>\n(내일 아침 캠프를 떠나 3~6일간 탐사에 들어갑니다)";
                }
                else
                {
                    expeditionSummaryText.text = "현재 탐사 예정자가 없습니다. (1명만 선택하여 보낼 수 있습니다)";
                }
            }
        }

        public void DisplayEvent(IslandEvent evt)
        {
            if (eventTitleText != null) eventTitleText.text = $"<b>{evt.title}</b>";
            if (eventDescText != null) eventDescText.text = evt.description;

            if (optionsContainer != null)
            {
                foreach (Transform child in optionsContainer) Destroy(child.gameObject);

                foreach (var opt in evt.options)
                {
                    CreateOptionButton(optionsContainer, opt);
                }
            }
        }

        private GameObject CreateOptionButton(Transform parent, EventOption opt)
        {
            GameObject btnObj = new GameObject("OptionBtn_" + opt.optionLabel, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(parent, false);

            var img = btnObj.GetComponent<Image>();
            bool isChosen = (GameManager.Instance.chosenOptionForTomorrow == opt);
            img.color = isChosen ? new Color(0.9f, 0.6f, 0.1f) : new Color(0.25f, 0.4f, 0.6f);

            var textObj = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObj.transform.SetParent(btnObj.transform, false);
            var rect = textObj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;

            var tmp = textObj.GetComponent<TextMeshProUGUI>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 18;
            tmp.color = Color.white;
            if (customFont != null)
            {
                tmp.font = customFont;
                tmp.fontSharedMaterial = customFont.material;
            }

            bool hasItem = true;
            if (opt.requiredItem.HasValue)
            {
                hasItem = GameManager.Instance.possessedItems.Contains(opt.requiredItem.Value);
            }

            tmp.text = opt.optionLabel + (hasItem ? "" : " (미보유)");

            var btn = btnObj.GetComponent<Button>();
            btn.interactable = hasItem;

            var cachedOpt = opt;
            btn.onClick.AddListener(() =>
            {
                GameManager.Instance.SelectEventOption(cachedOpt);
                UpdateOptionsVisuals();
            });

            return btnObj;
        }

        private void UpdateOptionsVisuals()
        {
            if (optionsContainer == null || GameManager.Instance.currentEvent == null) return;

            for (int i = 0; i < GameManager.Instance.currentEvent.options.Count && i < optionsContainer.childCount; i++)
            {
                var opt = GameManager.Instance.currentEvent.options[i];
                var child = optionsContainer.GetChild(i);
                var img = child.GetComponent<Image>();
                bool isSelected = (GameManager.Instance.chosenOptionForTomorrow == opt);
                if (img != null)
                {
                    img.color = isSelected ? new Color(0.9f, 0.6f, 0.1f) : new Color(0.25f, 0.4f, 0.6f);
                }
            }
        }

        private void OnNextDayClicked()
        {
            GameManager.Instance.EndDayAndNext();
            SwitchTab(0);
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnDayChanged -= RefreshAllUI;
                GameManager.Instance.OnStateUpdated -= RefreshAllUI;
                GameManager.Instance.OnEventStarted -= DisplayEvent;
            }
        }
    }
}

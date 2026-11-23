using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace IslandSurvival
{
    public class SurvivalSceneBuilder : MonoBehaviour
    {
        [ContextMenu("Build UI in Scene")]
        public void BuildUI()
        {
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                var canvasObj = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvas = canvasObj.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }

            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
            }

            var gmObj = GameObject.Find("GameManager");
            if (gmObj == null)
            {
                gmObj = new GameObject("GameManager", typeof(GameManager));
            }

            var fontAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Fonts/font SDF.asset");

            var existingRoot = canvas.transform.Find("SurvivalUIRoot");
            if (existingRoot != null)
            {
                DestroyImmediate(existingRoot.gameObject);
            }

            GameObject uiRoot = new GameObject("SurvivalUIRoot", typeof(RectTransform));
            uiRoot.transform.SetParent(canvas.transform, false);
            var uiRootRect = uiRoot.GetComponent<RectTransform>();
            uiRootRect.anchorMin = Vector2.zero;
            uiRootRect.anchorMax = Vector2.one;
            uiRootRect.sizeDelta = Vector2.zero;

            var uiMgr = uiRoot.AddComponent<SurvivalUIManager>();
            uiMgr.customFont = fontAsset;

            // 하단 토글 버튼
            var toggleBtnObj = CreateButton(uiRoot.transform, "ToggleJournalButton", "일지 열기/닫기 (Tab / J)", new Vector2(250, 45), fontAsset);
            var toggleRect = toggleBtnObj.GetComponent<RectTransform>();
            toggleRect.anchorMin = new Vector2(0.5f, 0.03f);
            toggleRect.anchorMax = new Vector2(0.5f, 0.03f);
            toggleRect.anchoredPosition = new Vector2(0, 25);
            uiMgr.toggleJournalButton = toggleBtnObj.GetComponent<Button>();

            // 메인 저널 창
            GameObject journalPanel = new GameObject("JournalWindow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            journalPanel.transform.SetParent(uiRoot.transform, false);
            SetRect(journalPanel, new Vector2(0.12f, 0.08f), new Vector2(0.88f, 0.95f));
            journalPanel.GetComponent<Image>().color = new Color(0.14f, 0.12f, 0.09f, 0.97f);
            uiMgr.journalWindow = journalPanel;

            // 상단 공통 헤더
            var dayObj = CreateText(journalPanel.transform, "DayHeaderText", "[ 1일차 ]", 30, TextAlignmentOptions.Center, fontAsset);
            SetRect(dayObj, new Vector2(0.05f, 0.91f), new Vector2(0.95f, 0.98f));
            uiMgr.dayHeaderText = dayObj.GetComponent<TextMeshProUGUI>();

            var resObj = CreateText(journalPanel.transform, "ResourceOverviewText", "보유 식량: 10개 | 보유 식수: 10개", 20, TextAlignmentOptions.Center, fontAsset);
            SetRect(resObj, new Vector2(0.05f, 0.85f), new Vector2(0.95f, 0.90f));
            uiMgr.resourceOverviewText = resObj.GetComponent<TextMeshProUGUI>();

            var invObj = CreateText(journalPanel.transform, "InventoryText", "보유 물자 목록", 17, TextAlignmentOptions.Center, fontAsset);
            SetRect(invObj, new Vector2(0.05f, 0.79f), new Vector2(0.95f, 0.84f));
            uiMgr.inventoryText = invObj.GetComponent<TextMeshProUGUI>();

            // 5개 탭 내비게이션 바
            GameObject navBar = new GameObject("NavigationBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            navBar.transform.SetParent(journalPanel.transform, false);
            SetRect(navBar, new Vector2(0.05f, 0.71f), new Vector2(0.95f, 0.78f));
            var hlg = navBar.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            uiMgr.tabReportButton = CreateButton(navBar.transform, "TabReportBtn", "1. 결과 보고", Vector2.zero, fontAsset).GetComponent<Button>();
            uiMgr.tabRationButton = CreateButton(navBar.transform, "TabRationBtn", "2. 식량 배분", Vector2.zero, fontAsset).GetComponent<Button>();
            uiMgr.tabStatusButton = CreateButton(navBar.transform, "TabStatusBtn", "3. 상태 확인", Vector2.zero, fontAsset).GetComponent<Button>();
            uiMgr.tabEventButton = CreateButton(navBar.transform, "TabEventBtn", "4. 이벤트 선택", Vector2.zero, fontAsset).GetComponent<Button>();
            uiMgr.tabExpeditionButton = CreateButton(navBar.transform, "TabExpeditionBtn", "5. 탐사 준비", Vector2.zero, fontAsset).GetComponent<Button>();

            // 내용 영역 컨테이너
            GameObject contentArea = new GameObject("ContentArea", typeof(RectTransform));
            contentArea.transform.SetParent(journalPanel.transform, false);
            SetRect(contentArea, new Vector2(0.05f, 0.12f), new Vector2(0.95f, 0.69f));

            // [탭 1: 결과 보고 패널]
            GameObject reportPanel = new GameObject("ReportPanel", typeof(RectTransform));
            reportPanel.transform.SetParent(contentArea.transform, false);
            SetRect(reportPanel, Vector2.zero, Vector2.one);
            uiMgr.reportPanel = reportPanel;

            var rptTitle = CreateText(reportPanel.transform, "Title", "<b>[ 어제 밤의 사건 및 아침 보고 ]</b>", 22, TextAlignmentOptions.TopLeft, fontAsset);
            SetRect(rptTitle, new Vector2(0.02f, 0.88f), new Vector2(0.98f, 0.98f));

            var rptContent = CreateText(reportPanel.transform, "ReportLogContent", "보고 내용", 20, TextAlignmentOptions.TopLeft, fontAsset);
            SetRect(rptContent, new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.85f));
            uiMgr.reportLogContentText = rptContent.GetComponent<TextMeshProUGUI>();

            // [탭 2: 식량 배분 패널]
            GameObject rationPanel = new GameObject("RationPanel", typeof(RectTransform));
            rationPanel.transform.SetParent(contentArea.transform, false);
            SetRect(rationPanel, Vector2.zero, Vector2.one);
            uiMgr.rationPanel = rationPanel;

            var ratTitle = CreateText(rationPanel.transform, "Title", "<b>[ 팀원 식량 및 식수 배분 ]</b>", 22, TextAlignmentOptions.TopLeft, fontAsset);
            SetRect(ratTitle, new Vector2(0.02f, 0.88f), new Vector2(0.98f, 0.98f));

            var ratSummary = CreateText(rationPanel.transform, "RationSummaryText", "오늘 배분 현황", 19, TextAlignmentOptions.TopLeft, fontAsset);
            SetRect(ratSummary, new Vector2(0.02f, 0.80f), new Vector2(0.98f, 0.87f));
            uiMgr.rationSummaryText = ratSummary.GetComponent<TextMeshProUGUI>();

            GameObject ratContainer = new GameObject("SurvivorsContainer", typeof(RectTransform), typeof(VerticalLayoutGroup));
            ratContainer.transform.SetParent(rationPanel.transform, false);
            SetRect(ratContainer, new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.78f));
            var vlg = ratContainer.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 10;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            uiMgr.rationSurvivorsContainer = ratContainer.transform;

            for (int i = 0; i < 4; i++)
            {
                CreateRationRow(ratContainer.transform, i, fontAsset);
            }

            // [탭 3: 상태 확인 패널]
            GameObject statusPanel = new GameObject("StatusPanel", typeof(RectTransform));
            statusPanel.transform.SetParent(contentArea.transform, false);
            SetRect(statusPanel, Vector2.zero, Vector2.one);
            uiMgr.statusPanel = statusPanel;

            var stTitle = CreateText(statusPanel.transform, "Title", "<b>[ 생존자 상태 확인 (탈수 / 허기 / 부상 여부) ]</b>", 22, TextAlignmentOptions.TopLeft, fontAsset);
            SetRect(stTitle, new Vector2(0.02f, 0.88f), new Vector2(0.98f, 0.98f));

            var stContent = CreateText(statusPanel.transform, "StatusListContent", "생존자 상태 목록", 20, TextAlignmentOptions.TopLeft, fontAsset);
            SetRect(stContent, new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.85f));
            uiMgr.statusListContentText = stContent.GetComponent<TextMeshProUGUI>();

            // [탭 4: 이벤트 선택 패널]
            GameObject eventPanel = new GameObject("EventPanel", typeof(RectTransform));
            eventPanel.transform.SetParent(contentArea.transform, false);
            SetRect(eventPanel, Vector2.zero, Vector2.one);
            uiMgr.eventPanel = eventPanel;

            var evTitle = CreateText(eventPanel.transform, "EventTitleText", "이벤트 제목", 24, TextAlignmentOptions.TopLeft, fontAsset);
            SetRect(evTitle, new Vector2(0.02f, 0.85f), new Vector2(0.98f, 0.98f));
            uiMgr.eventTitleText = evTitle.GetComponent<TextMeshProUGUI>();

            var evDesc = CreateText(eventPanel.transform, "EventDescText", "이벤트 설명", 20, TextAlignmentOptions.TopLeft, fontAsset);
            SetRect(evDesc, new Vector2(0.02f, 0.45f), new Vector2(0.98f, 0.83f));
            uiMgr.eventDescText = evDesc.GetComponent<TextMeshProUGUI>();

            var evSelStatus = CreateText(eventPanel.transform, "CurrentSelectionText", "현재 선택됨: [선택 안 함]", 19, TextAlignmentOptions.TopLeft, fontAsset);
            SetRect(evSelStatus, new Vector2(0.02f, 0.35f), new Vector2(0.98f, 0.43f));
            uiMgr.currentSelectionStatusText = evSelStatus.GetComponent<TextMeshProUGUI>();

            GameObject optContainer = new GameObject("OptionsContainer", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            optContainer.transform.SetParent(eventPanel.transform, false);
            SetRect(optContainer, new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.30f));
            var optHlg = optContainer.GetComponent<HorizontalLayoutGroup>();
            optHlg.spacing = 15;
            optHlg.childControlWidth = true;
            optHlg.childControlHeight = true;
            uiMgr.optionsContainer = optContainer.transform;

            // [탭 5: 탐사 준비 패널]
            GameObject expeditionPanel = new GameObject("ExpeditionPanel", typeof(RectTransform));
            expeditionPanel.transform.SetParent(contentArea.transform, false);
            SetRect(expeditionPanel, Vector2.zero, Vector2.one);
            uiMgr.expeditionPanel = expeditionPanel;

            var expTitle = CreateText(expeditionPanel.transform, "Title", "<b>[ 무인도 탐사 준비 ]</b>", 22, TextAlignmentOptions.TopLeft, fontAsset);
            SetRect(expTitle, new Vector2(0.02f, 0.88f), new Vector2(0.98f, 0.98f));

            var expSummary = CreateText(expeditionPanel.transform, "ExpeditionSummaryText", "탐사 현황 요약", 20, TextAlignmentOptions.TopLeft, fontAsset);
            SetRect(expSummary, new Vector2(0.02f, 0.72f), new Vector2(0.98f, 0.85f));
            uiMgr.expeditionSummaryText = expSummary.GetComponent<TextMeshProUGUI>();

            GameObject expContainer = new GameObject("ExpeditionSurvivorsContainer", typeof(RectTransform), typeof(VerticalLayoutGroup));
            expContainer.transform.SetParent(expeditionPanel.transform, false);
            SetRect(expContainer, new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.70f));
            var expVlg = expContainer.GetComponent<VerticalLayoutGroup>();
            expVlg.spacing = 10;
            expVlg.childControlWidth = true;
            expVlg.childControlHeight = false;
            uiMgr.expeditionSurvivorsContainer = expContainer.transform;

            for (int i = 0; i < 4; i++)
            {
                CreateExpeditionRow(expContainer.transform, i, fontAsset);
            }

            // 하단 고정: '다음 날로 넘어가기' 버튼
            var nextBtn = CreateButton(journalPanel.transform, "NextDayButton", "하루를 마치고 다음 날로 넘어가기 ▶", Vector2.zero, fontAsset);
            SetRect(nextBtn, new Vector2(0.2f, 0.02f), new Vector2(0.8f, 0.09f));
            nextBtn.GetComponent<Image>().color = new Color(0.75f, 0.2f, 0.2f, 1f);
            uiMgr.nextDayButton = nextBtn.GetComponent<Button>();

            Debug.Log("[SurvivalSceneBuilder] Complete UI build with clean headers!");
        }

        private void CreateRationRow(Transform parent, int index, TMP_FontAsset font)
        {
            GameObject rowObj = new GameObject("RationRow_" + index, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            rowObj.transform.SetParent(parent, false);
            var rect = rowObj.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(0, 50);

            var hlg = rowObj.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 15;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            var nameTxt = CreateText(rowObj.transform, "NameText", "생존자", 20, TextAlignmentOptions.MidlineLeft, font);
            nameTxt.GetComponent<LayoutElement>().preferredWidth = 250;

            var foodBtn = CreateButton(rowObj.transform, "FoodButton", "음식 배분하기", Vector2.zero, font);
            var waterBtn = CreateButton(rowObj.transform, "WaterButton", "식수 배분하기", Vector2.zero, font);

            int capturedIndex = index;
            foodBtn.GetComponent<Button>().onClick.AddListener(() =>
            {
                if (GameManager.Instance != null && capturedIndex < GameManager.Instance.survivors.Count)
                {
                    GameManager.Instance.ToggleFeedFood(GameManager.Instance.survivors[capturedIndex]);
                }
            });

            waterBtn.GetComponent<Button>().onClick.AddListener(() =>
            {
                if (GameManager.Instance != null && capturedIndex < GameManager.Instance.survivors.Count)
                {
                    GameManager.Instance.ToggleFeedWater(GameManager.Instance.survivors[capturedIndex]);
                }
            });
        }

        private void CreateExpeditionRow(Transform parent, int index, TMP_FontAsset font)
        {
            GameObject rowObj = new GameObject("ExpeditionRow_" + index, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            rowObj.transform.SetParent(parent, false);
            var rect = rowObj.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(0, 50);

            var hlg = rowObj.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 15;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            var nameTxt = CreateText(rowObj.transform, "NameText", "대원 이름", 20, TextAlignmentOptions.MidlineLeft, font);
            nameTxt.GetComponent<LayoutElement>().preferredWidth = 350;

            var prepBtn = CreateButton(rowObj.transform, "PrepButton", "탐사 대원으로 선택", Vector2.zero, font);

            int capturedIndex = index;
            prepBtn.GetComponent<Button>().onClick.AddListener(() =>
            {
                if (GameManager.Instance != null && capturedIndex < GameManager.Instance.survivors.Count)
                {
                    GameManager.Instance.TogglePrepareExpedition(GameManager.Instance.survivors[capturedIndex]);
                }
            });
        }

        private GameObject CreateButton(Transform parent, string name, string label, Vector2 size, TMP_FontAsset font)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
            btnObj.transform.SetParent(parent, false);

            if (size != Vector2.zero)
            {
                btnObj.GetComponent<RectTransform>().sizeDelta = size;
            }

            var img = btnObj.GetComponent<Image>();
            img.color = new Color(0.25f, 0.35f, 0.45f, 1f);

            var textObj = CreateText(btnObj.transform, "Text", label, 18, TextAlignmentOptions.Center, font);
            SetRect(textObj, Vector2.zero, Vector2.one);

            return btnObj;
        }

        private GameObject CreateText(Transform parent, string name, string content, float fontSize, TextAlignmentOptions alignment, TMP_FontAsset font)
        {
            GameObject textObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
            textObj.transform.SetParent(parent, false);

            var tmp = textObj.GetComponent<TextMeshProUGUI>();
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = Color.white;
            if (font != null)
            {
                tmp.font = font;
                tmp.fontSharedMaterial = font.material;
            }

            return textObj;
        }

        private void SetRect(GameObject obj, Vector2 anchorMin, Vector2 anchorMax)
        {
            var rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}

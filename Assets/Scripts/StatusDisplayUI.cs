using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class StatusDisplayUI : MonoBehaviour
{
    [Header("자동 갱신 설정")]
    [Tooltip("체크하면 매 프레임 StateManager의 최신 정보를 자동으로 반영합니다.")]
    public bool autoUpdateEveryFrame = true;

    [Header("캐릭터 이미지 (사망 시 어둡게 표시)")]
    public Image ethanImage;
    public Image oliverImage;
    public Image emmaImage;
    public Image elenaImage;

    [Header("캐릭터별 state 텍스트 (ethan/state 등)")]
    public TMP_Text ethanStateText;
    public TMP_Text oliverStateText;
    public TMP_Text emmaStateText;
    public TMP_Text elenaStateText;

    [Header("물자 개수 텍스트 (water, food)")]
    public TMP_Text waterText;
    public TMP_Text foodText;

    [Header("보급품 아이콘 표시 설정")]
    [Tooltip("표시할 전체 보급품 SupplyItemSO 데이터들을 등록하세요 (물/식량 제외 15종)")]
    public List<SupplyItemSO> allSupplyItems = new List<SupplyItemSO>();
    [Tooltip("아이콘이 순서대로 표시될 UI Image 슬롯들 (최대 15개)")]
    public List<Image> toolIconSlots = new List<Image>();

    [Header("보고서 텍스트 (Report)")]
    public TMP_Text reportText;

    void OnEnable()
    {
        RefreshUI();
    }

    void Update()
    {
        if (autoUpdateEveryFrame)
        {
            RefreshUI();
        }
    }

    public void RefreshUI()
    {
        StateManager sm = StateManager.Instance;
        if (sm == null) return;

        // 1. 캐릭터 4명 상태 및 이미지 갱신
        UpdateCharacter("ethan", ethanImage, ethanStateText, sm);
        UpdateCharacter("oliver", oliverImage, oliverStateText, sm);
        UpdateCharacter("emma", emmaImage, emmaStateText, sm);
        UpdateCharacter("elena", elenaImage, elenaStateText, sm);

        // 2. 물 / 식량 개수 갱신
        if (waterText != null) waterText.text = sm.GetWater().ToString();
        if (foodText != null)  foodText.text = sm.GetFood().ToString();

        // 3. 보유 중인 보급품(supplies) 아이콘 이미지 갱신
        UpdateToolIcons(sm);

        // 4. 보고서 갱신
        if (reportText != null && ReportManager.Instance != null)
        {
            reportText.text = ReportManager.Instance.GetReport();
        }
    }

    private void UpdateToolIcons(StateManager sm)
    {
        if (toolIconSlots == null || allSupplyItems == null) return;

        int count = Mathf.Min(allSupplyItems.Count, toolIconSlots.Count);

        for (int i = 0; i < count; i++)
        {
            SupplyItemSO item = allSupplyItems[i];
            Image slot = toolIconSlots[i];
            if (slot == null) continue;

            bool hasItem = item != null &&
                           !string.IsNullOrWhiteSpace(item.itemKey) &&
                           sm.HasSupply(item.itemKey.Trim());

            if (hasItem)
            {
                slot.gameObject.SetActive(true);
                slot.sprite = item.icon;
            }
            else
            {
                slot.gameObject.SetActive(false);
            }
        }
    }

    private void UpdateCharacter(string charName, Image charImg, TMP_Text stateTxt, StateManager sm)
    {
        if (sm.IsDead(charName))
        {
            if (charImg != null) charImg.color = new Color(0.3f, 0.3f, 0.3f, 0.6f);
            if (stateTxt != null) stateTxt.text = "DEAD";
            return;
        }

        if (charImg != null) charImg.color = Color.white;

        List<state> states = sm.ReturnState(charName);
        if (stateTxt != null)
        {
            if (states.Count == 0)
            {
                stateTxt.text = "Normal";
            }
            else
            {
                List<string> stateLines = new List<string>();
                foreach (state s in states)
                {
                    stateLines.Add($"{s.stat}");
                }
                stateTxt.text = string.Join("\n", stateLines);
            }
        }
    }
}
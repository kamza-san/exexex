using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro; // 구버전 Legacy UI를 쓰신다면 이 줄을 지우고 아래 TMP_Text를 Text로 변경하세요.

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

    [Header("물자 텍스트 (water, food, tools)")]
    public TMP_Text waterText;
    public TMP_Text foodText;
    public TMP_Text toolsText;
    [Header("보고서 텍스트 (Report)")]
    public TMP_Text reportText;

    // StateManager에 정의된 물자 키 목록
    private readonly string[] supplyKeys = { "k", "h", "t", "c", "u", "a", "s", "r", "d", "m", "f", "g", "p", "l", "b" };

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

    // 버튼(NextDay 등)의 OnClick에 직접 연결해서 호출할 수도 있습니다.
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

        // 3. 보유 중인 도구(supplies) 목록 갱신
        if (toolsText != null)
        {
            List<string> ownedTools = new List<string>();
            foreach (string key in supplyKeys)
            {
                if (sm.HasSupply(key))
                {
                    ownedTools.Add(key);
                }
            }
            toolsText.text = ownedTools.Count > 0 ? string.Join(", ", ownedTools) : "None";
        }
        if (reportText != null && ReportManager.Instance != null)
        {
            reportText.text = ReportManager.Instance.GetReport();
        }
    }

    private void UpdateCharacter(string charName, Image charImg, TMP_Text stateTxt, StateManager sm)
    {
        // 사망 체크
        if (sm.IsDead(charName))
        {
            if (charImg != null) charImg.color = new Color(0.3f, 0.3f, 0.3f, 0.6f);
            if (stateTxt != null) stateTxt.text = "DEAD";
            return;
        }

        // 생존 시 이미지 색상 복구
        if (charImg != null) charImg.color = Color.white;

        // 상태 목록 및 남은 일수 표시 (예: Thirsty(2))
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
                    stateLines.Add($"{s.stat}({s.timeleft})");
                }
                stateTxt.text = string.Join("\n", stateLines);
            }
        }
    }
}
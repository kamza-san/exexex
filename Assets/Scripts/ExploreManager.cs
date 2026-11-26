using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ExploreManager : MonoBehaviour
{
    public static ExploreManager Instance { get; private set; }

    [Header("Explore 패널 UI 연결")]
    public Toggle exToggle;               // Explore/Ex (노란색 토글 버튼)
    public GameObject exploringTextObj;   // Explore/Text (TMP) (1) - "탐색중"
    public GameObject lackSupplyTextObj;  // Explore/Text (TMP) (2) - "물,식량부족"

    [Header("탐색 보상 설정")]
    [Tooltip("탐색으로 얻을 수 있는 전체 도구 SO 목록 (15종 연결)")]
    public List<SupplyItemSO> allSupplyItems = new List<SupplyItemSO>();

    private bool isExploring = false;
    private int remainingDays = 0;
    private int totalExploreDays = 0; // 보상 비례 계산용 총 탐색 일수 (2~6일)

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Update()
    {
        RefreshExploreUI();
    }

    /// <summary>
    /// 현재 탐색 여부 및 물/식량 보유량에 따라 토글과 경고 텍스트 실시간 갱신
    /// </summary>
    public void RefreshExploreUI()
    {
        var sm = StateManager.Instance;
        if (sm == null) return;

        if (isExploring)
        {
            // 1. 이미 탐색 중일 때
            if (exploringTextObj != null) exploringTextObj.SetActive(true);
            if (lackSupplyTextObj != null) lackSupplyTextObj.SetActive(false);

            if (exToggle != null)
            {
                exToggle.isOn = false;
                exToggle.interactable = false;
            }
        }
        else
        {
            // 2. 탐색 대기 중일 때 (물 1개, 식량 1개 이상 필요)
            if (exploringTextObj != null) exploringTextObj.SetActive(false);

            bool hasEnoughSupplies = (sm.GetWater() >= 1 && sm.GetFood() >= 1);

            if (lackSupplyTextObj != null)
                lackSupplyTextObj.SetActive(!hasEnoughSupplies);

            if (exToggle != null)
            {
                exToggle.interactable = hasEnoughSupplies;
                if (!hasEnoughSupplies && exToggle.isOn)
                {
                    exToggle.isOn = false;
                }
            }
        }
    }

    /// <summary>
    /// 하루가 지날 때 호출 (GameManager.NextDay에서 실행)
    /// </summary>
    public void ProcessDailyExplore()
    {
        var sm = StateManager.Instance;
        if (sm == null) return;

        // 1. 현재 탐색 중이라면 남은 일수 차감 및 귀환 판정
        if (isExploring)
        {
            remainingDays--;

            if (remainingDays <= 0)
            {
                CompleteExplore(sm);
            }
            return;
        }

        // 2. 탐색 중이 아니고, 플레이어가 Ex 토글을 체크해두었을 때 새로 탐색 출발
        if (exToggle != null && exToggle.isOn)
        {
            if (sm.GetWater() >= 1 && sm.GetFood() >= 1)
            {
                sm.ChangeWater(-1);
                sm.ChangeFood(-1);

                totalExploreDays = Random.Range(2, 7); // 2 ~ 6일 랜덤
                remainingDays = totalExploreDays;
                isExploring = true;

                exToggle.isOn = false;

                if (ReportManager.Instance != null)
                {
                    ReportManager.Instance.AddReport("탐색을 보냈습니다.\n[식수 -1, 식량 -1]");
                }
            }
        }
    }

    /// <summary>
    /// 탐색 완료 및 일수(2~6일) 비례 보상 지급
    /// </summary>
    private void CompleteExplore(StateManager sm)
    {
        isExploring = false;
        List<string> rewardLogs = new List<string>();

        // 1. 식수 & 식량 보상 (탐색 일수 + 랜덤(-1, 0, 1, 2))
        // Random.Range(-1, 3)은 -1, 0, 1, 2 중 하나를 반환
        int waterGain = Mathf.Max(1, totalExploreDays + Random.Range(-1, 3));
        int foodGain = Mathf.Max(1, totalExploreDays + Random.Range(-1, 3));

        sm.ChangeWater(waterGain);
        rewardLogs.Add($"식수 +{waterGain}");

        sm.ChangeFood(foodGain);
        rewardLogs.Add($"식량 +{foodGain}");

        // 2. 미보유 도구(Item) 보상 (기존보다 +1개씩 상향: 2~3일 1~2개, 4~6일 2~3개)
        List<SupplyItemSO> unownedItems = new List<SupplyItemSO>();
        foreach (var item in allSupplyItems)
        {
            if (item != null && !string.IsNullOrWhiteSpace(item.itemKey))
            {
                if (!sm.HasSupply(item.itemKey.Trim()))
                    unownedItems.Add(item);
            }
        }

        if (unownedItems.Count > 0)
        {
            // 2~3일: 1~2개 확정 획득 / 4~6일: 2~3개 확정 획득
            int itemDropCount = (totalExploreDays >= 4)
                ? Random.Range(2, 4)
                : Random.Range(1, 3);

            itemDropCount = Mathf.Min(itemDropCount, unownedItems.Count);

            for (int i = 0; i < itemDropCount; i++)
            {
                int randIdx = Random.Range(0, unownedItems.Count);
                SupplyItemSO picked = unownedItems[randIdx];
                unownedItems.RemoveAt(randIdx);

                string key = picked.itemKey.Trim();
                sm.SetSupply(key, true);

                string displayName = !string.IsNullOrWhiteSpace(picked.itemName) ? picked.itemName : key;
                rewardLogs.Add($"{displayName} 획득");
            }
        }

        if (ReportManager.Instance != null)
        {
            ReportManager.Instance.AddReport($"{totalExploreDays}일간의 탐색을 마치고 물자를 확보했습니다!");
            if (rewardLogs.Count > 0)
            {
                ReportManager.Instance.AddReport($"[{string.Join(", ", rewardLogs)}]");
            }
        }

        totalExploreDays = 0;
        remainingDays = 0;
    }

    public void ResetExplore()
    {
        isExploring = false;
        remainingDays = 0;
        totalExploreDays = 0;
        if (exToggle != null) exToggle.isOn = false;
    }
}
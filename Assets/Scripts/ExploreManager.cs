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
    private bool isExploreSuccess = true; // 출발 시 미리 결정되는 성공/실패 여부
    private int remainingDays = 0;
    private int totalExploreDays = 0;     // 성공/실패 무관하게 2~6일

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Update()
    {
        RefreshExploreUI();
    }

    public void RefreshExploreUI()
    {
        var sm = StateManager.Instance;
        if (sm == null) return;

        if (isExploring)
        {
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
                if (isExploreSuccess)
                {
                    CompleteExplore(sm);
                }
                else
                {
                    FailExplore(sm);
                }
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

                // 출발 시점에 일차별 확률로 성공/실패 결정
                int currentDay = (GameManager.Instance != null) ? GameManager.Instance.currentDay : 1;
                float successChance = GetExploreSuccessChance(currentDay);
                isExploreSuccess = (Random.value < successChance);

                // 성공/실패 동일하게 2 ~ 6일 소요
                totalExploreDays = Random.Range(2, 7);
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
    /// 일차별 탐색 성공 확률 반환 (13일 이하 100%, 25일 이상 50%, 나머지 75%)
    /// </summary>
    private float GetExploreSuccessChance(int currentDay)
    {
        if (currentDay <= 13) return 1.0f;
        if (currentDay >= 25) return 0.5f;
        return 0.75f;
    }

    /// <summary>
    /// 탐색 성공 완료 및 일수(2~6일) 비례 보상 지급
    /// </summary>
    private void CompleteExplore(StateManager sm)
    {
        isExploring = false;
        List<string> rewardLogs = new List<string>();

        int waterGain = Mathf.Max(1, totalExploreDays + Random.Range(-1, 3));
        int foodGain = Mathf.Max(1, totalExploreDays + Random.Range(-1, 3));

        sm.ChangeWater(waterGain);
        rewardLogs.Add($"식수 +{waterGain}");

        sm.ChangeFood(foodGain);
        rewardLogs.Add($"식량 +{foodGain}");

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
        EndingController.Instance?.OnExploreProgressed();
    }

    /// <summary>
    /// 2~6일 뒤 탐색 실패 복귀 처리 (4~6일 실패 시 식수 +1 or 식량 +1 지급)
    /// </summary>
    private void FailExplore(StateManager sm)
    {
        isExploring = false;

        if (totalExploreDays >= 4)
        {
            bool giveWater = (Random.value < 0.5f);
            string rewardLog;

            if (giveWater)
            {
                sm.ChangeWater(1);
                rewardLog = "식수 +1";
            }
            else
            {
                sm.ChangeFood(1);
                rewardLog = "식량 +1";
            }

            if (ReportManager.Instance != null)
            {
                ReportManager.Instance.AddReport($"{totalExploreDays}일간의 탐색에 실패했지만, 돌아오는 길에 약간의 물자를 주웠습니다.\n[{rewardLog}]");
            }
        }
        else
        {
            if (ReportManager.Instance != null)
            {
                ReportManager.Instance.AddReport($"{totalExploreDays}일간의 탐색에 실패해 빈손으로 돌아왔습니다.");
            }
        }

        totalExploreDays = 0;
        remainingDays = 0;
    }

    public void ResetExplore()
    {
        isExploring = false;
        isExploreSuccess = true;
        remainingDays = 0;
        totalExploreDays = 0;
        if (exToggle != null) exToggle.isOn = false;
    }
}
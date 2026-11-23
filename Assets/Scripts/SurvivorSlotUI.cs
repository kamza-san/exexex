using UnityEngine;
using UnityEngine.UI;

public class SurvivorSlotUI : MonoBehaviour
{
    [SerializeField] private string survivorName;
    [SerializeField] private Toggle foodToggle;
    [SerializeField] private Toggle waterToggle;
    [SerializeField] private Image characterImage;
    [SerializeField] private Image removeOverlayImage;

    private GameManager gameManager;

    public void Initialize(GameManager gm)
    {
        gameManager = gm;

        if (foodToggle != null)
        {
            foodToggle.onValueChanged.RemoveAllListeners();
            foodToggle.onValueChanged.AddListener(OnFoodToggleChanged);
        }

        if (waterToggle != null)
        {
            waterToggle.onValueChanged.RemoveAllListeners();
            waterToggle.onValueChanged.AddListener(OnWaterToggleChanged);
        }

        Refresh();
    }

    private void OnFoodToggleChanged(bool isOn)
    {
        var survivor = StateManager.Instance.GetSurvivor(survivorName);
        if (survivor == null || !survivor.IsAlive)
        {
            if (foodToggle != null) foodToggle.isOn = false;
            return;
        }

        if (isOn)
        {
            if (gameManager != null && !gameManager.CanAllocateFood())
            {
                // 보유 식량 초과 시 선택 취소
                foodToggle.isOn = false;
                return;
            }
            survivor.willFeedFood = true;
        }
        else
        {
            survivor.willFeedFood = false;
        }

        if (gameManager != null) gameManager.UpdateStateUI();
    }

    private void OnWaterToggleChanged(bool isOn)
    {
        var survivor = StateManager.Instance.GetSurvivor(survivorName);
        if (survivor == null || !survivor.IsAlive)
        {
            if (waterToggle != null) waterToggle.isOn = false;
            return;
        }

        if (isOn)
        {
            if (gameManager != null && !gameManager.CanAllocateWater())
            {
                // 보유 식수 초과 시 선택 취소
                waterToggle.isOn = false;
                return;
            }
            survivor.willFeedWater = true;
        }
        else
        {
            survivor.willFeedWater = false;
        }

        if (gameManager != null) gameManager.UpdateStateUI();
    }

    public void Refresh()
    {
        if (StateManager.Instance == null) return;
        var survivor = StateManager.Instance.GetSurvivor(survivorName);
        if (survivor == null) return;

        bool alive = survivor.IsAlive;

        // 사망 시 Remove 오버레이 활성화 및 토글 비활성화
        if (removeOverlayImage != null)
        {
            removeOverlayImage.gameObject.SetActive(!alive);
        }

        if (foodToggle != null)
        {
            foodToggle.interactable = alive;
            if (!alive) foodToggle.isOn = false;
            else foodToggle.SetIsOnWithoutNotify(survivor.willFeedFood);
        }

        if (waterToggle != null)
        {
            waterToggle.interactable = alive;
            if (!alive) waterToggle.isOn = false;
            else waterToggle.SetIsOnWithoutNotify(survivor.willFeedWater);
        }
    }
}

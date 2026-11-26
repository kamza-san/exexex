using UnityEngine;

[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class ScavengePickup : MonoBehaviour
{
    [Header("획득할 아이템 (SupplyItemSO)")]
    public SupplyItemSO itemData;
    public int amount = 1;

    private SpriteRenderer spriteRenderer;
    private bool isCollected = false;

    void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        spriteRenderer = GetComponent<SpriteRenderer>();
        ApplyItemVisual();
    }

    void OnValidate()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        ApplyItemVisual();
    }

    private void ApplyItemVisual()
    {
        if (spriteRenderer != null && itemData != null && itemData.icon != null)
        {
            spriteRenderer.sprite = itemData.icon;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isCollected) return;

        if (other.GetComponentInParent<PlayerScavengeMover>() != null || other.CompareTag("Player"))
        {
            Collect();
        }
    }

    private void Collect()
    {
        if (itemData == null)
        {
            return;
        }

        if (StateManager.Instance == null)
        {
            return;
        }

        isCollected = true;
        string key = itemData.itemKey.Trim().ToLower();

        if (key == "w")
        {
            StateManager.Instance.ChangeWater(amount);
            Debug.Log($"[획득] {itemData.itemName} +{amount} (현재 물: {StateManager.Instance.GetWater()})");
        }
        else if (key == "e")
        {
            StateManager.Instance.ChangeFood(amount);
            Debug.Log($"[획득] {itemData.itemName} +{amount} (현재 식량: {StateManager.Instance.GetFood()})");
        }
        else
        {
            StateManager.Instance.SetSupply(itemData.itemKey, true);
            Debug.Log($"[보급품 획득] {itemData.itemName} (키: {itemData.itemKey})");
        }

        Destroy(gameObject);
    }
}
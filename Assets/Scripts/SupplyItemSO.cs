using UnityEngine;

[CreateAssetMenu(fileName = "NewItem", menuName = "Survival/Supply Item")]
public class SupplyItemSO : ScriptableObject
{
    [Header("StateManager의 supplies 딕셔너리 키 (예: k, a, r)")]
    public string itemKey;

    [Header("UI 표시용 이름 및 아이콘")]
    public string itemName;
    public Sprite icon;
}
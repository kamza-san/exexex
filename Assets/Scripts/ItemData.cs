using System;
using UnityEngine;

public enum ItemType
{
    // Stackable
    Food,
    Water,

    // Non-stackable
    SwissArmyKnife,   // 맥가이버칼
    Harmonica,        // 하모니카
    Tube,             // 튜브
    Chessboard,       // 체스판
    Umbrella,         // 우산
    FirstAidKit,      // 구급상자
    SurvivalComic,    // 무인도에서 살아남기(만화)
    RubberDuck,       // 고무 오리
    DuctTape,         // 덕트테이프
    Megaphone,        // 확성기
    Flashlight,       // 손전등
    Gloves,           // 장갑
    FryingPan,        // 후라이팬
    MagnifyingGlass,  // 돋보기
    BackScratcher     // 효자손
}

public enum CharacterHealthCondition
{
    Healthy,   // 정상
    Injured,   // 부상 (2~3일 후 회복)
    Critical,  // 중상 (부상 중 재부상, 1~3일 후 부상 또는 사망)
    Dead       // 사망
}

[CreateAssetMenu(fileName = "NewItemData", menuName = "IslandSurvival/ItemData")]
public class ItemData : ScriptableObject
{
    public ItemType itemType;
    public string itemName;
    public Sprite itemIcon;
    public bool isStackable;
    [TextArea] public string description;
}

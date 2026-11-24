using System;
using UnityEngine;
using TMPro; // 구버전 UI(Legacy)를 쓰셨다면 이 줄을 지우고 아래 TMP_ 접두사를 모두 제거하세요.

public class CheatKeyController : MonoBehaviour
{
    [Header("1. AddState 입력 요소")]
    public TMP_Dropdown addStateNameDropdown;   // Hierarchy: AddState(name)
    public TMP_Dropdown addStateTypeDropdown;   // Hierarchy: AddState(state)

    [Header("2. RemoveState 입력 요소")]
    public TMP_Dropdown removeStateNameDropdown; // Hierarchy: RemoveState(name)
    public TMP_Dropdown removeStateTypeDropdown; // Hierarchy: RemoveState(state)

    [Header("3. SetDead 입력 요소")]
    public TMP_Dropdown setDeadNameDropdown;    // Hierarchy: SetDead(name)
    public TMP_Dropdown setDeadBoolDropdown;    // Hierarchy: SetDead(bool)

    [Header("4. ChangeWater / ChangeFood 입력 요소")]
    public TMP_InputField changeWaterInput;     // Hierarchy: ChangeWater(int)
    public TMP_InputField changeFoodInput;      // Hierarchy: ChangeFood(int)

    [Header("5. SetSupply 입력 요소")]
    public TMP_InputField setSupplyKeyInput;    // Hierarchy: SetSupply(string)
    public TMP_Dropdown setSupplyBoolDropdown;  // Hierarchy: SetSupply(bool)

    // =========================================================
    // 아래 public 함수들을 각 버튼의 OnClick() 이벤트에 연결하세요.
    // =========================================================

    // 1. AddState 버튼에 연결
    public void OnClickAddState()
    {
        string charName = addStateNameDropdown.options[addStateNameDropdown.value].text;
        string stateText = addStateTypeDropdown.options[addStateTypeDropdown.value].text;

        // 드롭다운의 텍스트("Thirsty", "Hunger" 등)를 st 열거형으로 변환
        if (Enum.TryParse(stateText, true, out st targetStat))
        {
            StateManager.Instance.AddState(charName, targetStat);
            Debug.Log($"[치트] {charName}에게 {targetStat} 상태 추가");
        }
        else
        {
            Debug.LogWarning($"[치트 오류] 잘못된 상태 이름입니다: {stateText}");
        }
    }

    // 2. RemoveState 버튼에 연결
    public void OnClickRemoveState()
    {
        string charName = removeStateNameDropdown.options[removeStateNameDropdown.value].text;
        string stateText = removeStateTypeDropdown.options[removeStateTypeDropdown.value].text;

        if (Enum.TryParse(stateText, true, out st targetStat))
        {
            StateManager.Instance.RemoveState(charName, targetStat);
            Debug.Log($"[치트] {charName}의 {targetStat} 상태 제거");
        }
        else
        {
            Debug.LogWarning($"[치트 오류] 잘못된 상태 이름입니다: {stateText}");
        }
    }

    // 3. SetDead 버튼에 연결
    public void OnClickSetDead()
    {
        string charName = setDeadNameDropdown.options[setDeadNameDropdown.value].text;
        string boolText = setDeadBoolDropdown.options[setDeadBoolDropdown.value].text;

        if (bool.TryParse(boolText, out bool isDead))
        {
            StateManager.Instance.SetDead(charName, isDead);
            Debug.Log($"[치트] {charName} 사망 상태 설정: {isDead}");
        }
    }

    // 4. ChangeWater 버튼에 연결
    public void OnClickChangeWater()
    {
        if (int.TryParse(changeWaterInput.text, out int amount))
        {
            StateManager.Instance.ChangeWater(amount);
            Debug.Log($"[치트] 물 {amount} 변경 (현재: {StateManager.Instance.GetWater()})");
        }
        else
        {
            Debug.LogWarning("[치트 오류] 물 증감량에 숫자를 입력하세요.");
        }
    }

    // 5. ChangeFood 버튼에 연결
    public void OnClickChangeFood()
    {
        if (int.TryParse(changeFoodInput.text, out int amount))
        {
            StateManager.Instance.ChangeFood(amount);
            Debug.Log($"[치트] 식량 {amount} 변경 (현재: {StateManager.Instance.GetFood()})");
        }
        else
        {
            Debug.LogWarning("[치트 오류] 식량 증감량에 숫자를 입력하세요.");
        }
    }

    // 6. SetSupply 버튼에 연결
    public void OnClickSetSupply()
    {
        string itemKey = setSupplyKeyInput.text.Trim();
        string boolText = setSupplyBoolDropdown.options[setSupplyBoolDropdown.value].text;

        if (!string.IsNullOrEmpty(itemKey) && bool.TryParse(boolText, out bool isOwned))
        {
            StateManager.Instance.SetSupply(itemKey, isOwned);
            Debug.Log($"[치트] 물자 '{itemKey}' 보유 상태 설정: {isOwned}");
        }
    }
}
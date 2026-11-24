using UnityEngine;
using UnityEngine.InputSystem;

public class GameManager : MonoBehaviour
{
    [SerializeField] private GameObject Report;
    [SerializeField] private GameObject Divide;
    [SerializeField] private GameObject Explore;
    [SerializeField] private GameObject Event;
    [SerializeField] private GameObject ch;
    [SerializeField] private GameObject book;

    void Awake()
    {
        // 씬 내에 StateManager가 없으면 자동으로 추가하여 싱글톤 인스턴스 보장
        if (StateManager.Instance == null)
        {
            if (FindAnyObjectByType<StateManager>() == null)
            {
                gameObject.AddComponent<StateManager>();
            }
        }
    }

    public void OnReport()
    {
        Report.SetActive(true);
        Divide.SetActive(false);
        Explore.SetActive(false);
        Event.SetActive(false);
    }
    public void OnDivide()
    {
        Report.SetActive(false);
        Divide.SetActive(true);
        Explore.SetActive(false);
        Event.SetActive(false);
    }
    public void OnExplore()
    {
        Report.SetActive(false);
        Divide.SetActive(false);
        Explore.SetActive(true);
        Event.SetActive(false);
    }
    public void OnEvent()
    {
        Report.SetActive(false);
        Divide.SetActive(false);
        Explore.SetActive(false);
        Event.SetActive(true);
    }
    void Update()
    {
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            ch.SetActive(!ch.activeSelf);
        }
    }

    public void OpenBook()
    {
        book.SetActive(!book.activeSelf);
    }
}

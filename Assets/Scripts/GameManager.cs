using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("UI 패널 연결")]
    [SerializeField] private GameObject Report;
    [SerializeField] private GameObject Divide;
    [SerializeField] private GameObject Explore;
    [SerializeField] private GameObject Event;
    [SerializeField] private GameObject ch;
    [SerializeField] private GameObject book;

    [Header("날짜 설정")]
    public int currentDay = 1;
    public TMP_Text dayText;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (StateManager.Instance == null)
        {
            if (FindAnyObjectByType<StateManager>() == null)
            {
                gameObject.AddComponent<StateManager>();
            }
        }
    }

    void Start()
    {
        currentDay = 1;
        UpdateDayUI();

        if (ReportManager.Instance != null)
            ReportManager.Instance.ClearReport();

        if (DivideManager.Instance != null)
            DivideManager.Instance.ResetAllCounters();

        if (EventManager.Instance != null)
        {
            EventManager.Instance.ResetEventSystem();
            EventManager.Instance.PrepareNextDayEvent(currentDay);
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

        if (DivideManager.Instance != null)
            DivideManager.Instance.RefreshToggleInteractable();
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
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            if (ch != null) ch.SetActive(!ch.activeSelf);
        }
    }

    public void OpenBook()
    {
        if (book != null) book.SetActive(!book.activeSelf);
    }

    public void NextDay()
    {
        // (1) 어제 보고서 초기화
        if (ReportManager.Instance != null)
            ReportManager.Instance.ClearReport();

        // (2) 어제 이벤트 결과 확정
        if (EventManager.Instance != null)
            EventManager.Instance.ResolveCurrentEvent(currentDay);

        // (3) 오늘 물자 분배 적용 (먹은 사람은 즉시 회복, 안 먹은 사람은 +1일 여유로 신규 상태 발동)
        if (DivideManager.Instance != null)
            DivideManager.Instance.ApplyDivide();

        // (4) 기존 상태 이상 일수 1일 차감 및 사망 판정
        if (StateManager.Instance != null)
            StateManager.Instance.NextDay();

        // (5) 날짜 1일 증가 및 UI 갱신
        currentDay++;
        UpdateDayUI();

        // (6) 오늘의 이벤트 큐에서 이벤트 꺼내어 화면에 표시
        if (EventManager.Instance != null)
            EventManager.Instance.PrepareNextDayEvent(currentDay);

        book.SetActive(false);
    }

    private void UpdateDayUI()
    {
        if (dayText != null)
        {
            dayText.text = $"Day {currentDay}";
        }
    }
}
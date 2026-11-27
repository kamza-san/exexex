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

        if (ExploreManager.Instance != null)
            ExploreManager.Instance.ResetExplore();

        if (EventManager.Instance != null)
        {
            EventManager.Instance.ResetEventSystem();

            // [추가] 이벤트 시스템 리셋 직후 루트 A(7~10일차) 예약
            if (EndingController.Instance != null)
                EndingController.Instance.ScheduleTimedEvent();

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
        if (Keyboard.current != null && Keyboard.current.equalsKey.wasPressedThisFrame)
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
        if (SceneFadeManager.Instance != null)
        {
            SceneFadeManager.Instance.PlayNextDayTransition(ExecuteNextDayLogic);
        }
        else
        {
            ExecuteNextDayLogic();
        }
    }

    private void ExecuteNextDayLogic()
    {
        // (1) 어제 보고서 초기화
        if (ReportManager.Instance != null)
            ReportManager.Instance.ClearReport();

        // (2) 어제 이벤트 결과 확정 (엔딩 발동 시 즉시 씬 전환 후 중단)
        if (EventManager.Instance != null)
        {
            if (EventManager.Instance.ResolveCurrentEvent(currentDay))
                return;
        }

        // (3) 탐색 출발 및 귀환 처리
        if (ExploreManager.Instance != null)
            ExploreManager.Instance.ProcessDailyExplore();

        // (4) 오늘 물자 분배 적용
        if (DivideManager.Instance != null)
            DivideManager.Instance.ApplyDivide();

        // (5) 기존 상태 이상 일수 1일 차감 및 사망 판정
        if (StateManager.Instance != null)
        {
            StateManager.Instance.NextDay();

            // 전원 사망 시 다음 날 화면을 열지 않고 즉시 Gameover 씬으로 전환
            if (StateManager.Instance.IsAllDead())
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("Gameover");
                return;
            }
        }

        // 모든 물자 + (식수+식량 >= 20) 조건 달성 시 루트 C 이벤트 반입
        if (EndingController.Instance != null)
            EndingController.Instance.CheckHoardCondition();

        // (6) 날짜 1일 증가 및 UI 갱신
        currentDay++;
        UpdateDayUI();

        // (7) 오늘의 이벤트 큐에서 이벤트 꺼내어 화면에 표시
        if (EventManager.Instance != null)
            EventManager.Instance.PrepareNextDayEvent(currentDay);

        book.SetActive(false);
        OnReport();
    }

    private void UpdateDayUI()
    {
        if (dayText != null)
        {
            dayText.text = $"Day {currentDay}";
        }
    }
}
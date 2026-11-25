using System.Collections.Generic;
using UnityEngine;

public class ReportManager : MonoBehaviour
{
    public static ReportManager Instance { get; private set; }

    private List<string> reportLogs = new List<string>();

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    // 1. 다음 날로 넘어갈 때 기존 보고서 초기화
    public void ClearReport()
    {
        reportLogs.Clear();
    }

    // 2. 다른 객체(탐험, 이벤트, 상태 등)에서 결과 문장 추가
    public void AddReport(string logText)
    {
        if (!string.IsNullOrWhiteSpace(logText))
        {
            reportLogs.Add(logText);
        }
    }

    // 3. 누적된 보고서 전체를 줄바꿈으로 합쳐서 반환 (StatusDisplayUI에서 사용)
    public string GetReport()
    {
        if (reportLogs.Count == 0)
        {
            return "아무일도 없다";
        }

        return string.Join("\n\n", reportLogs); // 문단 구분을 위해 줄바꿈 2번 적용 (1번 원하면 "\n")
    }
}
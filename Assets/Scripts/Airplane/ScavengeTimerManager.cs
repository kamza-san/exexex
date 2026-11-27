using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class ScavengeTimerManager : MonoBehaviour
{
    [Header("타이머 설정")]
    public float scavengeDuration = 30f;
    public TMP_Text timerText;

    [Header("이동할 무인도 메인 씬 이름")]
    public string islandSceneName = "MainIsland";

    [Header("플레이어 참조 (시간 종료 시 이동 정지용)")]
    public PlayerScavengeMover playerMover;

    private float remainingTime;
    private bool isFinished = false;

    void Start()
    {
        Time.timeScale = 1f;
        remainingTime = scavengeDuration;
        UpdateTimerUI();
    }

    void Update()
    {
        if (isFinished) return;

        remainingTime -= Time.deltaTime;

        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            UpdateTimerUI();
            FinishScavengePhase();
            return;
        }

        UpdateTimerUI();
    }

    private void UpdateTimerUI()
    {
        if (timerText == null) return;

        int seconds = Mathf.CeilToInt(remainingTime);
        timerText.text = $"{seconds}s";

        // 10초 이하일 때 빨간색 강조 (선택)
        if (remainingTime <= 10f)
            timerText.color = Color.red;
    }

    private void FinishScavengePhase()
    {
        isFinished = true;

        // 1. 플레이어 이동 즉시 정지 (암전 중 추가 이동 방지)
        if (playerMover != null)
        {
            playerMover.StopImmediately();
            playerMover.enabled = false;
        }

        Debug.Log($"[파밍 종료] 확보 물자 -> 식수: {StateManager.Instance?.GetWater()}, 식량: {StateManager.Instance?.GetFood()}");

        // 2. 검은 화면 페이드 아웃 후 무인도 씬으로 이동
        if (SceneFadeManager.Instance != null)
        {
            SceneFadeManager.Instance.LoadSceneWithFade(islandSceneName);
        }
        else
        {
            SceneManager.LoadScene(islandSceneName);
        }
    }
}
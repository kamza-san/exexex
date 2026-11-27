using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneFadeManager : MonoBehaviour
{
    public static SceneFadeManager Instance { get; private set; }

    [Header("페이드 연출용 검은색 패널 (UI Image)")]
    public Image fadePanel;

    [Header("페이드 속도 설정")]
    public float fadeDuration = 0.6f;
    public float holdBlackDuration = 0.2f;

    private bool isTransitioning = false;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // 시작 시 투명도 0으로 맞춘 뒤 비활성화
        if (fadePanel != null)
        {
            SetPanelAlpha(0f);
            fadePanel.gameObject.SetActive(false);
        }
    }

    // =========================================================
    // 1. 다음 날 넘어갈 때: 활성화 -> 검어짐 -> 데이터 갱신 -> 투명해짐 -> 비활성화
    // =========================================================
    public void PlayNextDayTransition(Action onDarkMidpoint)
    {
        if (isTransitioning) return;
        StartCoroutine(NextDayFadeCoroutine(onDarkMidpoint));
    }

    private IEnumerator NextDayFadeCoroutine(Action onDarkMidpoint)
    {
        isTransitioning = true;

        if (fadePanel != null)
        {
            SetPanelAlpha(0f);
            fadePanel.gameObject.SetActive(true);
        }

        // 점점 검어짐 (0 -> 1)
        yield return StartCoroutine(FadeRoutine(0f, 1f, fadeDuration));

        // 완전히 검어졌을 때 다음 날 로직 실행
        onDarkMidpoint?.Invoke();

        if (holdBlackDuration > 0f)
            yield return new WaitForSecondsRealtime(holdBlackDuration);

        // 다시 투명해짐 (1 -> 0)
        yield return StartCoroutine(FadeRoutine(1f, 0f, fadeDuration));

        // 연출 종료 후 패널 비활성화
        if (fadePanel != null)
        {
            fadePanel.gameObject.SetActive(false);
        }

        isTransitioning = false;
    }

    // =========================================================
    // 2. 엔딩 / 씬 이동: 활성화 -> 검어짐 -> 즉시 씬 이동
    // =========================================================
    public void LoadSceneWithFade(string sceneName)
    {
        if(sceneName == "AirplaneScene") StateManager.ResetAllData();
        if (isTransitioning) return;
        StartCoroutine(FadeOutAndLoadSceneCoroutine(sceneName));
    }

    private IEnumerator FadeOutAndLoadSceneCoroutine(string sceneName)
    {
        isTransitioning = true;

        if (fadePanel != null)
        {
            SetPanelAlpha(0f);
            fadePanel.gameObject.SetActive(true);
        }

        // 점점 검어짐 (0 -> 1)
        yield return StartCoroutine(FadeRoutine(0f, 1f, fadeDuration));

        if (holdBlackDuration > 0f)
            yield return new WaitForSecondsRealtime(holdBlackDuration);

        // 완전히 검어진 상태에서 즉시 씬 이동
        SceneManager.LoadScene(sceneName);
    }

    private IEnumerator FadeRoutine(float startAlpha, float endAlpha, float duration)
    {
        if (fadePanel == null) yield break;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float alpha = Mathf.Lerp(startAlpha, endAlpha, Mathf.Clamp01(elapsed / duration));
            SetPanelAlpha(alpha);
            yield return null;
        }

        SetPanelAlpha(endAlpha);
    }

    private void SetPanelAlpha(float alpha)
    {
        if (fadePanel == null) return;
        Color c = fadePanel.color;
        c.a = alpha;
        fadePanel.color = c;
    }

    public void QuitGame()
    {
        Debug.Log("[게임 종료] 종료 버튼 클릭됨");

        #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
        #else
                Application.Quit();
        #endif
    }
}
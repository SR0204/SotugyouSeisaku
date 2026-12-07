using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance { get; private set; }

    [Header("UI参照")]
    [SerializeField] private GameObject tutorialWindow;
    [SerializeField] private Text titleText;
    [SerializeField] private Text bodyText;

    [Header("フェード演出設定")]
    [SerializeField] private float fadeInDuration = 0.35f;  // 浮かび上がる時間（秒）
    [SerializeField] private float fadeOutDuration = 0.25f; // 消える時間（秒）

    [Header("サウンド（任意）")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip openSe;
    [SerializeField] private AudioClip closeSe;

    private CanvasGroup canvasGroup;
    private Coroutine fadeCoroutine;
    private bool isShowing = false;
    private float closeGuardTimer = 0f;
    private float inputBlockTimer = 0f;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (tutorialWindow != null)
        {
            // CanvasGroup を取得（無ければ自動追加）
            canvasGroup = tutorialWindow.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = tutorialWindow.AddComponent<CanvasGroup>();
            }
            canvasGroup.alpha = 0f;
            tutorialWindow.SetActive(false);
        }
    }

    void Update()
    {
        if (inputBlockTimer > 0f)
        {
            inputBlockTimer -= Time.unscaledDeltaTime;
        }

        if (!isShowing) return;

        // フェードイン完了までは誤閉じ防止
        if (closeGuardTimer > 0f)
        {
            closeGuardTimer -= Time.unscaledDeltaTime;
            return;
        }

        // キーマウ操作時はキーボードのみ、コントローラー操作時はパッドのみ有効にする
        bool closeKey = !GameInput.IsUsingController &&
            (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape));

        bool closePad = GameInput.IsUsingController &&
            (GameInput.RollDown || GameInput.SpellDown || GameInput.InteractDown || Input.GetKeyDown(KeyCode.JoystickButton7));

        if (closeKey || closePad)
        {
            CloseTutorial();
        }
    }

    public void ShowTutorial(string title, string body)
    {
        if (isShowing || tutorialWindow == null) return;

        titleText.text = title;
        bodyText.text = body;
        tutorialWindow.SetActive(true);

        isShowing = true;
        closeGuardTimer = fadeInDuration + 0.1f; // フェード完了まで誤閉じを防ぐ
        Time.timeScale = 0f; // ゲームを一時停止

        if (audioSource != null && openSe != null)
        {
            audioSource.PlayOneShot(openSe);
        }

        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(FadeInRoutine());
    }

    public void CloseTutorial()
    {
        if (!isShowing) return;

        isShowing = false;
        inputBlockTimer = fadeOutDuration + 0.15f; // 消え終わるまで操作暴発をブロック

        if (audioSource != null && closeSe != null)
        {
            audioSource.PlayOneShot(closeSe);
        }

        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(FadeOutRoutine());
    }

    // エルデンリング風にフワッと浮かび上がるコルーチン
    private IEnumerator FadeInRoutine()
    {
        float elapsed = 0f;
        canvasGroup.alpha = 0f;
        tutorialWindow.transform.localScale = Vector3.one * 0.96f;

        while (elapsed < fadeInDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeInDuration);
            // SmoothStep で最初スッと出て最後に落ち着く上品な加減速にする
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            canvasGroup.alpha = smoothT;
            tutorialWindow.transform.localScale = Vector3.Lerp(Vector3.one * 0.96f, Vector3.one, smoothT);
            yield return null;
        }

        canvasGroup.alpha = 1f;
        tutorialWindow.transform.localScale = Vector3.one;
        fadeCoroutine = null;
    }

    // スッと消えてからゲームを再開するコルーチン
    private IEnumerator FadeOutRoutine()
    {
        float elapsed = 0f;
        float startAlpha = canvasGroup.alpha;

        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeOutDuration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, smoothT);
            tutorialWindow.transform.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 0.98f, smoothT);
            yield return null;
        }

        canvasGroup.alpha = 0f;
        tutorialWindow.SetActive(false);
        Time.timeScale = 1f; // フェードアウト完了と同時にゲーム再開！
        fadeCoroutine = null;
    }

    public bool IsTutorialOpen()
    {
        return isShowing || inputBlockTimer > 0f;
    }
}
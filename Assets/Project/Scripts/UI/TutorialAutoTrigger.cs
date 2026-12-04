using System.Collections;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class TutorialAutoTrigger : MonoBehaviour
{
    [Header("表示する操作説明")]
    [SerializeField] private string tutorialTitle = "基本操作";

    [TextArea(4, 10)]
    [SerializeField]
    private string tutorialBody =
        "【移動 / ダッシュ】 W A S D / Shift 長押し\n" +
        "【ジャンプ / 回避】 Space / Ctrl（無敵時間あり）\n\n" +
        "【通常攻撃（3連コンボ）】 左クリック\n" +
        "【魔法発射（FP消費）】 右クリック\n" +
        "【ロックオン】 ホイールクリック / R キー\n" +
        "【HP回復 / FP回復】 R・E キー / F・Q キー\n\n" +
        "※ 攻撃・魔法・回避・ダッシュはスタミナを消費する。\n" +
        "  敵の攻撃は Ctrl のローリング回避ですり抜けよう！";

    [Header("タイミング・範囲設定")]
    [SerializeField] private float delaySeconds = 0f; // 霧の手前では0秒（踏み込んだ瞬間に表示）
    [SerializeField] private bool triggerOnce = true;

    private bool hasTriggered = false;

    private void Reset()
    {
        BoxCollider col = GetComponent<BoxCollider>();
        col.isTrigger = true;
        // 通路を塞ぐゲートサイズ
        col.size = new Vector3(8f, 5f, 3f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered && triggerOnce) return;

        if (other.CompareTag("Player"))
        {
            hasTriggered = true;
            if (delaySeconds <= 0f)
            {
                ShowNow();
            }
            else
            {
                StartCoroutine(ShowDelayedRoutine());
            }
        }
    }

    private IEnumerator ShowDelayedRoutine()
    {
        yield return new WaitForSeconds(delaySeconds);
        ShowNow();
    }

    private void ShowNow()
    {
        if (TutorialManager.Instance != null)
        {
            TutorialManager.Instance.ShowTutorial(tutorialTitle, tutorialBody);
        }
    }
}
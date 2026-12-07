using System;
using System.Collections;
using UnityEngine;
using TMPro;

public class BossFogEntry : MonoBehaviour
{
    [Header("霧をくぐる操作設定")]
    [Tooltip("霧をくぐるために押すキー（デフォルト: E）")]
    public KeyCode enterKey = KeyCode.E;
    [Tooltip("霧の前で反応する距離（m）")]
    public float interactDistance = 3.5f;
    [Tooltip("霧をくぐり抜ける移動距離（m）")]
    public float passThroughDistance = 4.0f;
    [Tooltip("くぐり抜けにかかる時間（秒）")]
    public float passThroughDuration = 1.0f;

    [Header("表示テキスト設定（任意）")]
    public string promptMessage = "[E / □] 霧の中に入る";

    private Action onEnteredCallback;
    private Collider solidWallCollider;
    private Transform playerTransform;
    private CharacterController playerCC;
    private bool isPassing = false;
    private bool isLocked = false;
    private bool isPlayerNear = false;
    private float halfInteractWidth = 9.5f;
    private static bool hasShownFogTutorial = false;

    public void Initialize(Action onEntered)
    {
        onEnteredCallback = onEntered;
    }

    void Start()
    {
        solidWallCollider = GetComponentInChildren<Collider>();
        if (solidWallCollider != null)
        {
            solidWallCollider.isTrigger = false;
        }

        BossEntranceAutoFit autoFit = GetComponentInParent<BossEntranceAutoFit>();
        if (autoFit == null)
        {
            autoFit = FindObjectOfType<BossEntranceAutoFit>();
        }

        if (autoFit != null)
        {
            float innerWidth = autoFit.CurrentInnerWidth;
            halfInteractWidth = innerWidth * 0.5f;

            Vector3 pos = transform.position;
            pos.x = autoFit.CurrentEntranceWorldCenter.x;
            transform.position = pos;

            float parentLossyX = (transform.parent != null) ? transform.parent.lossyScale.x : 1f;
            if (Mathf.Approximately(parentLossyX, 0f)) parentLossyX = 1f;
            float targetLocalWidth = innerWidth / parentLossyX;

            Transform cube = transform.Find("Cube");
            if (cube != null)
            {
                Vector3 s = cube.localScale;
                cube.localScale = new Vector3(targetLocalWidth, s.y, s.z);
            }

            ParticleSystem ps = GetComponentInChildren<ParticleSystem>();
            if (ps != null)
            {
                var shape = ps.shape;
                Vector3 shapePos = shape.position;
                shape.position = new Vector3(0f, shapePos.y, shapePos.z);

                Vector3 shapeScale = shape.scale;
                shape.scale = new Vector3(targetLocalWidth, shapeScale.y, shapeScale.z);

                var emission = ps.emission;
                float ratio = Mathf.Max(1f, innerWidth / 19f);
                emission.rateOverTimeMultiplier *= ratio;

                ps.Clear();
                ps.Play();
            }
        }
    }

    void Update()
    {
        if (isLocked || isPassing) return;

        if (playerTransform == null)
        {
            GameObject pObj = GameObject.FindGameObjectWithTag("Player");
            if (pObj == null)
            {
                PlayerController pc = FindObjectOfType<PlayerController>();
                if (pc != null) pObj = pc.gameObject;
            }
            if (pObj != null)
            {
                playerTransform = pObj.transform;
                playerCC = pObj.GetComponent<CharacterController>();
            }
            return;
        }

        // プレイヤーが霧の壁の手前側（ボス部屋の外側）にいるか判定
        float zDiff = transform.position.z - playerTransform.position.z;
        float xDiff = Mathf.Abs(transform.position.x - playerTransform.position.x);

        isPlayerNear = (zDiff > 0f && zDiff <= interactDistance && xDiff <= halfInteractWidth);

        // 現在の操作デバイス（キーマウ時は E / コントローラー時は □）のみで霧をくぐり抜ける
        if (isPlayerNear && GameInput.InteractDown)
        {
            StartCoroutine(PassThroughFogRoutine());
        }
    }

    private IEnumerator PassThroughFogRoutine()
    {
        isPassing = true;
        isPlayerNear = false;

        // 1. 一時的に壁の当たり判定をオフにして通り抜けられるようにする
        if (solidWallCollider != null)
        {
            solidWallCollider.enabled = false;
        }

        Vector3 forwardDir = Vector3.forward;
        playerTransform.rotation = Quaternion.LookRotation(forwardDir);

        // 2. ゆっくり歩いて霧をくぐり抜ける演出
        float elapsed = 0f;
        float moveSpeed = passThroughDistance / passThroughDuration;

        while (elapsed < passThroughDuration)
        {
            float step = moveSpeed * Time.deltaTime;
            if (playerCC != null && playerCC.enabled)
            {
                playerCC.Move(forwardDir * step);
            }
            else
            {
                playerTransform.position += forwardDir * step;
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        // 3. くぐり抜け完了！壁の当たり判定を再びオンにして「後ろに戻れない壁」にする
        if (solidWallCollider != null)
        {
            solidWallCollider.enabled = true;
            solidWallCollider.isTrigger = false;
        }

        isPassing = false;
        isLocked = true;

        // 4. ボス戦開始（HPバー表示・ボス行動開始）を呼び出す
        onEnteredCallback?.Invoke();

        // 5. ★霧に入った（くぐり抜けた）瞬間にゲームを一時停止してチュートリアルを表示！
        if (!hasShownFogTutorial && TutorialManager.Instance != null)
        {
            hasShownFogTutorial = true;
            TutorialManager.Instance.ShowTutorial(
                "基本操作（キーマウ / コントローラー）",
                "【移動 / ダッシュ】 WASD・左スティック / Shift・R1長押し\n" +
                "【ジャンプ / 回避】 Space・L3 / Ctrl・×ボタン（無敵時間あり）\n\n" +
                "【通常攻撃（3連コンボ）】 左クリック / △ボタン\n" +
                "【魔法発射（FP消費）】 右クリック / ○ボタン\n" +
                "【ロックオン】 ホイールクリック / R3押し込み\n" +
                "【HP回復 / FP回復】 R・□ボタン / F・L1ボタン\n\n" +
                "※ 攻撃・魔法・回避・ダッシュはスタミナを消費する。\n" +
                "  敵の攻撃はローリング回避ですり抜けよう！"
            );
        }
    }

    void OnGUI()
    {
        if (TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialOpen()) return;
        if (!isPlayerNear || isPassing || isLocked) return;

        GUIStyle style = new GUIStyle(GUI.skin.box);
        style.fontSize = 24;
        style.alignment = TextAnchor.MiddleCenter;
        style.normal.textColor = Color.white;

        float width = 360f;
        float height = 50f;
        float x = (Screen.width - width) * 0.5f;
        float y = Screen.height * 0.72f;

        GUI.Box(new Rect(x, y, width, height), promptMessage, style);
    }
}
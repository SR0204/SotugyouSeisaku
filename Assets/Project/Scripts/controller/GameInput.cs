using UnityEngine;

public static class GameInput
{
    // 現在コントローラー操作中かどうか（true = コントローラー / false = キーマウ）
    private static bool isUsingController = false;
    private static int lastCheckedFrame = -1;

    public static bool IsUsingController
    {
        get
        {
            UpdateInputDevice();
            return isUsingController;
        }
    }

    // 毎フレーム最初に、どちらのデバイスが操作されたか自動判定して排他切り替え
    private static void UpdateInputDevice()
    {
        if (lastCheckedFrame == Time.frameCount) return;
        lastCheckedFrame = Time.frameCount;

        // 1. コントローラーの入力検知（ボタン または スティックの傾き）
        bool padActive = false;
        for (int i = 0; i <= 19; i++)
        {
            if (Input.GetKeyDown(KeyCode.JoystickButton0 + i))
            {
                padActive = true;
                break;
            }
        }

        if (!padActive)
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            // WASDが押されていないのにHorizontal/Verticalに値がある ＝ 左スティック入力
            bool wasdPressed = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.A) ||
                               Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.D) ||
                               Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.DownArrow) ||
                               Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow);

            if (!wasdPressed && (Mathf.Abs(h) > 0.25f || Mathf.Abs(v) > 0.25f))
            {
                padActive = true;
            }
        }

        if (!padActive)
        {
            Vector2 rawStick = GetRawStickLook();
            if (rawStick.sqrMagnitude > 0.06f) // スティックの微細な遊び（ドリフト）は無視
            {
                padActive = true;
            }
        }

        if (padActive)
        {
            isUsingController = true;
            return;
        }

        // 2. キーボード・マウスの入力検知
        bool kmActive = false;

        // マウスクリックまたはマウス移動
        if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2) ||
            Mathf.Abs(Input.GetAxisRaw("Mouse X")) > 0.05f || Mathf.Abs(Input.GetAxisRaw("Mouse Y")) > 0.05f)
        {
            kmActive = true;
        }

        // キーボードのキー入力（JoystickButton以外のキーが押されたか）
        if (!kmActive && Input.anyKeyDown)
        {
            bool anyPadBtnDown = false;
            for (int i = 0; i <= 19; i++)
            {
                if (Input.GetKeyDown(KeyCode.JoystickButton0 + i))
                {
                    anyPadBtnDown = true;
                    break;
                }
            }
            if (!anyPadBtnDown)
            {
                kmActive = true;
            }
        }

        if (kmActive)
        {
            isUsingController = false;
        }
    }

    private static Vector2 GetRawStickLook()
    {
        try
        {
            return new Vector2(Input.GetAxis("RightStickX"), Input.GetAxis("RightStickY"));
        }
        catch
        {
            return Vector2.zero;
        }
    }

    // 移動（モードに応じてキーまたはスティックのみ有効化）
    public static Vector2 Move
    {
        get
        {
            if (IsUsingController)
            {
                // キーボードが押されていても無視してスティックの値だけ読む
                bool anyArrowOrWasd = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.A) ||
                                      Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.D) ||
                                      Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.DownArrow) ||
                                      Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow);
                if (anyArrowOrWasd) return Vector2.zero;
                return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            }
            else
            {
                float x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                        - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                float y = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                        - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
                return new Vector2(x, y);
            }
        }
    }

    // マウスによるカメラ移動（キーマウモード時のみ有効）
    public static Vector2 MouseLook => IsUsingController
        ? Vector2.zero
        : new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));

    // コントローラー右スティックによるカメラ移動（コントローラーモード時のみ有効）
    public static Vector2 StickLook => IsUsingController
        ? GetRawStickLook()
        : Vector2.zero;

    // ロックオン切り替え
    public static bool LockOnDown => IsUsingController
        ? Input.GetKeyDown(KeyCode.JoystickButton9)
        : Input.GetMouseButtonDown(2);

    // 通常攻撃
    public static bool AttackDown => IsUsingController
        ? Input.GetKeyDown(KeyCode.JoystickButton3)
        : Input.GetMouseButtonDown(0);

    // 魔法発射
    public static bool SpellDown => IsUsingController
        ? Input.GetKeyDown(KeyCode.JoystickButton1)
        : Input.GetMouseButtonDown(1);

    // 回避・ローリング
    public static bool RollDown => IsUsingController
        ? Input.GetKeyDown(KeyCode.JoystickButton0)
        : Input.GetKeyDown(KeyCode.LeftControl);

    // ダッシュ
    public static bool SprintHeld => IsUsingController
        ? Input.GetKey(KeyCode.JoystickButton5)
        : Input.GetKey(KeyCode.LeftShift);

    // ジャンプ
    public static bool JumpDown => IsUsingController
        ? Input.GetKeyDown(KeyCode.JoystickButton8)
        : Input.GetKeyDown(KeyCode.Space);

    // HPポーション
    public static bool HpPotionDown => IsUsingController
        ? Input.GetKeyDown(KeyCode.JoystickButton2)
        : (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.E));

    // FPポーション
    public static bool FpPotionDown => IsUsingController
        ? Input.GetKeyDown(KeyCode.JoystickButton4)
        : (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Q));

    // インタラクト・調べる
    public static bool InteractDown => IsUsingController
        ? Input.GetKeyDown(KeyCode.JoystickButton2)
        : Input.GetKeyDown(KeyCode.E);

    // メニューを閉じる・キャンセル
    public static bool CancelDown => IsUsingController
        ? Input.GetKeyDown(KeyCode.JoystickButton1)
        : Input.GetKeyDown(KeyCode.Escape);
}
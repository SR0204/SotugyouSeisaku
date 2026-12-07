using UnityEngine;

public static class PlayerStatsData
{
    // 一度だけ確定したかどうかのフラグ
    public static bool isAllocated = false;

    // 初期ポイント（好きな数値に変更可能）
    public static int remainingPoints = 5;

    // 各ステータスの振り分けレベル
    public static int vigorLevel = 0;     // 生命力（最大HPアップ）
    public static int mindLevel = 0;      // 精神力（最大FPアップ）
    public static int enduranceLevel = 0; // 持久力（最大スタミナアップ）
    public static int strengthLevel = 0;  // 筋力（攻撃力アップ）

    // 1ポイントあたりの上昇量
    public const float HP_PER_LEVEL = 25f;
    public const float FP_PER_LEVEL = 15f;
    public const float STAMINA_PER_LEVEL = 15f;
    public const float ATK_PER_LEVEL = 5f;

    public static float BonusHP => vigorLevel * HP_PER_LEVEL;
    public static float BonusFP => mindLevel * FP_PER_LEVEL;
    public static float BonusStamina => enduranceLevel * STAMINA_PER_LEVEL;
    public static float BonusAttack => strengthLevel * ATK_PER_LEVEL;

    // タイトル画面などでニューゲームを始める時にリセットしたい場合用
    public static void ResetStats(int initialPoints = 5)
    {
        isAllocated = false;
        remainingPoints = initialPoints;
        vigorLevel = 0;
        mindLevel = 0;
        enduranceLevel = 0;
        strengthLevel = 0;
    }
}
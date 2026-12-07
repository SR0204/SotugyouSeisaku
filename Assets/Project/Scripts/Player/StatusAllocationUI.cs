using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class StatusAllocationUI : MonoBehaviour
{
    [Header("パネル本体")]
    public GameObject allocationPanel;

    [Header("テキスト表示（TextMeshPro）")]
    public TextMeshProUGUI pointsText;
    public TextMeshProUGUI vigorText;
    public TextMeshProUGUI mindText;
    public TextMeshProUGUI enduranceText;
    public TextMeshProUGUI strengthText;
    public TextMeshProUGUI messageText;

    [Header("ボタン参照")]
    public Button vigorPlusButton;
    public Button mindPlusButton;
    public Button endurancePlusButton;
    public Button strengthPlusButton;
    public Button resetButton;
    public Button confirmButton;

    private int tempVigor;
    private int tempMind;
    private int tempEndurance;
    private int tempStrength;
    private int tempRemaining;

    void Start()
    {
        SyncFromData();

        if (vigorPlusButton != null) vigorPlusButton.onClick.AddListener(() => AddPoint(ref tempVigor));
        if (mindPlusButton != null) mindPlusButton.onClick.AddListener(() => AddPoint(ref tempMind));
        if (endurancePlusButton != null) endurancePlusButton.onClick.AddListener(() => AddPoint(ref tempEndurance));
        if (strengthPlusButton != null) strengthPlusButton.onClick.AddListener(() => AddPoint(ref tempStrength));
        if (resetButton != null) resetButton.onClick.AddListener(ResetTemp);
        if (confirmButton != null) confirmButton.onClick.AddListener(ConfirmAllocation);

        RefreshUI();
    }

    private void SyncFromData()
    {
        tempVigor = PlayerStatsData.vigorLevel;
        tempMind = PlayerStatsData.mindLevel;
        tempEndurance = PlayerStatsData.enduranceLevel;
        tempStrength = PlayerStatsData.strengthLevel;
        tempRemaining = PlayerStatsData.remainingPoints;
    }

    public void OpenPanel()
    {
        if (allocationPanel != null) allocationPanel.SetActive(true);
        SyncFromData();
        RefreshUI();
    }

    public void ClosePanel()
    {
        if (allocationPanel != null) allocationPanel.SetActive(false);
    }

    private void AddPoint(ref int targetStat)
    {
        if (PlayerStatsData.isAllocated || tempRemaining <= 0) return;
        targetStat++;
        tempRemaining--;
        RefreshUI();
    }

    private void ResetTemp()
    {
        if (PlayerStatsData.isAllocated) return;
        SyncFromData();
        RefreshUI();
    }

    private void ConfirmAllocation()
    {
        if (PlayerStatsData.isAllocated) return;

        PlayerStatsData.vigorLevel = tempVigor;
        PlayerStatsData.mindLevel = tempMind;
        PlayerStatsData.enduranceLevel = tempEndurance;
        PlayerStatsData.strengthLevel = tempStrength;
        PlayerStatsData.remainingPoints = tempRemaining;
        PlayerStatsData.isAllocated = true;

        // 休憩所にいるプレイヤーのステータスとUIバーも即時更新
        PlayerController player = FindObjectOfType<PlayerController>();
        if (player != null)
        {
            player.ApplyAllocatedStats();
        }

        RefreshUI();
    }

    private void RefreshUI()
    {
        bool locked = PlayerStatsData.isAllocated;
        bool canAdd = !locked && tempRemaining > 0;

        if (pointsText != null)
            pointsText.text = locked ? "ステータス確定済み" : $"残りポイント: {tempRemaining}";

        if (vigorText != null)
            vigorText.text = $"生命力 (HP +{tempVigor * PlayerStatsData.HP_PER_LEVEL}) : Lv.{tempVigor}";

        if (mindText != null)
            mindText.text = $"精神力 (FP +{tempMind * PlayerStatsData.FP_PER_LEVEL}) : Lv.{tempMind}";

        if (enduranceText != null)
            enduranceText.text = $"持久力 (スタミナ +{tempEndurance * PlayerStatsData.STAMINA_PER_LEVEL}) : Lv.{tempEndurance}";

        if (strengthText != null)
            strengthText.text = $"筋力 (攻撃力 +{tempStrength * PlayerStatsData.ATK_PER_LEVEL}) : Lv.{tempStrength}";

        if (messageText != null)
            messageText.text = locked ? "※確定済みのため再変更はできません" : "※確定ボタンを押すと変更できなくなります";

        if (vigorPlusButton != null) vigorPlusButton.interactable = canAdd;
        if (mindPlusButton != null) mindPlusButton.interactable = canAdd;
        if (endurancePlusButton != null) endurancePlusButton.interactable = canAdd;
        if (strengthPlusButton != null) strengthPlusButton.interactable = canAdd;
        if (resetButton != null) resetButton.interactable = !locked;
        if (confirmButton != null) confirmButton.interactable = !locked;
    }
}
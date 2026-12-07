using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AI;

public class BossHealth : MonoBehaviour
{
    [Header("ステータス設定")]
    public float maxHealth = 100f;
    public float currentHealth;

    [Header("UI参照")]
    public Slider bossHPSlider;

    [Header("死亡時設定")]
    [Tooltip("死亡アニメーションが完了してから消滅するまでの時間（秒）")]
    public float destroyDelay = 3.5f;

    [Header("撃破エフェクト設定")]
    [Tooltip("トドメを刺した瞬間に発生するエフェクト（任意）")]
    public GameObject deathBurstEffectPrefab;
    [Tooltip("倒れきったあと、体が光の粒になって消える時のエフェクト")]
    public GameObject deathDissolveEffectPrefab;
    [Tooltip("消滅エフェクトを発生させる高さの微調整")]
    public float effectHeightOffset = 1.0f;

    private Animator animator;
    private NavMeshAgent agent;
    private BossRadagonAI radagonAI;
    private DarkBossAI darkBossAI;
    private bool isDead = false;

    void Awake()
    {
        currentHealth = maxHealth;

        animator = GetComponent<Animator>();
        agent = GetComponent<NavMeshAgent>();
        radagonAI = GetComponent<BossRadagonAI>();
        darkBossAI = GetComponent<DarkBossAI>();
    }

    void Start()
    {
        currentHealth = maxHealth;
        UpdateUI();
    }

    public void TakeDamage(float damage)
    {
        if (isDead) return;

        currentHealth -= damage;
        currentHealth = Mathf.Max(currentHealth, 0f);

        UpdateUI();

        Debug.Log("ボスに " + damage + " ダメージ！ 残りHP: " + currentHealth + " / " + maxHealth);

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void UpdateUI()
    {
        if (bossHPSlider != null)
        {
            bossHPSlider.maxValue = maxHealth;
            bossHPSlider.value = currentHealth;
        }
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        Debug.Log("ボス撃破！");

        if (bossHPSlider != null)
        {
            bossHPSlider.gameObject.SetActive(false);
        }

        if (ResultBannerUI.Instance != null)
        {
            ResultBannerUI.Instance.ShowVictory("GREAT ENEMY FELLED");
        }

        StartCoroutine(VictorySlowMotionRoutine());

        // 1. トドメを刺した瞬間の衝撃エフェクト（設定されている場合）
        if (deathBurstEffectPrefab != null)
        {
            Vector3 spawnPos = transform.position + Vector3.up * effectHeightOffset;
            GameObject burst = Instantiate(deathBurstEffectPrefab, spawnPos, Quaternion.identity);
            Destroy(burst, 4f);
        }

        // Radagon と DarkBoss の両方のAIを確実に停止
        if (radagonAI != null)
        {
            radagonAI.StopAllCoroutines();
            radagonAI.enabled = false;
        }
        if (darkBossAI != null)
        {
            darkBossAI.StopAllCoroutines();
            darkBossAI.enabled = false;
        }

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            agent.enabled = false;
        }

        if (animator != null)
        {
            animator.SetTrigger("Die");
        }

        // 2. 倒れ終わったタイミングで光の粒になって消滅させる
        StartCoroutine(DissolveAndDestroyRoutine());
    }

    private IEnumerator VictorySlowMotionRoutine()
    {
        Time.timeScale = 0.35f;
        yield return new WaitForSecondsRealtime(0.7f);
        Time.timeScale = 1.0f;
    }

    private IEnumerator DissolveAndDestroyRoutine()
    {
        // 消滅（destroyDelay）の0.5秒前まで倒れるアニメーションを待つ
        float waitTime = Mathf.Max(0f, destroyDelay - 0.5f);
        yield return new WaitForSeconds(waitTime);

        // 地面に倒れたボスの位置から光の粒子エフェクトを発生
        if (deathDissolveEffectPrefab != null)
        {
            Vector3 spawnPos = transform.position + Vector3.up * (effectHeightOffset * 0.5f);
            GameObject dissolve = Instantiate(deathDissolveEffectPrefab, spawnPos, Quaternion.identity);
            Destroy(dissolve, 5f);
        }

        // エフェクトがボスの体を覆った0.5秒後にボス本体を消滅
        yield return new WaitForSeconds(0.5f);
        Destroy(gameObject);
    }
}
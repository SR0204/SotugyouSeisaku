using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public partial class DarkBossAI : MonoBehaviour
{
    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        bossHealth = GetComponent<BossHealth>();

        // ★ 戦闘開始時は必ず第一形態（スケルトン）にリセット！
        isPhase2 = false;
        isLaserActive = false;

        if (animator != null) animator.enabled = false;
        if (phase1ModelObject != null) phase1ModelObject.SetActive(true);
        if (phase2ModelObject != null) phase2ModelObject.SetActive(false);
        if (animator != null)
        {
            if (phase1Avatar != null) animator.avatar = phase1Avatar;
            if (phase1AnimatorController != null) animator.runtimeAnimatorController = phase1AnimatorController;
            animator.enabled = true;
        }

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
            playerController = playerObj.GetComponent<PlayerController>();
        }

        isPerformingAction = false;
    }

    void Update()
    {
        if (player == null) return;

        // HPチェックを最優先
        CheckPhaseTransition();

        // 行動中またはレーザー照射中は移動・回転・攻撃思考を停止
        if (isPerformingAction || isLaserActive)
        {
            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
            }
            if (animator != null) animator.SetFloat("Speed", 0f);
            return;
        }

        float distance = Vector3.Distance(transform.position, player.position);

        if (agent != null && agent.isOnNavMesh)
        {
            float stopDistance = meleeAttack.attackRange;
            if (distance > stopDistance)
            {
                agent.isStopped = false;
                agent.SetDestination(player.position);

                float targetSpeed = (distance > stopDistance) ? 1.0f : 0f;
                if (animator != null) animator.SetFloat("Speed", targetSpeed, 0.1f, Time.deltaTime);
            }
            else
            {
                agent.isStopped = true;
                LookAtPlayer();
                if (animator != null) animator.SetFloat("Speed", 0f);
            }
        }

        // タイマー更新と攻撃ルーチンの発火
        if (attackTimer > 0)
        {
            attackTimer -= Time.deltaTime;
        }
        else
        {
            if (playerController != null && playerController.isKnockedDown)
            {
                attackTimer = 1.0f;
                return;
            }

            ChooseAndExecuteAttack(distance);
        }
    }

    private void CheckPhaseTransition()
    {
        if (!isPhase2 && bossHealth != null)
        {
            if (bossHealth.currentHealth / bossHealth.maxHealth <= phase2HpThreshold)
            {
                isPhase2 = true;
                isPerformingAction = true;
                isLaserActive = false;

                StopAllCoroutines();
                CancelInvoke();

                StartCoroutine(ExecutePhase2Sequence());
            }
        }
    }

    private IEnumerator ExecutePhase2Sequence()
    {
        isPerformingAction = true;
        isLaserActive = false;
        LineRenderer lr = GetComponent<LineRenderer>();
        if (lr != null) lr.enabled = false;

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        LookAtPlayer();

        if (animator != null)
        {
            animator.SetTrigger("Phase2Transition");
        }

        // ① まず「闇を吸い込むエフェクト（DarkBossChargeVFX）」を再生して溜める
        GameObject absorbObj = null;
        if (phase2ExplosionVfxPrefab != null)
        {
            absorbObj = Instantiate(phase2ExplosionVfxPrefab, transform.position + Vector3.up * 1.2f, Quaternion.identity, transform);
        }

        // 周囲から闇を吸収している時間
        yield return new WaitForSeconds(phase2TransitionTime);

        // 吸い込み完了！吸収エフェクトを消す
        if (absorbObj != null) Destroy(absorbObj);

        // ★ 変身処理：スケルトンを非表示にし、アルトリウス風騎士を出現させる！
        if (animator != null) animator.enabled = false;
        if (phase1ModelObject != null) phase1ModelObject.SetActive(false);
        if (phase2ModelObject != null) phase2ModelObject.SetActive(true);
        if (animator != null)
        {
            if (phase2Avatar != null) animator.avatar = phase2Avatar;
            if (phase2AnimatorController != null) animator.runtimeAnimatorController = phase2AnimatorController;
            animator.enabled = true;
        }

        // ② 変身と同時に「第二形態の常時オーラ（DarkBossPhase2Aura_VFX）」を体に纏わせる（消さない）
        if (phase2AuraVfxPrefab != null)
        {
            GameObject auraObj = Instantiate(phase2AuraVfxPrefab, transform.position, Quaternion.identity, transform);
            auraObj.transform.localPosition = Vector3.zero;
            auraObj.transform.localRotation = Quaternion.identity;
        }

        // ③ アルトリウス化バフ（移動速度・攻撃テンポ・回避率を大幅強化）
        if (agent != null)
        {
            agent.speed *= 1.6f;        // 移動速度1.6倍で猛追
            agent.acceleration *= 2.0f; // 切り返しも高速化
        }
        attackInterval *= 0.55f;        // 次の攻撃までの待ち時間をほぼ半減
        attackCooldown *= 0.55f;
        spellDodgeChance = Mathf.Min(0.85f, spellDodgeChance + 0.3f); // ステップ回避率アップ

        yield return new WaitForSeconds(0.4f);

        isPerformingAction = false;
        isLaserActive = false;
        attackTimer = attackInterval + attackCooldown;
    }

    private void ChooseAndExecuteAttack(float distance)
    {
        Dictionary<AttackCategory, float> attackPool = new Dictionary<AttackCategory, float>();

        if (!isPhase2)
        {
            // ==========================================
            // 【第一形態】レーザー・遠距離弾・けん制主体
            // ==========================================
            if (distance <= meleeAttack.attackRange + 1.0f)
            {
                if (attackWeights.enableMeleeNormal && attackWeights.meleeNormalWeight > 0)
                    attackPool.Add(AttackCategory.MeleeNormal, attackWeights.meleeNormalWeight);

                if (attackWeights.enableAreaImpact && attackWeights.areaImpactWeight > 0)
                    attackPool.Add(AttackCategory.Area, attackWeights.areaImpactWeight);
            }

            if (distance >= rangedAttack.minRange)
            {
                if (attackWeights.enableRangedSingle && attackWeights.rangedSingleWeight > 0)
                    attackPool.Add(AttackCategory.Ranged, attackWeights.rangedSingleWeight);

                if (attackWeights.enableRangedSpread && attackWeights.rangedSpreadWeight > 0)
                    attackPool.Add(AttackCategory.RangedSpread, attackWeights.rangedSpreadWeight);

                if (attackWeights.enableLaserStraight && attackWeights.laserStraightWeight > 0)
                    attackPool.Add(AttackCategory.LaserStraight, attackWeights.laserStraightWeight);
            }
        }
        else
        {
            // ==========================================
            // 【第二形態：アルトリウス化】レーザー封印！高速突進・連撃・闇の叩きつけラッシュ
            // ==========================================
            if (distance <= meleeAttack.attackRange + 1.5f)
            {
                if (attackWeights.enableMeleeCombo && attackWeights.meleeComboWeight > 0)
                    attackPool.Add(AttackCategory.MeleeCombo, attackWeights.meleeComboWeight * 2.0f);

                if (attackWeights.enableMeleeHeavy && attackWeights.meleeHeavyWeight > 0)
                    attackPool.Add(AttackCategory.MeleeHeavy, attackWeights.meleeHeavyWeight * 1.5f);

                if (attackWeights.enableAreaImpact && attackWeights.areaImpactWeight > 0)
                    attackPool.Add(AttackCategory.Area, attackWeights.areaImpactWeight * 1.5f);

                if (attackWeights.enableMeleeNormal && attackWeights.meleeNormalWeight > 0)
                    attackPool.Add(AttackCategory.MeleeNormal, attackWeights.meleeNormalWeight);
            }

            if (attackWeights.enableDashAttack && attackWeights.dashAttackWeight > 0)
            {
                if (distance >= dashAttack.minRange && distance <= dashAttack.maxRange)
                {
                    attackPool.Add(AttackCategory.DashAttack, attackWeights.dashAttackWeight * 2.5f);
                }
            }

            // 遠距離牽制は「闇の飛沫（3方向拡散弾）」だけ少し残す
            if (distance >= rangedAttack.minRange && attackWeights.enableRangedSpread && attackWeights.rangedSpreadWeight > 0)
            {
                attackPool.Add(AttackCategory.RangedSpread, attackWeights.rangedSpreadWeight * 0.6f);
            }

            if (attackWeights.enableSummonMinions && attackWeights.summonMinionsWeight > 0 && summonAttack.minionPrefab != null)
            {
                if (GetAliveMinionCount() < summonAttack.maxAliveMinions)
                {
                    attackPool.Add(AttackCategory.SummonMinions, attackWeights.summonMinionsWeight);
                }
            }
        }

        if (attackPool.Count == 0) return;

        float totalWeight = 0f;
        foreach (var item in attackPool) totalWeight += item.Value;

        float randomValue = Random.Range(0f, totalWeight);
        float currentSum = 0f;

        foreach (var item in attackPool)
        {
            currentSum += item.Value;
            if (randomValue <= currentSum)
            {
                currentAttack = item.Key;
                break;
            }
        }

        StartCoroutine(ExecuteAttackRoutine(currentAttack));
    }

    private IEnumerator ExecuteAttackRoutine(AttackCategory attack)
    {
        isPerformingAction = true;

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
        if (animator != null) animator.SetFloat("Speed", 0f);

        LookAtPlayer();

        // 専用コルーチンを持つ攻撃
        if (attack == AttackCategory.MeleeCombo)
        {
            yield return StartCoroutine(MeleeComboRoutine());
            attackTimer = attackInterval + attackCooldown;
            isPerformingAction = false;
            yield break;
        }
        else if (attack == AttackCategory.DashAttack)
        {
            yield return StartCoroutine(DashAttackRoutine());
            attackTimer = attackInterval + attackCooldown;
            isPerformingAction = false;
            yield break;
        }
        else if (attack == AttackCategory.SummonMinions)
        {
            yield return StartCoroutine(SummonMinionsRoutine());
            attackTimer = attackInterval + attackCooldown;
            isPerformingAction = false;
            yield break;
        }

        if (animator != null)
        {
            switch (attack)
            {
                case AttackCategory.MeleeNormal:
                    animator.SetTrigger("Attack");
                    Invoke("AE_MeleeHit", 0.6f);
                    break;
                case AttackCategory.MeleeHeavy:
                    animator.SetTrigger("HeavyAttack");
                    Invoke("AE_MeleeHit", 0.9f);
                    break;
                case AttackCategory.Ranged:
                    animator.SetTrigger("RangedAttack");
                    Invoke("AE_ShootProjectile", 0.5f);
                    break;
                case AttackCategory.RangedRapid:
                    animator.SetTrigger("RangedAttack");
                    Invoke("AE_ShootProjectileRapid", 0.5f);
                    break;
                case AttackCategory.RangedSpread:
                    animator.SetTrigger("RangedAttack");
                    Invoke("AE_ShootProjectileSpread", 0.5f);
                    break;
                case AttackCategory.Area:
                    animator.SetTrigger("AreaAttack");
                    Invoke("AE_AreaImpact", 0.7f);
                    break;
                case AttackCategory.LaserStraight:
                    animator.SetTrigger("LaserAttack");
                    Invoke("AE_StartLaserStraight", 0.4f);
                    break;
                case AttackCategory.LaserSweep360Charge:
                    animator.SetTrigger("LaserAttack");
                    Invoke("AE_StartLaser360Charge", 0.2f);
                    break;
                case AttackCategory.LaserSweep90:
                    animator.SetTrigger("LaserAttack");
                    Invoke("AE_StartLaser90", 0.4f);
                    break;
                case AttackCategory.EclipseMeteor:
                    animator.SetTrigger("AreaAttack");
                    break;
            }
        }

        if (attack == AttackCategory.LaserStraight ||
            attack == AttackCategory.LaserSweep360Charge ||
            attack == AttackCategory.LaserSweep90)
        {
            isLaserActive = true;
            float maxWait = (attack == AttackCategory.LaserSweep360Charge)
                ? (laser360Attack.chargeTime + laser360Attack.duration + 1.5f)
                : (laserAttack.duration + 1.5f);

            float timer = 0f;
            while (isLaserActive && timer < maxWait)
            {
                timer += Time.deltaTime;
                yield return null;
            }
            isLaserActive = false;
            yield return new WaitForSeconds(0.8f);
        }
        else if (attack == AttackCategory.EclipseMeteor)
        {
            yield return StartCoroutine(EclipseMeteorRoutine());
        }
        else if (attack == AttackCategory.MeleeNormal)
        {
            yield return new WaitForSeconds(0.8f);
        }
        else if (attack == AttackCategory.MeleeHeavy || attack == AttackCategory.Area)
        {
            yield return new WaitForSeconds(1.2f);
        }
        else
        {
            yield return new WaitForSeconds(1.0f);
        }

        attackTimer = attackInterval + attackCooldown;
        isPerformingAction = false;
    }

    private void LookAtPlayer()
    {
        if (player == null) return;
        Vector3 direction = (player.position - transform.position).normalized;
        direction.y = 0;
        if (direction != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }
    }

    public void AE_OnActionEnd()
    {
        isPerformingAction = false;
    }

    // ==========================================
    // プレイヤー行動への割り込み反応（エスト狩り・魔法回避）
    // ==========================================
    public void OnPlayerUsedPotion(Vector3 playerPos)
    {
        if (!isPerformingAction && !isLaserActive && Vector3.Distance(transform.position, playerPos) > 5f)
        {
            StopAllCoroutines();

            if (!isPhase2)
            {
                // 第一形態：遠距離レーザーでエスト狩り
                StartCoroutine(PunishPotionRoutine());
            }
            else if (attackWeights.enableDashAttack)
            {
                // 第二形態（アルトリウス化）：高速突進で一気に距離を詰めてエスト狩り！
                StartCoroutine(PunishPotionDashRoutine());
            }
        }
    }

    private IEnumerator PunishPotionRoutine()
    {
        isPerformingAction = true;

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        if (player != null) LookAtPlayer();
        if (animator != null) animator.SetTrigger("LaserAttack");

        AE_StartLaserStraight();

        yield return new WaitForSeconds(laserAttack.duration + 0.5f);

        isPerformingAction = false;
        isLaserActive = false;
        attackTimer = attackInterval + attackCooldown;
    }

    private IEnumerator PunishPotionDashRoutine()
    {
        isPerformingAction = true;

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        yield return StartCoroutine(DashAttackRoutine());

        isPerformingAction = false;
        attackTimer = attackInterval + attackCooldown;
    }

    public void OnPlayerCastedSpell()
    {
        if (!isPerformingAction && !isLaserActive && Random.value <= spellDodgeChance)
        {
            StopAllCoroutines();
            StartCoroutine(DodgeSpellRoutine());
        }
    }

    public void DodgeIncomingSpell()
    {
        if (!isPerformingAction && !isLaserActive && Random.value <= spellDodgeChance)
        {
            StopAllCoroutines();
            StartCoroutine(DodgeSpellRoutine());
        }
    }

    private IEnumerator DodgeSpellRoutine()
    {
        isPerformingAction = true;

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        LookAtPlayer();

        float sideDirection = (Random.value > 0.5f) ? 1f : -1f;
        Vector3 dodgeDir = transform.right * sideDirection;

        if (animator != null) animator.SetTrigger("Roll");

        float waitSafetyTimer = 0f;
        while (animator != null && !animator.GetCurrentAnimatorStateInfo(0).IsName("Roll") && waitSafetyTimer < 0.2f)
        {
            waitSafetyTimer += Time.deltaTime;
            yield return null;
        }

        float timer = 0f;
        while (timer < dodgeDuration)
        {
            timer += Time.deltaTime;
            float progress = timer / dodgeDuration;

            float speedMultiplier = Mathf.Sin(progress * Mathf.PI);
            float currentDodgeSpeed = dodgeSpeed * speedMultiplier;

            if (agent != null && agent.isOnNavMesh)
                agent.Move(dodgeDir * currentDodgeSpeed * Time.deltaTime);
            else
                transform.position += dodgeDir * currentDodgeSpeed * Time.deltaTime;

            yield return null;
        }

        isPerformingAction = false;
        attackTimer = attackInterval;
    }

    private void OnDrawGizmosSelected()
    {
        if (areaAttack != null)
        {
            Gizmos.color = Color.yellow;
            Transform origin = (areaAttack.areaPoint != null) ? areaAttack.areaPoint : transform;
            Gizmos.DrawWireSphere(origin.position, areaAttack.radius);
        }

        if (eclipseMeteor != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, eclipseMeteor.explosionRadius);
        }
    }
}
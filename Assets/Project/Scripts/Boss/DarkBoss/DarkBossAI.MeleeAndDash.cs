using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public partial class DarkBossAI : MonoBehaviour
{
    [Header("武器コライダー（第1形態：右手 / 第2形態：大剣）")]
    public BossWeaponHitbox phase1WeaponHitbox;
    public BossWeaponHitbox phase2WeaponHitbox;

    private BossWeaponHitbox ActiveWeaponHitbox => isPhase2 ? phase2WeaponHitbox : phase1WeaponHitbox;

    // ==========================================
    // 近接攻撃（通常・強攻撃・判定共通処理）
    // ==========================================
    public void AE_MeleeHit()
    {
        float dmg = (currentAttack == AttackCategory.MeleeHeavy) ? meleeAttack.heavyDamage : meleeAttack.damage;
        if (ActiveWeaponHitbox != null)
        {
            StartCoroutine(SwingWeaponWindow(dmg, 0.35f));
        }
        else
        {
            PerformMeleeHitCheck(dmg);
        }
    }

    private IEnumerator SwingWeaponWindow(float damage, float activeDuration)
    {
        var hb = ActiveWeaponHitbox;
        if (hb != null)
        {
            hb.EnableHitbox(damage);
            yield return new WaitForSeconds(activeDuration);
            hb.DisableHitbox();
        }
        else
        {
            PerformMeleeHitCheck(damage);
            yield return new WaitForSeconds(activeDuration);
        }
    }

    private void ForceDisableWeaponHitbox()
    {
        if (phase1WeaponHitbox != null) phase1WeaponHitbox.DisableHitbox();
        if (phase2WeaponHitbox != null) phase2WeaponHitbox.DisableHitbox();
    }

    private void PerformMeleeHitCheck(float dmg)
    {
        if (player == null || playerController == null) return;
        float dist = Vector3.Distance(transform.position, player.position);
        float reachBonus = isPhase2 ? 2.2f : 1.5f;
        if (dist <= meleeAttack.attackRange + reachBonus)
        {
            Vector3 dirToPlayer = (player.position - transform.position).normalized;
            dirToPlayer.y = 0f;
            float angle = Vector3.Angle(transform.forward, dirToPlayer);
            float maxAngle = isPhase2 ? 75f : 60f;
            if (angle > maxAngle) return;

            Vector3 originPos = transform.position + Vector3.up * 1.0f;
            Vector3 targetPos = player.position + Vector3.up * 1.0f;
            Vector3 dir = (targetPos - originPos).normalized;
            float checkDist = Vector3.Distance(originPos, targetPos);

            if (Physics.Raycast(originPos, dir, out RaycastHit hit, checkDist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (!hit.collider.CompareTag("Player")) return;
            }

            playerController.TakeDamage(dmg);
        }
    }

    // ==========================================
    // 連続コンボ斬撃（第2形態は大剣3.5秒フル連撃 / 確率で演舞へ派生）
    // ==========================================
    private IEnumerator MeleeComboRoutine()
    {
        // ★ 第2形態（アルトリウス化）
        if (isPhase2)
        {
            if (Random.value < 0.45f)
            {
                yield return StartCoroutine(SwordDanceRoutine());
                yield break;
            }

            if (player == null)
            {
                ForceDisableWeaponHitbox();
                yield break;
            }
            LookAtPlayer();

            if (animator != null)
            {
                animator.ResetTrigger("Attack");
                animator.SetTrigger("Attack");
            }

            float[] hitTimings = { 0.45f, 1.25f, 2.15f };
            float elapsed = 0f;

            for (int i = 0; i < hitTimings.Length; i++)
            {
                while (elapsed < hitTimings[i] - 0.15f)
                {
                    elapsed += Time.deltaTime;
                    if (player != null)
                    {
                        Vector3 dir = (player.position - transform.position);
                        dir.y = 0f;
                        if (dir.sqrMagnitude > 0.01f)
                        {
                            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 8f);
                        }
                    }
                    yield return null;
                }

                float stepDuration = 0.15f;
                float stepTimer = 0f;
                Vector3 stepDir = transform.forward;
                while (stepTimer < stepDuration)
                {
                    float dt = Time.deltaTime;
                    stepTimer += dt;
                    elapsed += dt;
                    float moveStep = ((comboMelee.stepForwardDistance * 1.1f) / stepDuration) * dt;
                    if (agent != null && agent.isOnNavMesh)
                        agent.Move(stepDir * moveStep);
                    else
                        transform.position += stepDir * moveStep;
                    yield return null;
                }

                float dmg = (i == hitTimings.Length - 1) ? comboMelee.damagePerHit * 1.5f : comboMelee.damagePerHit;
                float swingDur = 0.35f;
                yield return StartCoroutine(SwingWeaponWindow(dmg, swingDur));
                elapsed += swingDur;
            }

            ForceDisableWeaponHitbox();

            while (elapsed < 3.35f)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
            yield break;
        }

        // ★ 第1形態（スケルトン）
        for (int i = 0; i < comboMelee.hitCount; i++)
        {
            if (player == null)
            {
                ForceDisableWeaponHitbox();
                yield break;
            }

            LookAtPlayer();

            if (animator != null)
            {
                if (i == comboMelee.hitCount - 1)
                    animator.SetTrigger("HeavyAttack");
                else
                    animator.SetTrigger("Attack");
            }

            float stepTimer = 0f;
            float stepDuration = 0.2f;
            Vector3 stepDir = transform.forward;
            while (stepTimer < stepDuration)
            {
                stepTimer += Time.deltaTime;
                float moveStep = (comboMelee.stepForwardDistance / stepDuration) * Time.deltaTime;
                if (agent != null && agent.isOnNavMesh)
                    agent.Move(stepDir * moveStep);
                else
                    transform.position += stepDir * moveStep;
                yield return null;
            }

            yield return new WaitForSeconds(0.15f);

            float dmg = (i == comboMelee.hitCount - 1) ? comboMelee.damagePerHit * 1.4f : comboMelee.damagePerHit;
            if (ActiveWeaponHitbox != null)
            {
                yield return StartCoroutine(SwingWeaponWindow(dmg, 0.35f));
            }
            else
            {
                yield return new WaitForSeconds(0.05f);
                PerformMeleeHitCheck(dmg);
            }

            yield return new WaitForSeconds(comboMelee.hitInterval);
        }

        ForceDisableWeaponHitbox();
        yield return new WaitForSeconds(0.5f);
    }

    // ==========================================
    // 放物線ジャンプ移動の共通ヘルパー（高跳び回転兜割り用）
    // ==========================================
    private IEnumerator PerformArcJump(Vector3 startPos, Vector3 dir, float distance, float height, float duration)
    {
        bool hadAgent = (agent != null && agent.enabled);
        if (hadAgent) agent.enabled = false;

        float timer = 0f;
        while (timer < duration)
        {
            timer += Time.deltaTime;
            float progress = Mathf.Clamp01(timer / duration);

            float horizDist = distance * Mathf.SmoothStep(0f, 1f, progress);
            float vertOffset = Mathf.Sin(progress * Mathf.PI) * height;

            Vector3 nextPos = startPos + dir * horizDist;
            nextPos.y = startPos.y + vertOffset;
            transform.position = nextPos;

            yield return null;
        }

        Vector3 landPos = startPos + dir * distance;
        landPos.y = startPos.y;
        transform.position = landPos;

        if (hadAgent)
        {
            agent.enabled = true;
            if (agent.isOnNavMesh) agent.Warp(landPos);
        }
    }

    // ==========================================
    // アルトリウス流・連続剣舞（演舞）
    // ==========================================
    private IEnumerator SwordDanceRoutine()
    {
        if (player == null)
        {
            ForceDisableWeaponHitbox();
            yield break;
        }

        // 1.【初動】前転ステップで懐へ飛び込み
        LookAtPlayer();
        if (animator != null)
        {
            animator.ResetTrigger("Roll");
            animator.SetTrigger("Roll");
        }

        Vector3 entryDir = (player.position - transform.position);
        entryDir.y = 0f;
        float entryDist = Mathf.Clamp(entryDir.magnitude - 1.5f, 1.0f, 5.5f);
        entryDir = (entryDir.sqrMagnitude > 0.01f) ? entryDir.normalized : transform.forward;

        float dashTime = 0.25f;
        float timer = 0f;
        while (timer < dashTime)
        {
            float dt = Time.deltaTime;
            timer += dt;
            float step = (entryDist / dashTime) * dt;
            if (agent != null && agent.isOnNavMesh)
                agent.Move(entryDir * step);
            else
                transform.position += entryDir * step;
            yield return null;
        }

        // 1撃目：薙ぎ払い
        LookAtPlayer();
        if (animator != null)
        {
            animator.ResetTrigger("Attack");
            animator.SetTrigger("Attack");
        }
        yield return new WaitForSeconds(0.25f);
        yield return StartCoroutine(SwingWeaponWindow(comboMelee.damagePerHit * 0.9f, 0.35f));

        // 2.【二の太刀】左右回り込みステップ＋切り返し
        if (player == null)
        {
            ForceDisableWeaponHitbox();
            yield break;
        }
        LookAtPlayer();
        float sideSign = (Random.value > 0.5f) ? 1f : -1f;
        Vector3 sideStepDir = (transform.right * sideSign + transform.forward * 0.5f).normalized;

        float sideTimer = 0f;
        float sideDuration = 0.22f;
        while (sideTimer < sideDuration)
        {
            float dt = Time.deltaTime;
            sideTimer += dt;
            float move = (3.2f / sideDuration) * dt;
            if (agent != null && agent.isOnNavMesh)
                agent.Move(sideStepDir * move);
            else
                transform.position += sideStepDir * move;
            LookAtPlayer();
            yield return null;
        }

        yield return new WaitForSeconds(0.20f);
        yield return StartCoroutine(SwingWeaponWindow(comboMelee.damagePerHit * 1.05f, 0.35f));

        // 3.【三の太刀】大回転跳躍叩きつけ（高さ2.6mの放物線ジャンプ！）
        if (player == null)
        {
            ForceDisableWeaponHitbox();
            yield break;
        }
        LookAtPlayer();
        if (animator != null)
        {
            animator.ResetTrigger("HeavyAttack");
            animator.SetTrigger("HeavyAttack");
        }

        GameObject vfx = null;
        if (dashAttack.dashVfxPrefab != null)
        {
            vfx = Instantiate(dashAttack.dashVfxPrefab, transform.position + Vector3.up * 0.5f, transform.rotation, transform);
        }

        Vector3 lungeStart = transform.position;
        Vector3 lungeDir = (player.position - lungeStart);
        lungeDir.y = 0f;
        float lungeDist = Mathf.Clamp(lungeDir.magnitude - 1.5f, 0.8f, 4.5f);
        lungeDir = (lungeDir.sqrMagnitude > 0.01f) ? lungeDir.normalized : transform.forward;
        transform.rotation = Quaternion.LookRotation(lungeDir);

        yield return new WaitForSeconds(0.20f);

        if (ActiveWeaponHitbox != null) ActiveWeaponHitbox.EnableHitbox(dashAttack.damage * 1.25f);
        yield return StartCoroutine(PerformArcJump(lungeStart, lungeDir, lungeDist, 2.6f, 0.70f));
        ForceDisableWeaponHitbox();

        if (vfx != null) Destroy(vfx);

        if (ActiveWeaponHitbox == null) PerformMeleeHitCheck(dashAttack.damage * 1.25f);
        AE_AreaImpact();

        // 4.【追加派生：50%の確率でバク転離脱→再回転跳躍叩きつけ】
        if (player != null && Random.value < 0.50f)
        {
            yield return new WaitForSeconds(0.85f);
            LookAtPlayer();

            if (animator != null)
            {
                animator.ResetTrigger("Roll");
                animator.SetTrigger("Roll");
            }

            Vector3 backDir = -transform.forward;
            float backTimer = 0f;
            float backDuration = 0.25f;
            while (backTimer < backDuration)
            {
                float dt = Time.deltaTime;
                backTimer += dt;
                float step = (3.5f / backDuration) * dt;
                if (agent != null && agent.isOnNavMesh)
                    agent.Move(backDir * step);
                else
                    transform.position += backDir * step;
                yield return null;
            }

            LookAtPlayer();
            if (animator != null)
            {
                animator.ResetTrigger("HeavyAttack");
                animator.SetTrigger("HeavyAttack");
            }

            Vector3 followStart = transform.position;
            Vector3 followDir = (player.position - followStart);
            followDir.y = 0f;
            float followDist = Mathf.Clamp(followDir.magnitude - 1.5f, 1.0f, 5.5f);
            followDir = (followDir.sqrMagnitude > 0.01f) ? followDir.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(followDir);

            yield return new WaitForSeconds(0.20f);

            if (ActiveWeaponHitbox != null) ActiveWeaponHitbox.EnableHitbox(dashAttack.damage * 1.2f);
            yield return StartCoroutine(PerformArcJump(followStart, followDir, followDist, 2.8f, 0.70f));
            ForceDisableWeaponHitbox();

            if (ActiveWeaponHitbox == null) PerformMeleeHitCheck(dashAttack.damage * 1.2f);
            AE_AreaImpact();
        }

        ForceDisableWeaponHitbox();
        yield return new WaitForSeconds(0.95f);
    }

    // ==========================================
    // 高速突進 / 第2形態：アルトリウス流・高跳び回転兜割り（獅子の舞）
    // ==========================================
    private IEnumerator DashAttackRoutine()
    {
        // ★ 第2形態（アルトリウス化）：高さ3.2mの放物線回転跳躍叩きつけ
        if (isPhase2)
        {
            int maxFlips = (Random.value < 0.50f) ? 2 : 1;

            for (int flip = 0; flip < maxFlips; flip++)
            {
                if (player == null)
                {
                    ForceDisableWeaponHitbox();
                    yield break;
                }
                LookAtPlayer();

                if (animator != null)
                {
                    animator.ResetTrigger("HeavyAttack");
                    animator.SetTrigger("HeavyAttack");
                }

                GameObject vfx = null;
                if (dashAttack.dashVfxPrefab != null)
                {
                    vfx = Instantiate(dashAttack.dashVfxPrefab, transform.position + Vector3.up * 0.5f, transform.rotation, transform);
                }

                Vector3 jumpStartPos = transform.position;
                Vector3 toPlayer = player.position - jumpStartPos;
                toPlayer.y = 0f;
                float jumpDistance = Mathf.Clamp(toPlayer.magnitude - 1.6f, 1.0f, dashAttack.maxRange);
                Vector3 jumpDir = (toPlayer.sqrMagnitude > 0.01f) ? toPlayer.normalized : transform.forward;
                transform.rotation = Quaternion.LookRotation(jumpDir);

                if (Physics.Raycast(jumpStartPos + Vector3.up * 0.8f, jumpDir, out RaycastHit wallHit, jumpDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    if (!wallHit.collider.CompareTag("Player"))
                    {
                        jumpDistance = Mathf.Max(0.5f, wallHit.distance - 0.8f);
                    }
                }

                // 1. 0.20秒：踏み切り予備動作
                float windupTimer = 0f;
                while (windupTimer < 0.20f)
                {
                    windupTimer += Time.deltaTime;
                    LookAtPlayer();
                    jumpDir = transform.forward;
                    yield return null;
                }

                // 2. 0.70秒：高さ3.2mまで高く跳躍して縦回転叩きつけ！（落下中の剣に判定発生）
                if (ActiveWeaponHitbox != null) ActiveWeaponHitbox.EnableHitbox(dashAttack.damage * 1.15f);
                yield return StartCoroutine(PerformArcJump(jumpStartPos, jumpDir, jumpDistance, 3.2f, 0.70f));
                ForceDisableWeaponHitbox();

                if (vfx != null) Destroy(vfx);

                // 3. 着地瞬間に衝撃波発生
                if (ActiveWeaponHitbox == null) PerformMeleeHitCheck(dashAttack.damage * 1.15f);
                AE_AreaImpact();

                // 4. 構え直し余韻
                if (flip < maxFlips - 1)
                {
                    yield return new WaitForSeconds(0.85f);
                }
                else
                {
                    yield return new WaitForSeconds(0.95f);
                }
            }

            ForceDisableWeaponHitbox();
            yield break;
        }

        // ==========================================
        // ★ 第1形態（スケルトン）：従来の地上高速突進
        // ==========================================
        LookAtPlayer();

        if (animator != null)
        {
            animator.SetTrigger("HeavyAttack");
        }

        GameObject p1Vfx = null;
        if (dashAttack.dashVfxPrefab != null)
        {
            p1Vfx = Instantiate(dashAttack.dashVfxPrefab, transform.position + Vector3.up * 0.5f, transform.rotation, transform);
        }

        GameObject p1LineObj = null;
        LineRenderer p1LineRenderer = null;
        if (dashAttack.showTelegraphLine)
        {
            p1LineObj = new GameObject("DashTelegraphLine");
            p1LineObj.transform.SetParent(transform);
            p1LineRenderer = p1LineObj.AddComponent<LineRenderer>();
            p1LineRenderer.positionCount = 2;
            p1LineRenderer.startWidth = dashAttack.lineWidth;
            p1LineRenderer.endWidth = dashAttack.lineWidth;
            p1LineRenderer.useWorldSpace = true;
            p1LineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            p1LineRenderer.receiveShadows = false;
            p1LineRenderer.alignment = LineAlignment.TransformZ;
            p1LineObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            Shader lineShader = Shader.Find("Sprites/Default");
            if (lineShader != null)
            {
                p1LineRenderer.material = new Material(lineShader);
            }
            p1LineRenderer.startColor = dashAttack.aimingLineColor;
            p1LineRenderer.endColor = dashAttack.aimingLineColor;
        }

        float maxDashDistance = dashAttack.dashSpeed * dashAttack.dashDuration;

        float chargeTimer = 0f;
        while (chargeTimer < dashAttack.chargeTime)
        {
            chargeTimer += Time.deltaTime;
            bool isLocked = chargeTimer >= dashAttack.chargeTime * 0.75f;

            if (!isLocked)
            {
                LookAtPlayer();
            }

            if (p1LineRenderer != null)
            {
                Vector3 startPos = transform.position + Vector3.up * 0.08f;
                Vector3 dir = transform.forward;
                dir.y = 0f;
                dir.Normalize();

                float actualDist = maxDashDistance;
                if (Physics.Raycast(transform.position + Vector3.up * 0.8f, dir, out RaycastHit wallHit, maxDashDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    if (!wallHit.collider.CompareTag("Player"))
                    {
                        actualDist = wallHit.distance;
                    }
                }

                p1LineRenderer.SetPosition(0, startPos);
                p1LineRenderer.SetPosition(1, startPos + dir * actualDist);

                Color lineCol = isLocked ? dashAttack.lockedLineColor : dashAttack.aimingLineColor;
                p1LineRenderer.startColor = lineCol;
                p1LineRenderer.endColor = lineCol;
            }

            yield return null;
        }

        if (p1LineObj != null) Destroy(p1LineObj);

        Vector3 dashDir = transform.forward;
        dashDir.y = 0f;
        dashDir.Normalize();

        if (animator != null) animator.SetFloat("Speed", 1.0f);

        float dashTimer = 0f;
        bool hasHitPlayer = false;

        while (dashTimer < dashAttack.dashDuration)
        {
            dashTimer += Time.deltaTime;
            Vector3 moveDelta = dashDir * dashAttack.dashSpeed * Time.deltaTime;

            if (agent != null && agent.isOnNavMesh)
                agent.Move(moveDelta);
            else
                transform.position += moveDelta;

            if (!hasHitPlayer && player != null && playerController != null)
            {
                float dist = Vector3.Distance(transform.position + Vector3.up * 1.0f, player.position + Vector3.up * 1.0f);
                if (dist <= dashAttack.hitRadius)
                {
                    hasHitPlayer = true;
                    playerController.TakeDamage(dashAttack.damage);
                }
            }

            yield return null;
        }

        if (animator != null) animator.SetFloat("Speed", 0f);
        if (p1Vfx != null) Destroy(p1Vfx);

        yield return new WaitForSeconds(0.9f);
    }

    // ==========================================
    // ミニオン召喚
    // ==========================================
    private int GetAliveMinionCount()
    {
        spawnedMinions.RemoveAll(m => m == null);
        return spawnedMinions.Count;
    }

    private IEnumerator SummonMinionsRoutine()
    {
        LookAtPlayer();

        if (animator != null) animator.SetTrigger("RangedAttack");

        GameObject bossVfx = null;
        if (summonAttack.summonVfxPrefab != null)
        {
            bossVfx = Instantiate(summonAttack.summonVfxPrefab, transform.position + Vector3.up * 0.1f, Quaternion.identity);
        }

        yield return new WaitForSeconds(summonAttack.castTime);

        if (bossVfx != null) Destroy(bossVfx);

        int aliveCount = GetAliveMinionCount();
        int canSpawnCount = Mathf.Min(summonAttack.summonCount, summonAttack.maxAliveMinions - aliveCount);

        for (int i = 0; i < canSpawnCount; i++)
        {
            float angle = (canSpawnCount == 1) ? 0f : Mathf.Lerp(-60f, 60f, (float)i / (canSpawnCount - 1));
            Vector3 offsetDir = Quaternion.Euler(0f, angle, 0f) * transform.forward;
            Vector3 desiredPos = transform.position + offsetDir * summonAttack.spawnRadius;

            Vector3 finalSpawnPos = desiredPos;
            if (NavMesh.SamplePosition(desiredPos, out NavMeshHit navHit, 3.0f, NavMesh.AllAreas))
            {
                finalSpawnPos = navHit.position;
            }

            if (summonAttack.summonVfxPrefab != null)
            {
                GameObject spawnVfx = Instantiate(summonAttack.summonVfxPrefab, finalSpawnPos + Vector3.up * 0.1f, Quaternion.identity);
                Destroy(spawnVfx, 2.0f);
            }

            GameObject minion = Instantiate(summonAttack.minionPrefab, finalSpawnPos, transform.rotation);
            spawnedMinions.Add(minion);
        }

        yield return new WaitForSeconds(0.6f);
    }

    private void OnDestroy()
    {
        ForceDisableWeaponHitbox();
        foreach (var minion in spawnedMinions)
        {
            if (minion != null) Destroy(minion);
        }
        spawnedMinions.Clear();
    }
}
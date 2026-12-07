using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class PlayerController : MonoBehaviour
{
    // ==========================================
    // 1. 移動・ダッシュ設定
    // ==========================================
    [Header("=== 1. 移動・ダッシュ設定 ===")]
    [Tooltip("通常移動（歩き）のスピード")]
    public float walkSpeed = 6f;
    [Tooltip("ダッシュ時のスピード")]
    public float sprintSpeed = 10f;
    [Tooltip("回転の補間スピード")]
    public float rotationSpeed = 10f;

    [Space(5)]
    [Tooltip("このY座標（高さ）以下に落ちたら即死（デフォルト: -15m）")]
    public float fallDeathY = -15f;

    // ==========================================
    // 2. HP・回復（エスト瓶）設定
    // ==========================================
    [Header("=== 2. HP・回復設定 ===")]
    public float maxHealth = 100f;
    [HideInInspector] public float currentHealth;

    [Space(5)]
    [Tooltip("HPポーションの所持数（デフォルト: 4個）")]
    public int hpEstusCount = 4;
    [Tooltip("1回あたりのHP回復量")]
    public float healAmount = 40f;

    [Space(5)]
    [Tooltip("FPポーションの所持数（デフォルト: 3個）")]
    public int fpEstusCount = 3;
    [Tooltip("1回あたりのFP回復量")]
    public float fpHealAmount = 40f;

    [HideInInspector] public int currentHpEstusCount;
    [HideInInspector] public int currentFpEstusCount;

    public int currentEstusCount => currentHpEstusCount;
    public int maxEstusCount => hpEstusCount;

    // ==========================================
    // 3. スタミナ設定
    // ==========================================
    [Header("=== 3. スタミナ設定 ===")]
    public float maxStamina = 100f;
    [HideInInspector] public float currentStamina;
    [Tooltip("ダッシュ中の1秒あたりの消費スタミナ")]
    public float staminaDrainRate = 25f;
    [Tooltip("自動回復時の1秒あたりの回復量")]
    public float staminaRegenRate = 15f;
    [Tooltip("スタミナ消費アクション後、回復が始まるまでの待ち時間（秒）")]
    public float regenDelay = 1.0f;

    // ==========================================
    // 3-2. 魔法（FP）設定
    // ==========================================
    [Header("=== 3-2. 魔法（FP）設定 ===")]
    public float maxFp = 100f;
    [HideInInspector] public float currentFp;
    [Tooltip("魔法1発あたりの消費FP")]
    public float spellFpCost = 25f;
    [Tooltip("魔法1発あたりの消費スタミナ")]
    public float spellStaminaCost = 15f;

    [Tooltip("発射する魔法弾プレハブ")]
    public GameObject spellPrefab;
    [Tooltip("魔法の発生位置（手や杖の先端）")]
    public Transform spellSpawnPoint;
    [Tooltip("魔法弾の飛行スピード")]
    public float spellSpeed = 15f;

    [Tooltip("FP表示用のUIスライダー")]
    public Slider fpSlider;

    private bool isCasting = false;
    private bool isDrinking = false;

    // ==========================================
    // 4. 攻撃・コンボ・手応え演出設定
    // ==========================================
    [System.Serializable]
    public class ComboSettings
    {
        [Tooltip("攻撃開始から当たり判定が発生するまでの前隙（秒）")]
        public float hitDelay = 0.1f;
        [Tooltip("全体モーション時間（秒）")]
        public float duration = 0.6f;
        [Tooltip("攻撃の中心となる前方オフセット")]
        public float attackOffset = 1.2f;
    }

    [Header("=== 4. 攻撃・コンボ設定 ===")]
    [Tooltip("1ヒットあたりの攻撃力")]
    public float attackDamage = 25f;
    [Tooltip("攻撃1回あたりの消費スタミナ")]
    public float attackStaminaCost = 20f;
    [Tooltip("攻撃判定の半径")]
    public float attackRadius = 1.5f;

    [Tooltip("コンボ毎の個別タイミング設定（1段目, 2段目, 3段目）")]
    [SerializeField] private ComboSettings[] comboList = new ComboSettings[3];

    [Header("=== 4-2. 攻撃の手応え（SE・エフェクト・ヒットストップ） ===")]
    [Tooltip("剣の素振り音（SE）")]
    public AudioClip swingSe;
    [Tooltip("攻撃が敵に当たった時の音（SE）")]
    public AudioClip hitSe;
    [Range(0f, 1f)] public float seVolume = 0.7f;
    [Tooltip("攻撃命中時に出す火花・斬撃エフェクトプレハブ")]
    public GameObject hitEffectPrefab;
    [Tooltip("ヒットストップの長さ（秒。0で無効）")]
    public float hitStopDuration = 0.05f;

    [Header("=== 4-3. ポーション回復演出（SE・エフェクト） ===")]
    [Tooltip("ポーションを飲む・回復する音（SE）")]
    public AudioClip healSe;
    [Tooltip("HP回復時にプレイヤーの足元・体に出すエフェクトプレハブ")]
    public GameObject hpHealEffectPrefab;
    [Tooltip("FP回復時に出すエフェクトプレハブ（空欄ならHPと同じものを使用）")]
    public GameObject fpHealEffectPrefab;

    [HideInInspector] public bool isAttacking = false;
    private int comboStep = 0;
    private bool canQueueNextCombo = false;
    private bool isNextComboQueued = false;
    private AudioSource seAudioSource;
    private Coroutine hitStopCoroutine;

    // ==========================================
    // 5. 回避（ローリング）・ジャンプ・ダウン設定
    // ==========================================
    [Header("=== 5. 回避・ジャンプ・ダウン設定 ===")]
    [Tooltip("ローリング時の移動スピード")]
    public float rollSpeed = 10f;
    [Tooltip("ローリング全体の動作時間（秒）")]
    public float rollDuration = 0.6f;
    [Tooltip("無敵時間（秒）")]
    public float invincibleDuration = 0.3f;
    [Tooltip("ローリングの消費スタミナ")]
    public float rollStaminaCost = 20f;

    [Space(5)]
    [Tooltip("ジャンプの高さ")]
    public float jumpHeight = 1.5f;
    [Tooltip("ジャンプの消費スタミナ")]
    public float jumpStaminaCost = 20f;
    [Tooltip("重力の強さ")]
    public float gravity = -19.62f;

    [Space(5)]
    [Tooltip("吹っ飛びダウンが発生するダメージの閾値")]
    public float knockdownDamageThreshold = 30f;
    [Tooltip("ダウン開始から起き上がり完了までの完全不能時間（秒）")]
    public float knockdownDuration = 3.0f;

    [HideInInspector] public bool isRolling = false;
    [HideInInspector] public bool isInvincible = false;
    [HideInInspector] public bool isKnockedDown = false;
    private bool isDead = false;
    private Vector3 rollDirection;

    // ==========================================
    // 6. UI & コンポーネント参照
    // ==========================================
    [Header("=== 6. UI & 参照設定 ===")]
    public Slider healthSlider;
    public Slider staminaSlider;
    public TextMeshProUGUI estusText;
    [Tooltip("基準とするメインカメラのTransform")]
    public Transform cameraTransform;

    private CharacterController controller;
    private Vector3 velocity;
    private Animator animator;
    private float regenTimer = 0f;
    private bool isSprinting = false;

    // ステータス振り分けの基礎値保存用
    private float baseMaxHealth = -1f;
    private float baseMaxFp = -1f;
    private float baseMaxStamina = -1f;
    private float baseAttackDamage = -1f;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();

        seAudioSource = GetComponent<AudioSource>();
        if (seAudioSource == null)
        {
            seAudioSource = gameObject.AddComponent<AudioSource>();
            seAudioSource.playOnAwake = false;
        }

        if (healthSlider == null)
        {
            GameObject hpObj = GameObject.Find("HPBar");
            if (hpObj != null) healthSlider = hpObj.GetComponent<Slider>();
        }

        if (staminaSlider == null)
        {
            GameObject stObj = GameObject.Find("StaminaBar");
            if (stObj != null) staminaSlider = stObj.GetComponent<Slider>();
        }

        if (estusText == null)
        {
            GameObject estusObj = GameObject.Find("Potion");
            if (estusObj != null) estusText = estusObj.GetComponent<TMPro.TextMeshProUGUI>();
        }

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        // ステータス振り分けボーナスを反映して各ゲージ・攻撃力を初期化
        ApplyAllocatedStats();

        isDead = false;
    }

    public void ApplyAllocatedStats()
    {
        // 初回のみInspector設定の基礎値を保存
        if (baseMaxHealth < 0f)
        {
            baseMaxHealth = maxHealth;
            baseMaxFp = maxFp;
            baseMaxStamina = maxStamina;
            baseAttackDamage = attackDamage;
        }

        maxHealth = baseMaxHealth + PlayerStatsData.BonusHP;
        maxFp = baseMaxFp + PlayerStatsData.BonusFP;
        maxStamina = baseMaxStamina + PlayerStatsData.BonusStamina;
        attackDamage = baseAttackDamage + PlayerStatsData.BonusAttack;

        currentHealth = maxHealth;
        UpdateHealthUI();

        currentHpEstusCount = hpEstusCount;
        currentFpEstusCount = fpEstusCount;
        UpdateEstusUI();

        currentStamina = maxStamina;
        if (staminaSlider != null)
        {
            staminaSlider.maxValue = maxStamina;
            staminaSlider.value = currentStamina;
        }

        currentFp = maxFp;
        if (fpSlider == null)
        {
            GameObject fpObj = GameObject.Find("FPBar");
            if (fpObj != null) fpSlider = fpObj.GetComponent<Slider>();
        }
        if (fpSlider != null)
        {
            fpSlider.maxValue = maxFp;
            fpSlider.value = currentFp;
        }
    }

    void Update()
    {
        // 落下死チェック（ローリング無敵中でも確実に死亡させる）
        if (!isDead && transform.position.y < fallDeathY)
        {
            currentHealth = 0f;
            UpdateHealthUI();
            Die();
            return;
        }

        if (TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialOpen()) return;

        // ★ ダウン中の完全入力・移動ブロック（倒れている～起き上がるまで一切のキー操作を無効化）
        if (isKnockedDown)
        {
            if (animator != null) animator.SetFloat("Speed", 0f);

            if (controller.isGrounded && velocity.y < 0)
            {
                velocity.y = -2f;
            }

            velocity.y += gravity * Time.deltaTime;
            controller.Move(velocity * Time.deltaTime);

            if (currentStamina < maxStamina)
            {
                currentStamina += staminaRegenRate * Time.deltaTime;
                currentStamina = Mathf.Min(currentStamina, maxStamina);

                if (staminaSlider != null)
                {
                    staminaSlider.value = currentStamina;
                }
            }

            return; // ★一切のキー入力判定・移動処理を行わずここで完全遮断
        }

        bool isGrounded = controller.isGrounded;
        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }

        // 1. 回避中ガード
        if (isRolling)
        {
            Vector3 rollMove = rollDirection * rollSpeed;
            velocity.y += gravity * Time.deltaTime;
            rollMove.y = velocity.y;

            controller.Move(rollMove * Time.deltaTime);
            return;
        }

        // 2. 魔法詠唱中ガード
        if (isCasting)
        {
            if (animator != null) animator.SetFloat("Speed", 0f);

            velocity.y += gravity * Time.deltaTime;
            controller.Move(velocity * Time.deltaTime);
            return;
        }

        // 3. ポーション飲むモーション中ガード
        if (isDrinking)
        {
            if (animator != null) animator.SetFloat("Speed", 0f);

            velocity.y += gravity * Time.deltaTime;
            controller.Move(velocity * Time.deltaTime);
            return;
        }

        // 4. 攻撃中の処理
        if (isAttacking)
        {
            if (animator != null) animator.SetFloat("Speed", 0f);

            bool clickingUI = UnityEngine.EventSystems.EventSystem.current != null &&
                              UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
            if (!clickingUI && GameInput.AttackDown && canQueueNextCombo)
            {
                if (currentStamina >= attackStaminaCost)
                {
                    isNextComboQueued = true;
                }
            }

            velocity.y += gravity * Time.deltaTime;
            controller.Move(velocity * Time.deltaTime);
            return;
        }

        // --- 5. 入力取得とアクション判定 ---
        Vector2 moveInput = GameInput.Move;
        float h = moveInput.x;
        float v = moveInput.y;
        Vector3 dir = new Vector3(h, 0, v).normalized;

        bool isClickingUI = UnityEngine.EventSystems.EventSystem.current != null &&
                            UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();

        // 通常攻撃（左クリック OR RB/R1）
        if (!isClickingUI && GameInput.AttackDown && currentStamina >= attackStaminaCost && !isAttacking && !isCasting && !isDrinking)
        {
            StartCoroutine(AttackRoutine());
        }

        // 魔法発射（右クリック OR LB/L1）
        if (!isClickingUI && GameInput.SpellDown && !isAttacking && !isCasting && !isRolling && !isDrinking)
        {
            if (currentFp >= spellFpCost && currentStamina >= spellStaminaCost)
            {
                StartCoroutine(CastSpellRoutine());
            }
        }

        // ジャンプ中の攻撃判定
        if (!isGrounded && !isClickingUI && !isAttacking && !isCasting && !isDrinking)
        {
            if (GameInput.AttackDown && currentStamina >= attackStaminaCost)
            {
                StartCoroutine(JumpAttackRoutine());
            }
            else if (GameInput.SpellDown && currentFp >= spellFpCost && currentStamina >= spellStaminaCost)
            {
                StartCoroutine(CastSpellRoutine());
            }
        }

        // 回避入力判定（Left Ctrl OR B/○ボタン）
        if (GameInput.RollDown && dir.magnitude >= 0.1f && currentStamina >= rollStaminaCost && !isAttacking && !isCasting && !isDrinking)
        {
            isRolling = true;
            StartCoroutine(RollRoutine(dir));
            return;
        }

        // HPポーション使用（R/E OR X/□ボタン）
        if (GameInput.HpPotionDown && !isDrinking && !isRolling && !isAttacking && !isCasting)
        {
            StartCoroutine(UseHpEstusRoutine());
        }

        // FPポーション使用（F/Q OR Y/△ボタン）
        if (GameInput.FpPotionDown && !isDrinking && !isRolling && !isAttacking && !isCasting)
        {
            StartCoroutine(UseFpEstusRoutine());
        }

        // ダッシュ（Left Shift OR B/○長押し / L3）
        bool wantsToSprint = GameInput.SprintHeld;
        if (wantsToSprint && dir.magnitude >= 0.1f && currentStamina > 0f)
        {
            isSprinting = true;
            currentStamina -= staminaDrainRate * Time.deltaTime;
            currentStamina = Mathf.Max(currentStamina, 0f);
            regenTimer = regenDelay;
        }
        else
        {
            isSprinting = false;
        }

        // ジャンプ（Space OR A/×ボタン）
        if (GameInput.JumpDown && isGrounded && currentStamina >= jumpStaminaCost && !isDrinking)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            currentStamina -= jumpStaminaCost;
            regenTimer = regenDelay;
        }

        // --- 6. 移動・回転計算 ---
        Vector3 moveVelocity = Vector3.zero;
        float currentSpeed = isSprinting ? sprintSpeed : walkSpeed;

        if (dir.magnitude >= 0.1f && !isAttacking && !isCasting && !isDrinking)
        {
            float targetAngle = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg + cameraTransform.eulerAngles.y;
            Vector3 moveDir = Quaternion.Euler(0f, targetAngle, 0f) * Vector3.forward;

            moveVelocity = moveDir.normalized * currentSpeed;

            Quaternion targetRotation = Quaternion.Euler(0f, targetAngle, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);

            if (animator != null)
            {
                float animSpeed = isSprinting ? 1.0f : 0.5f;
                animator.SetFloat("Speed", animSpeed);
            }
        }
        else
        {
            // ★ WASD入力をやめた時は確実に Speed を 0 にリセットして Idle へ戻す
            if (animator != null && !isCasting && !isDrinking && !isAttacking && !isKnockedDown)
            {
                animator.SetFloat("Speed", 0f);
            }
        }

        if (!isSprinting && !isAttacking && !isCasting && !isDrinking)
        {
            if (regenTimer > 0f)
            {
                regenTimer -= Time.deltaTime;
            }
            else if (currentStamina < maxStamina)
            {
                currentStamina += staminaRegenRate * Time.deltaTime;
                currentStamina = Mathf.Min(currentStamina, maxStamina);
            }
        }

        if (staminaSlider != null)
        {
            staminaSlider.value = currentStamina;
        }

        // --- 7. 重力加算とMove実行 ---
        velocity.y += gravity * Time.deltaTime;

        Vector3 finalMove = moveVelocity;
        finalMove.y = velocity.y;

        controller.Move(finalMove * Time.deltaTime);
    }

    private IEnumerator RollRoutine(Vector3 inputDir)
    {
        currentStamina -= rollStaminaCost;
        regenTimer = regenDelay;

        // ★ 1. まず入力方向からカメラ基準の進行方向を計算
        if (inputDir.magnitude >= 0.1f)
        {
            float targetAngle = Mathf.Atan2(inputDir.x, inputDir.z) * Mathf.Rad2Deg + cameraTransform.eulerAngles.y;
            rollDirection = Quaternion.Euler(0f, targetAngle, 0f) * Vector3.forward;
        }
        else
        {
            rollDirection = transform.forward;
        }

        // ★ 2. アニメーションを再生する前に、プレイヤーの向きを入力方向へ即座に向ける
        if (rollDirection != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(rollDirection);
        }

        // ★ 3. 向きが確定してからアニメーショントリガーを発火
        if (animator != null)
        {
            animator.SetTrigger("Roll");
        }

        isInvincible = true;

        float timer = 0f;

        while (timer < rollDuration)
        {
            timer += Time.deltaTime;
            float progress = timer / rollDuration;

            if (timer >= invincibleDuration)
            {
                isInvincible = false;
            }

            float speedMultiplier = Mathf.Lerp(1.5f, 0.3f, progress);
            rollSpeed = sprintSpeed * speedMultiplier;

            yield return null;
        }

        isRolling = false;
        isInvincible = false;

        if (animator != null)
        {
            animator.ResetTrigger("Roll");
        }
    }

    private IEnumerator AttackRoutine()
    {
        isAttacking = true;
        comboStep = 1;

        while (comboStep <= comboList.Length)
        {
            currentStamina -= attackStaminaCost;
            currentStamina = Mathf.Max(currentStamina, 0f);
            regenTimer = regenDelay;

            canQueueNextCombo = false;
            isNextComboQueued = false;

            ComboSettings currentCombo = comboList[comboStep - 1];

            if (animator != null)
            {
                animator.SetInteger("ComboStep", comboStep);

                if (comboStep == 1)
                {
                    animator.SetTrigger("Attack");
                }
            }

            // 剣の素振りSE再生
            PlayAttackSE(swingSe, 0.95f, 1.08f);

            if (currentCombo.hitDelay > 0f)
            {
                yield return new WaitForSeconds(currentCombo.hitDelay);
            }

            canQueueNextCombo = true;

            float activeDuration = Mathf.Max(0.01f, currentCombo.duration - currentCombo.hitDelay);
            float timer = 0f;
            HashSet<Collider> hitList = new HashSet<Collider>();

            while (timer < activeDuration)
            {
                timer += Time.deltaTime;
                CheckHitContinuous(currentCombo, hitList);
                yield return null;
            }

            canQueueNextCombo = false;

            if (isNextComboQueued && comboStep < comboList.Length)
            {
                comboStep++;
            }
            else
            {
                break;
            }
        }

        comboStep = 0;
        canQueueNextCombo = false;
        isNextComboQueued = false;

        if (animator != null)
        {
            animator.SetInteger("ComboStep", 0);
            animator.ResetTrigger("Attack");
        }

        yield return new WaitForSeconds(0.1f);
        isAttacking = false;
    }

    private IEnumerator CastSpellRoutine()
    {
        isCasting = true;

        currentFp -= spellFpCost;
        currentStamina -= spellStaminaCost;
        regenTimer = regenDelay;

        if (fpSlider != null) fpSlider.value = currentFp;
        if (staminaSlider != null) staminaSlider.value = currentStamina;

        if (animator != null)
        {
            animator.SetTrigger("CastSpell");
        }

        BossRadagonAI boss = FindObjectOfType<BossRadagonAI>();
        if (boss != null)
        {
            //boss.OnPlayerCastedSpell();
        }

        yield return new WaitForSeconds(0.4f);

        Transform spawnPoint = spellSpawnPoint != null ? spellSpawnPoint : transform;
        Vector3 spawnPos = spawnPoint.position + transform.forward * 0.5f;

        if (spellPrefab != null)
        {
            GameObject spell = Instantiate(spellPrefab, spawnPos, transform.rotation);
            Rigidbody rb = spell.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.velocity = transform.forward * spellSpeed;
            }
            Destroy(spell, 5.0f);
        }

        yield return new WaitForSeconds(0.3f);

        isCasting = false;
    }

    private IEnumerator JumpAttackRoutine()
    {
        isAttacking = true;
        currentStamina -= attackStaminaCost;
        regenTimer = regenDelay;

        if (animator != null) animator.SetTrigger("Attack");
        PlayAttackSE(swingSe, 0.9f, 1.0f);

        velocity.y = -15f;

        yield return new WaitForSeconds(0.2f);

        Vector3 attackCenter = transform.position + transform.forward * 1.0f;
        Collider[] hitColliders = Physics.OverlapSphere(attackCenter, attackRadius * 1.5f);

        foreach (var hitCollider in hitColliders)
        {
            BossHealth bossHealth = hitCollider.GetComponent<BossHealth>();
            if (bossHealth != null)
            {
                bossHealth.TakeDamage(attackDamage * 1.5f);
                TriggerHitFeedback(hitCollider, true);
            }
        }

        yield return new WaitForSeconds(0.3f);
        isAttacking = false;
    }

    private void CheckHitContinuous(ComboSettings combo, HashSet<Collider> hitList)
    {
        Vector3 attackCenter = transform.position + transform.forward * combo.attackOffset;
        Collider[] hitColliders = Physics.OverlapSphere(attackCenter, attackRadius);

        foreach (var hitCollider in hitColliders)
        {
            if (hitList.Contains(hitCollider)) continue;

            bool damaged = false;

            BossHealth bossHealth = hitCollider.GetComponent<BossHealth>();
            if (bossHealth != null)
            {
                bossHealth.TakeDamage(attackDamage);
                damaged = true;
            }

            BossMinionAI minion = hitCollider.GetComponent<BossMinionAI>();
            if (minion != null)
            {
                minion.TakeDamage(999f);
                damaged = true;
            }

            if (damaged)
            {
                hitList.Add(hitCollider);
                TriggerHitFeedback(hitCollider, comboStep == comboList.Length);
            }
        }
    }

    // 攻撃命中時の手応え演出（ヒットSE・火花エフェクト・ヒットストップ・カメラ揺れ）
    private void TriggerHitFeedback(Collider targetCollider, bool isHeavyHit)
    {
        // 1. ヒットSE
        PlayAttackSE(hitSe, 0.95f, 1.05f);

        // 2. ヒットエフェクト生成（胸の高さ・手前寄りに出す）
        if (hitEffectPrefab != null && targetCollider != null)
        {
            Vector3 targetCenter = targetCollider.bounds.center;
            Vector3 toPlayer = (transform.position - targetCenter).normalized;
            Vector3 hitPos = targetCenter + toPlayer * 0.6f;

            GameObject fx = Instantiate(hitEffectPrefab, hitPos, Quaternion.LookRotation(toPlayer));
            Destroy(fx, 2.0f);
        }

        // 3. 軽いカメラ揺れ
        if (ThirdPersonCamera.Instance != null)
        {
            float shakeDur = isHeavyHit ? 0.14f : 0.08f;
            float shakeMag = isHeavyHit ? 0.16f : 0.09f;
            ThirdPersonCamera.Instance.ShakeCamera(shakeDur, shakeMag);
        }

        // 4. ヒットストップ（一瞬だけ時間経過を遅くして斬撃の重みを出す）
        if (hitStopDuration > 0f && Time.timeScale > 0.1f)
        {
            if (hitStopCoroutine != null) StopCoroutine(hitStopCoroutine);
            float duration = isHeavyHit ? hitStopDuration * 1.4f : hitStopDuration;
            hitStopCoroutine = StartCoroutine(HitStopRoutine(duration));
        }
    }

    private IEnumerator HitStopRoutine(float duration)
    {
        Time.timeScale = 0.08f;
        yield return new WaitForSecondsRealtime(duration);
        // チュートリアルなどで完全にポーズ（timeScale == 0）されていなければ通常速度へ戻す
        if (Time.timeScale > 0f)
        {
            Time.timeScale = 1.0f;
        }
        hitStopCoroutine = null;
    }

    private void PlayAttackSE(AudioClip clip, float minPitch, float maxPitch)
    {
        if (clip == null || seAudioSource == null) return;
        seAudioSource.pitch = Random.Range(minPitch, maxPitch);
        seAudioSource.PlayOneShot(clip, seVolume);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        if (comboList != null && comboList.Length > 0)
        {
            Vector3 attackCenter = transform.position + transform.forward * comboList[0].attackOffset;
            Gizmos.DrawWireSphere(attackCenter, attackRadius);
        }
    }

    private IEnumerator UseHpEstusRoutine()
    {
        if (currentHpEstusCount > 0 && currentHealth < maxHealth)
        {
            isDrinking = true;

            if (animator != null)
            {
                animator.SetTrigger("DrinkPotion");
            }

            BossRadagonAI boss = FindObjectOfType<BossRadagonAI>();
            if (boss != null)
            {
                boss.OnPlayerUsedPotion(transform.position);
            }

            yield return new WaitForSeconds(0.5f);

            currentHpEstusCount--;
            // 回復SE再生
            PlayAttackSE(healSe, 0.98f, 1.02f);

            // HP回復エフェクト生成（プレイヤーに追従）
            if (hpHealEffectPrefab != null)
            {
                GameObject fx = Instantiate(hpHealEffectPrefab, transform.position + Vector3.up * 0.2f, Quaternion.identity, transform);
                Destroy(fx, 2.0f);
            }
            currentHealth += healAmount;
            currentHealth = Mathf.Min(currentHealth, maxHealth);

            UpdateHealthUI();
            UpdateEstusUI();

            yield return new WaitForSeconds(0.5f);

            if (animator != null)
            {
                animator.ResetTrigger("DrinkPotion");
            }

            isDrinking = false;
        }
    }

    private IEnumerator UseFpEstusRoutine()
    {
        if (currentFpEstusCount > 0 && currentFp < maxFp)
        {
            isDrinking = true;

            if (animator != null)
            {
                animator.SetTrigger("DrinkPotion");
            }

            BossRadagonAI boss = FindObjectOfType<BossRadagonAI>();
            if (boss != null)
            {
                boss.OnPlayerUsedPotion(transform.position);
            }

            yield return new WaitForSeconds(0.5f);

            currentFpEstusCount--;
            // 回復SE再生
            PlayAttackSE(healSe, 1.05f, 1.12f);

            // FP回復エフェクト生成（未設定ならHP用を代用）
            GameObject effectPrefab = fpHealEffectPrefab != null ? fpHealEffectPrefab : hpHealEffectPrefab;
            if (effectPrefab != null)
            {
                GameObject fx = Instantiate(effectPrefab, transform.position + Vector3.up * 0.2f, Quaternion.identity, transform);
                Destroy(fx, 2.0f);
            }
            currentFp += fpHealAmount;
            currentFp = Mathf.Min(currentFp, maxFp);

            if (fpSlider != null) fpSlider.value = currentFp;
            UpdateEstusUI();

            yield return new WaitForSeconds(0.5f);

            if (animator != null)
            {
                animator.ResetTrigger("DrinkPotion");
            }

            isDrinking = false;
        }
    }

    public void TakeDamage(float damage, bool shakeCamera = true)
    {
        // ★ 無敵中、死亡中、またはダウン〜起き上がり完了までは一切ダメージを受けない（ハメ防止）
        if (isDead || isInvincible || isKnockedDown) return;

        currentHealth -= damage;
        currentHealth = Mathf.Max(currentHealth, 0f);
        UpdateHealthUI();

        // ★ 追加：被弾時のカメラシェイク（溶岩などの持続ダメージ時は揺らさない）
        if (shakeCamera && ThirdPersonCamera.Instance != null)
        {
            if (damage >= knockdownDamageThreshold)
            {
                ThirdPersonCamera.Instance.ShakeCamera(0.25f, 0.35f);
            }
            else
            {
                ThirdPersonCamera.Instance.ShakeCamera(0.12f, 0.18f);
            }
        }

        // 死亡判定
        if (currentHealth <= 0)
        {
            Die();
            return; // ★ 死亡時はここで確実に処理を終了
        }

        // 死亡していない場合のみ大ダメージでダウン発火
        if (damage >= knockdownDamageThreshold)
        {
            StartCoroutine(KnockdownRoutine());
        }
    }

    // ★ 完全無敵保証付きのダウン〜起き上がりルーチン
    private IEnumerator KnockdownRoutine()
    {
        isKnockedDown = true;
        isInvincible = true; // ★ 倒れ始めから無敵開始

        isAttacking = false;
        isRolling = false;
        isDrinking = false;
        isCasting = false;

        if (animator != null)
        {
            animator.SetTrigger("KnockedDown");
        }

        // 倒れている時間＋立ち上がる時間（必要に応じてInspectorの knockdownDuration で調整）
        yield return new WaitForSeconds(knockdownDuration);

        // ★ 完全に立ち上がってプレイヤーが操作可能になってから無敵とダウン判定を同時解除！
        isKnockedDown = false;
        isInvincible = false;

        if (animator != null)
        {
            animator.ResetTrigger("KnockedDown");
        }
    }

    private void UpdateHealthUI()
    {
        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
        }
    }

    private void UpdateEstusUI()
    {
        if (estusText != null)
        {
            estusText.text = $"HP Pot: {currentHpEstusCount}  |  FP Pot: {currentFpEstusCount}";
        }
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        Debug.Log("プレイヤー死亡… YOU DIED");

        // 1. 進行中の全コルーチン（攻撃・ポーション・ローリング等）を強制停止
        // ※ 先に止めてから演出コルーチンを開始するのがポイント！
        StopAllCoroutines();
        Time.timeScale = 1.0f;

        // 2. 「YOU DIED」の帯演出を表示
        if (ResultBannerUI.Instance != null)
        {
            ResultBannerUI.Instance.ShowDeath("YOU DIED");
        }

        // 3. 移動フラグ・状態フラグをリセット
        isAttacking = false;
        isRolling = false;
        isDrinking = false;
        isCasting = false;
        isKnockedDown = false;

        // 4. 物理判定・移動制御コンポーネントを停止
        if (controller != null)
        {
            controller.enabled = false;
        }

        // 5. アニメーション（Die）を発火
        if (animator != null)
        {
            animator.SetTrigger("Die");
        }

        // 6. 演出後に TitleScene へ戻るコルーチンを開始
        StartCoroutine(ReturnToTitleRoutine());

        // 7. 入力スクリプト自身をオフにする（コルーチンは継続して動きます）
        this.enabled = false;
    }

    private IEnumerator ReturnToTitleRoutine()
    {
        // 「YOU DIED」のフェードイン(1.0秒) + 表示維持(2.2秒) に合わせて待機
        yield return new WaitForSecondsRealtime(3.2f);

        // スローモーションやカーソル状態をリセットしてタイトルへ戻る
        Time.timeScale = 1.0f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        SceneManager.LoadScene("TitleScene");
    }

    public void AE_MeleeHit() { }
    public void AE_OnActionEnd() { }
}
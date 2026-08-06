using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CapsuleCollider2D))]
[RequireComponent(typeof(Animator))]
public class Player : MonoBehaviour
{
    private Rigidbody2D body;
    private new CapsuleCollider2D collider;

    private TrailRenderer trail;

    private Animator animator;

    private InputMap input;
    private bool IsDead { get { return GameManager.Instance.IsDead; } }

    private bool isMoveXPressed;

    private float inputStateMoveX;
    private bool inputStateJump;

    private bool inputStateAttack;

    private bool inputStateRoll;

    private bool isWallInFront;

    private bool isGrounded;
    private bool isLaunched;

    private uint nJumpsLeft;

    private float timeFallingSecs;

    private float hitCooldownSecs;

    private float attackCooldownSecs;
    private float attackAmtMove;

    private float rollCooldownSecs;
    private float rollAmtMove;

    private float rushCurrSecs;
    private float leapCurrSecs;

    private float periodStepCurrSecs;

    [Header("Physics")]
    [SerializeField] private float distCheck = 0.1f;
    [SerializeField] private LayerMask maskTerrain;

    [Header("Movement")]
    [SerializeField] private float inputMoveAmt = 3.6f;

    [SerializeField] private float inputJumpAmt = 1.8f;
    [SerializeField] private float inputJumpDoubleAmt = 1.2f;

    [SerializeField] private float attackMoveAmt = 1.6f;
    [SerializeField] private float rollMoveAmt = 8.4f;

    [SerializeField] private uint nJumpsMax = 2;

    [SerializeField] private float normalDragAmt = 1.8f;
    [SerializeField] private float launchedDragAmt = 0.6f;

    [SerializeField] private float rushAmtIntensity = 1.8f;
    [SerializeField] private float leapAmtIntensity = 1.2f;

    [SerializeField] private float speedAnimateMoving = 0.48f;

    [Header("Timing")]
    [SerializeField] private float hitCooldownMaxSecs = 1.2f;

    [SerializeField] private float jumpMaxSecs = 0.06f;
    [SerializeField] private float jumpCheckSecs = 0.14f;

    [SerializeField] private float attackCooldownMaxSecs = 0.2f;
    [SerializeField] private float attackActiveStopMoveSecs = 0.16f;

    [SerializeField] private float rollCooldownMaxSecs = 0.6f;
    [SerializeField] private float rollActiveStopMoveSecs = 0.48f;

    [SerializeField] private float rushDurationSecs = 8.0f;
    [SerializeField] private float leapDurationSecs = 6.4f;

    [SerializeField] private float periodStepDurationSecs = 0.4f;

    [Header("Attack")]
    [SerializeField] private LayerMask maskEnemy;

    [SerializeField] private float amtAttackMin = 0.84f;
    [SerializeField] private float amtAttackMax = 1.16f;

    [SerializeField] private Transform tCheckAttack;
    [SerializeField] private float distCheckAttack = 0.36f;

    [SerializeField] private Transform tCheckAttackProjectiles;
    [SerializeField] private float distCheckAttackProjectiles = 0.96f;

    [Header("Misc")]
    [SerializeField] private GameObject pfParticlesDoubleJump;

    private static readonly int idFVelY = Animator.StringToHash("fVelY");

    private static readonly int idBIsMoving = Animator.StringToHash("bIsMoving");
    private static readonly int idBIsGrounded = Animator.StringToHash("bIsGrounded");

    private static readonly int idTAttack = Animator.StringToHash("tAttack");
    private static readonly int idTRoll = Animator.StringToHash("tRoll");
    private static readonly int idTHit = Animator.StringToHash("tHit");
    private static readonly int idTDie = Animator.StringToHash("tDie");

    private static readonly int idFIdleVariantChance = Animator.StringToHash("fIdleVariantChance");
    private static readonly int idFAttackVariantChance = Animator.StringToHash("fAttackVariantChance");

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        collider = GetComponent<CapsuleCollider2D>();

        trail = GetComponentInChildren<TrailRenderer>();

        animator = GetComponent<Animator>();

        DontDestroyOnLoad(this.gameObject);
    }

    private void Start()
    {
        isMoveXPressed = false;

        inputStateMoveX = 0.0f;
        inputStateJump = false;

        inputStateAttack = false;

        inputStateRoll = false;

        isWallInFront = false;

        isGrounded = false;
        isLaunched = false;

        nJumpsLeft = nJumpsMax;

        timeFallingSecs = Mathf.Infinity;

        hitCooldownSecs = hitCooldownMaxSecs;

        attackCooldownSecs = 0.0f;
        attackAmtMove = 0.0f;

        rollCooldownSecs = 0.0f;
        rollAmtMove = 0.0f;

        rushCurrSecs = 0.0f;
        leapCurrSecs = 0.0f;

        periodStepCurrSecs = 0.0f;

        RefreshIdleVariantChance();

        StartCoroutine(GameManager.WaitUntilReady(() => input = GameManager.Instance.Input));
    }

    private void Update()
    {
        if (input == null) return;

        isMoveXPressed = input.Player.MoveX.IsPressed(); /* inputStateMoveX != 0.0f */

        animator.SetBool(idBIsGrounded, isGrounded);

        inputStateMoveX = input.Player.MoveX.ReadValue<float>();

        if (isMoveXPressed)
        {
            transform.localScale = new Vector3(Mathf.Sign(inputStateMoveX), 1.0f, 1.0f);

            if (isGrounded)
            {
                if (periodStepCurrSecs < 0.0f)
                {
                    periodStepCurrSecs = periodStepDurationSecs;
                    AudioManager.Instance.PlayLocal(AudioManager.SOUND.PLAYER_RUN, transform.position);
                }
            }
            else periodStepCurrSecs = 0.0f;
        }
        else periodStepCurrSecs = 0.0f;

        inputStateJump = input.Player.Jump.IsPressed();
        if (input.Player.Jump.WasPressedThisFrame() && nJumpsLeft > 0)
        {
            if (nJumpsLeft < 2)
            {
                nJumpsLeft--;

                body.linearVelocityY = inputJumpAmt;
                timeFallingSecs = -Time.deltaTime;

                AudioManager.Instance.PlayLocal(AudioManager.SOUND.PLAYER_JUMP, transform.position);
            }
            
            if (nJumpsLeft == 0)
            {
                GameObject particles = Instantiate(pfParticlesDoubleJump);
                particles.transform.position = transform.position;

                particles.SetActive(true);
            }
        }

       inputStateAttack = input.Player.Attack.WasPressedThisFrame();

        if (inputStateAttack && attackCooldownSecs <= 0.0f)
        {
            attackCooldownSecs = attackCooldownMaxSecs;

            float attackAmt = Random.Range(amtAttackMin, amtAttackMax);

            Collider2D[] hitColliders = Physics2D.OverlapCircleAll(tCheckAttack.position, distCheckAttack);
            foreach (Collider2D collider in hitColliders)
            {
                GameObject obj = collider.gameObject;

                if (maskEnemy != (1 << obj.layer)) continue;

                if (obj.TryGetComponent<Monster>(out var m)) m.TakeDamage(attackAmt);
                if (obj.TryGetComponent<Bat>(out var b)) b.TakeDamage(attackAmt);
                if (obj.TryGetComponent<KingBoss>(out var k)) k.TakeDamage(attackAmt);
            }
            
            hitColliders = Physics2D.OverlapCircleAll(tCheckAttackProjectiles.position, distCheckAttackProjectiles);
            foreach (Collider2D collider in hitColliders)
            {
                GameObject obj = collider.gameObject;

                if (maskEnemy != (1 << obj.layer)) continue;

                if (obj.TryGetComponent<Projectile>(out var p)) p.ReturnBack();
            }

            float chance = Random.value;
            animator.SetFloat(idFAttackVariantChance, chance);

            animator.SetTrigger(idTAttack);

            animator.Update(0.0f);

            AnimatorStateInfo infoNext = animator.GetCurrentAnimatorStateInfo(0);
            animator.Play(infoNext.fullPathHash, 0, 0.5f /* 4 / 8 */);

            AudioManager.Instance.PlayLocal(AudioManager.SOUND.PLAYER_ATTACK, transform.position);

            if (!isMoveXPressed)
            {
                Vector3 posMouseScreen = Mouse.current.position.ReadValue();
                posMouseScreen.z = -Camera.main.transform.position.z;

                Vector3 posMouseWorld = Camera.main.ScreenToWorldPoint(posMouseScreen);

                transform.localScale = new Vector3(Mathf.Sign(posMouseWorld.x - transform.position.x), 1.0f, 1.0f);
            }

            attackAmtMove = attackMoveAmt * Mathf.Sign(transform.localScale.x);
        }
        else attackCooldownSecs -= Time.deltaTime;

        inputStateRoll = input.Player.Roll.WasPressedThisFrame();

        if (inputStateRoll && isGrounded && rollCooldownSecs <= 0.0f)
        {
            rollCooldownSecs = rollCooldownMaxSecs;
            rollAmtMove = rollMoveAmt * Mathf.Sign(transform.localScale.x);

            animator.SetTrigger(idTRoll);
            AudioManager.Instance.PlayLocal(AudioManager.SOUND.PLAYER_ROLL, transform.position);
        }
        else rollCooldownSecs -= Time.deltaTime;

        hitCooldownSecs -= Time.deltaTime;

        rushCurrSecs -= Time.deltaTime;
        leapCurrSecs -= Time.deltaTime;

        periodStepCurrSecs -= Time.deltaTime;

        if (input.Player.UseItemFirst.WasPressedThisFrame()) UseItem(false);
        if (input.Player.UseItemOther.WasPressedThisFrame()) UseItem(true );
    }

    private void FixedUpdate()
    {
        Vector2 posCheckForward = body.position + Vector2.right * collider.size / 2.0f * Mathf.Sign(transform.localScale.x) + collider.offset;
        Vector2 posCheckGround = body.position + Vector2.down * collider.size / 2.0f + collider.offset;

        bool wallIsReallyInFront = false;

        RaycastHit2D[] hits = Physics2D.RaycastAll(posCheckForward + Vector2.up * collider.size / 2.0f, Vector2.right * Mathf.Sign(transform.localScale.x), distCheck, maskTerrain);
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.transform.name.Contains("Platform")) continue;

            wallIsReallyInFront = true;
            break;
        }

        if (!wallIsReallyInFront) 
        {
            hits = Physics2D.RaycastAll(posCheckForward + Vector2.down * collider.size / 2.0f, Vector2.right * Mathf.Sign(transform.localScale.x), distCheck, maskTerrain);
            foreach (RaycastHit2D hit in hits)
            {
                if (hit.transform.name.Contains("Platform")) continue;

                wallIsReallyInFront = true;
                break;
            }
        }

        isWallInFront = wallIsReallyInFront;

        if (isMoveXPressed && !isWallInFront) body.linearVelocityX = inputStateMoveX * inputMoveAmt * (rushCurrSecs > 0.0f ? rushAmtIntensity : 1.0f);
        else body.linearVelocityX *= 1.0f - (isLaunched ? launchedDragAmt : normalDragAmt) * Time.fixedDeltaTime;

        if (!Mathf.Approximately(attackAmtMove, 0.0f))
            if (!Mathf.Approximately(body.mass, 0.0f)) body.linearVelocityX += attackAmtMove / body.mass;
           
        if (!isMoveXPressed || attackCooldownSecs < attackActiveStopMoveSecs) attackAmtMove = 0.0f;

        if (!Mathf.Approximately(rollAmtMove, 0.0f))
            if (!Mathf.Approximately(body.mass, 0.0f)) body.linearVelocityX += rollAmtMove / body.mass;
            
        if (!isMoveXPressed || rollCooldownSecs < rollActiveStopMoveSecs) rollAmtMove = 0.0f;

        isGrounded =
            Physics2D.Raycast(posCheckGround + Vector2.left * collider.size / 2.0f, Vector2.down, distCheck, maskTerrain) ||
            Physics2D.Raycast(posCheckGround + Vector2.right * collider.size / 2.0f, Vector2.down, distCheck, maskTerrain);

        if (isGrounded && Mathf.Abs(body.linearVelocityY) < 0.01f)
        {
            if (timeFallingSecs > jumpCheckSecs) nJumpsLeft = nJumpsMax;
            timeFallingSecs = 0.0f;

            isLaunched = false;
        }
        else
        {
            if (nJumpsLeft >= 2 && Mathf.Abs(body.linearVelocityY) < 0.01f) nJumpsLeft = 1;
            timeFallingSecs += Time.fixedDeltaTime;
        }

        if (inputStateJump && timeFallingSecs < jumpMaxSecs)
        {
            body.AddForceY(nJumpsLeft == 0 ? inputJumpDoubleAmt : inputJumpAmt, ForceMode2D.Impulse);
            if (leapCurrSecs > 0.0f) body.linearVelocityY *= leapAmtIntensity;

            if (!isLaunched)
            {
                nJumpsLeft--;
                AudioManager.Instance.PlayLocal(AudioManager.SOUND.PLAYER_JUMP, transform.position);
            }
         
            isLaunched = true;
        }

        Vector2 vel = body.linearVelocity;

        body.linearVelocityY = vel.y;

        bool isMoving = Mathf.Abs(vel.x) > speedAnimateMoving;

        animator.SetBool(idBIsMoving, isMoving);
        animator.SetFloat(idFVelY, vel.y);
    }

    private void OnDrawGizmosSelected()
    {
        if (body == null) body = GetComponent<Rigidbody2D>();
        if (collider == null) collider = GetComponent<CapsuleCollider2D>();

        Vector2 posCheckForward = body.position + Vector2.right * collider.size / 2.0f * Mathf.Sign(transform.localScale.x) + collider.offset;
        Vector2 posCheckGround = body.position + Vector2.down * collider.size / 2.0f + collider.offset;

        Gizmos.color = Color.blue;

        Gizmos.DrawSphere(posCheckForward + Vector2.up * collider.size / 2.0f, distCheck);
        Gizmos.DrawSphere(posCheckForward + Vector2.down * collider.size / 2.0f, distCheck);

        Gizmos.DrawSphere(posCheckGround + Vector2.left * collider.size / 2.0f, distCheck);
        Gizmos.DrawSphere(posCheckGround + Vector2.right * collider.size / 2.0f, distCheck);

        Gizmos.color = isWallInFront ? Color.green : Color.red;

        Gizmos.DrawLine(posCheckForward + Vector2.up * collider.size / 2.0f, posCheckForward + Vector2.up * collider.size / 2.0f + distCheck * Mathf.Sign(transform.localScale.x) * Vector2.right);
        Gizmos.DrawLine(posCheckForward + Vector2.down * collider.size / 2.0f, posCheckForward + Vector2.down * collider.size / 2.0f + distCheck * Mathf.Sign(transform.localScale.x) * Vector2.right);

        Gizmos.color = isGrounded ? Color.green : Color.red;

        Gizmos.DrawLine(posCheckGround + Vector2.left * collider.size / 2.0f, posCheckGround + Vector2.left * collider.size / 2.0f + distCheck * Vector2.down);
        Gizmos.DrawLine(posCheckGround + Vector2.right * collider.size / 2.0f, posCheckGround + Vector2.right * collider.size / 2.0f + distCheck * Vector2.down);

        Gizmos.color = Color.blue;

        Gizmos.DrawSphere(tCheckAttack           .position, 0.1f);
        Gizmos.DrawSphere(tCheckAttackProjectiles.position, 0.1f);

        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(tCheckAttack           .position, distCheckAttack           );
        Gizmos.DrawWireSphere(tCheckAttackProjectiles.position, distCheckAttackProjectiles);
    }

    public void GetHit()
    {
        if (IsDead || hitCooldownSecs > 0.0f) return;

        GameManager.Instance.TakeDamage();
        BecomeImmune();

        animator.SetTrigger(IsDead ? idTDie : idTHit);
        AudioManager.Instance.PlayGlobal(IsDead ? AudioManager.SOUND.PLAYER_DIE : AudioManager.SOUND.PLAYER_GET_HIT);
    }

    public void BrieflyHideTrail()
    {
        trail.Clear();
    }

    public void BecomeImmune()
    {
        if (hitCooldownSecs > 0.0f) return;
        hitCooldownSecs = hitCooldownMaxSecs;
    }

    public void UseItem(bool useOther = false)
    {
        if (IsDead) return;

        Item.TYPE? item = GameManager.Instance.UseItem(useOther);
        if (item == null) return;

        switch (item)
        {
            case Item.TYPE.POTION_LEAP:
            {
                leapCurrSecs = leapDurationSecs;
                break;
            }

            case Item.TYPE.POTION_RUSH:
            {
                rushCurrSecs = rushDurationSecs;
                break;
            }
        }

        AudioManager.SOUND? sound = DataItem.GetSoundUse((Item.TYPE)item);
        if (sound != null) AudioManager.Instance.PlayGlobal((AudioManager.SOUND)sound);
    }

    private void RefreshIdleVariantChance()
    {
        float chance = Random.value;
        animator.SetFloat(idFIdleVariantChance, chance);
    }
}

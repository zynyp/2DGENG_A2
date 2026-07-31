using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CapsuleCollider2D))]
[RequireComponent(typeof(Animator))]
public class Player : MonoBehaviour
{
    private Rigidbody2D body;
    private new CapsuleCollider2D collider;

    private Animator animator;

    private InputMap input;

    public static uint Health { get; private set; }
    public static uint GemsCount { get; private set; }

    private bool isMoveXPressed;

    private float inputStateMoveX;
    private bool inputStateJump;

    private bool inputStateAttack;

    private bool inputStateRoll;

    private bool isWallInFront;

    private bool isGrounded;
    private bool isLaunched;

    private float timeFallingSecs;

    private float hitCooldownSecs;

    private float attackCooldownSecs;
    private float attackAmtMove;

    private float rollCooldownSecs;
    private float rollAmtMove;

    private float rushDurationSecs;
    private float rushAmtIntensity;

    private float leapDurationSecs;
    private float leapAmtIntensity;

    private bool IsDead { get { return Health == 0; } }

    [Header("General")]
    [SerializeField] private uint healthMax = 6;

    [Header("Physics")]
    [SerializeField] private float distCheck = 0.1f;
    [SerializeField] private LayerMask maskTerrain;

    [Header("Movement")]
    [SerializeField] private float inputMoveAmt = 3.6f;
    [SerializeField] private float attackMoveAmt = 1.6f;
    [SerializeField] private float rollMoveAmt = 6.4f;

    [SerializeField] private float normalDragAmt = 1.8f;
    [SerializeField] private float launchedDragAmt = 0.6f;

    [Header("Timing")]
    [SerializeField] private float hitCooldownMaxSecs = 2.4f;

    [SerializeField] private float jumpMaxSecs = 0.06f;

    [SerializeField] private float attackCooldownMaxSecs = 0.2f;
    [SerializeField] private float attackActiveStopMoveSecs = 0.16f;

    [SerializeField] private float rollCooldownMaxSecs = 0.6f;
    [SerializeField] private float rollActiveStopMoveSecs = 0.48f;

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

        animator = GetComponent<Animator>();

        input = new();
    }

    private void Start()
    {
        Health = healthMax;

        isMoveXPressed = false;

        inputStateMoveX = 0.0f;
        inputStateJump = false;

        inputStateAttack = false;

        inputStateRoll = false;

        isWallInFront = false;

        isGrounded = false;
        isLaunched = false;

        timeFallingSecs = Mathf.Infinity;

        hitCooldownMaxSecs = 0.0f;

        attackCooldownSecs = 0.0f;
        attackAmtMove = 0.0f;

        rollCooldownSecs = 0.0f;
        rollAmtMove = 0.0f;

        rushDurationSecs = 0.0f;
        rushAmtIntensity = 1.0f;

        leapDurationSecs = 0.0f;
        leapAmtIntensity = 1.0f;

        RefreshIdleVariantChance();
    }

    private void OnEnable()
    {
        input.Enable();
    }

    private void OnDisable()
    {
        input.Disable();
    }

    private void Update()
    {
        isMoveXPressed = input.Player.MoveX.IsPressed(); /* inputStateMoveX != 0.0f */

        animator.SetBool(idBIsGrounded, isGrounded);

        inputStateMoveX = input.Player.MoveX.ReadValue<float>();
        if (isMoveXPressed) transform.localScale = new Vector3(Mathf.Sign(inputStateMoveX), 1.0f, 1.0f);

        inputStateJump = input.Player.Jump.IsPressed();

        inputStateAttack = input.Player.Attack.WasPressedThisFrame();

        if (inputStateAttack && attackCooldownSecs <= 0.0f)
        {
            attackCooldownSecs = attackCooldownMaxSecs;

            float chance = Random.value;
            animator.SetFloat(idFAttackVariantChance, chance);

            animator.SetTrigger(idTAttack);

            animator.Update(0.0f);

            AnimatorStateInfo infoNext = animator.GetCurrentAnimatorStateInfo(0);
            animator.Play(infoNext.fullPathHash, 0, 0.5f /* 4 / 8 */);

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
        }
        else rollCooldownSecs -= Time.deltaTime;

        hitCooldownSecs -= Time.deltaTime;

        rushDurationSecs -= Time.deltaTime;
        if (rushDurationSecs < 0.0f) rushAmtIntensity = 1.0f;

        leapDurationSecs -= Time.deltaTime;
        if (leapDurationSecs < 0.0f) leapAmtIntensity = 1.0f;
    }

    private void FixedUpdate()
    {
        Vector2 posCheckForward = body.position + Vector2.right * collider.size / 2.0f * Mathf.Sign(transform.localScale.x) + collider.offset;
        Vector2 posCheckGround = body.position + Vector2.down * collider.size / 2.0f + collider.offset;

        isWallInFront =
            Physics2D.Raycast(posCheckForward + Vector2.up * collider.size / 2.0f, Vector2.right * Mathf.Sign(transform.localScale.x), distCheck, maskTerrain) ||
            Physics2D.Raycast(posCheckForward + Vector2.down * collider.size / 2.0f, Vector2.right * Mathf.Sign(transform.localScale.x), distCheck, maskTerrain);

        if (isMoveXPressed)
        {
            if (!isWallInFront) body.linearVelocityX = inputStateMoveX * inputMoveAmt * rushAmtIntensity;
        }
        else body.linearVelocityX *= 1.0f - (isLaunched ? launchedDragAmt : normalDragAmt) * Time.fixedDeltaTime;

        if (!Mathf.Approximately(attackAmtMove, 0.0f))
        {
            body.AddForceX(attackAmtMove, ForceMode2D.Impulse);
            if (!input.Player.MoveX.IsPressed()) body.linearVelocityX = inputStateMoveX * inputMoveAmt * rushAmtIntensity + attackAmtMove;
        }

        if (!isMoveXPressed || attackCooldownSecs < attackActiveStopMoveSecs) attackAmtMove = 0.0f;

        if (!Mathf.Approximately(rollAmtMove, 0.0f))
        {
            body.AddForceX(rollAmtMove, ForceMode2D.Impulse);
            if (!input.Player.MoveX.IsPressed()) body.linearVelocityX = inputStateMoveX * inputMoveAmt * rushAmtIntensity + rollAmtMove;
        }

        if (!isMoveXPressed || rollCooldownSecs < rollActiveStopMoveSecs) rollAmtMove = 0.0f;

        isGrounded =
            Physics2D.Raycast(posCheckGround + Vector2.left * collider.size / 2.0f, Vector2.down, distCheck, maskTerrain) ||
            Physics2D.Raycast(posCheckGround + Vector2.right * collider.size / 2.0f, Vector2.down, distCheck, maskTerrain);

        if (isGrounded && Mathf.Abs(body.linearVelocityY) < 0.01f)
        {
            timeFallingSecs = 0.0f;
            isLaunched = false;
        }
        else timeFallingSecs += Time.fixedDeltaTime;

        if (inputStateJump && timeFallingSecs < jumpMaxSecs)
        {
            body.AddForceY(1.8f, ForceMode2D.Impulse);
            body.linearVelocityY *= leapAmtIntensity;

            isLaunched = true;
        }

        Vector2 vel = body.linearVelocity;

        body.linearVelocityY = vel.y;

        animator.SetBool(idBIsMoving, Mathf.Abs(vel.x) > 0.48f);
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
    }

    public void GetHit()
    {
        if (IsDead) return;

        if (hitCooldownSecs > 0.0f) return;
        hitCooldownSecs = hitCooldownMaxSecs;

        Health--;

        if (IsDead)
        {
            input.Disable();
            animator.SetTrigger(idTDie);
        }
        else animator.SetTrigger(idTHit);
    }

    public void CollectGem(DataCollectable data)
    {
        if (IsDead) return;
        GemsCount += data.dataUint;
    }

    public void Heal(DataCollectable data)
    {
        if (IsDead) return;
        Health += data.dataUint;
    }

    public void ConsumeRush(DataCollectable data)
    {
        if (IsDead) return;

        rushAmtIntensity = data.dataFlt1;
        rushDurationSecs = data.dataFlt2;
    }

    public void ConsumeLeap(DataCollectable data)
    {
        if (IsDead) return;

        leapAmtIntensity = data.dataFlt1;
        leapDurationSecs = data.dataFlt2;
    }

    private void RefreshIdleVariantChance()
    {
        float chance = Random.value;
        animator.SetFloat(idFIdleVariantChance, chance);
    }
}

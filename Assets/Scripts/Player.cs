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

    private float inputStateMoveX;
    private bool inputStateJump;

    private bool inputStateAttack;

    private bool inputStateRoll;

    private bool isWallInFront;

    private bool isGrounded;
    private bool isLaunched;
    private float timeFallingSecs;

    private float attackCooldownSecs;

    private float attackAmtMove;
    private float attackAmtMoveDelaySecs;

    private float rollCooldownSecs;
    private float rollAmtMove;

    private static readonly int idFVelY = Animator.StringToHash("fVelY");

    private static readonly int idBIsMoving   = Animator.StringToHash("bIsMoving"  );
    private static readonly int idBIsGrounded = Animator.StringToHash("bIsGrounded");

    private static readonly int idTAttack = Animator.StringToHash("tAttack");
    private static readonly int idTRoll   = Animator.StringToHash("tRoll"  );
    private static readonly int idTHit    = Animator.StringToHash("tHit"   );
    private static readonly int idTDie    = Animator.StringToHash("tDie"   );

    private static readonly int idFIdleVariantChance   = Animator.StringToHash("fIdleVariantChance"  );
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
        inputStateMoveX = 0.0f;
        inputStateJump = false;

        inputStateAttack = false;

        inputStateRoll = false;

        isWallInFront = false;

        isGrounded = false;
        isLaunched = false;
        timeFallingSecs = Mathf.Infinity;

        attackCooldownSecs = -0.2f;

        attackAmtMove = 0.0f;
        attackAmtMoveDelaySecs = 0.0f;

        rollCooldownSecs = 0.0f;
        rollAmtMove = 0.0f;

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
        animator.SetBool(idBIsGrounded, isGrounded);

        inputStateMoveX = input.Player.MoveX.ReadValue<float>();
        if (input.Player.MoveX.IsPressed() /* inputStateMoveX != 0.0f */) transform.localScale = new Vector3(Mathf.Sign(inputStateMoveX), 1.0f, 1.0f);

        inputStateJump = input.Player.Jump.IsPressed();

        inputStateAttack = input.Player.Attack.IsPressed();

        if (inputStateAttack && attackCooldownSecs <= 0.0f)
        {
            attackCooldownSecs = 0.2f;

            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);

            bool startAdvanced =
                info.IsName("PlayerAttack1") ||
                info.IsName("PlayerAttack2") ||
                info.IsName("PlayerAttack3");

            float chance = Random.value;
            animator.SetFloat(idFAttackVariantChance, chance);
        
            animator.SetTrigger(idTAttack);

            if (!input.Player.MoveX.IsPressed() /* inputStateMoveX == 0.0f */)
            {
                Vector3 posMouseScreen = Mouse.current.position.ReadValue();
                posMouseScreen.z = -Camera.main.transform.position.z;

                Vector3 posMouseWorld  = Camera.main.ScreenToWorldPoint(posMouseScreen);

                transform.localScale = new Vector3(Mathf.Sign(posMouseWorld.x - transform.position.x), 1.0f, 1.0f);
            }

            attackAmtMoveDelaySecs = startAdvanced ? 0.0f : 0.2f;
            attackAmtMove = 1.6f * Mathf.Sign(transform.localScale.x);

            if (startAdvanced)
            {
                animator.Update(0.0f);

                AnimatorStateInfo infoNext = animator.GetCurrentAnimatorStateInfo(0);
                animator.Play(infoNext.fullPathHash, 0, 0.5f /* 4 / 8 */);
            }
        }
        else attackCooldownSecs -= Time.deltaTime;

        inputStateRoll = input.Player.Roll.WasPressedThisFrame();

        if (inputStateRoll && isGrounded && rollCooldownSecs <= 0.0f)
        {
            rollCooldownSecs = 0.6f;
            rollAmtMove = 6.4f * Mathf.Sign(transform.localScale.x);

            animator.SetTrigger(idTRoll);
        }
        else rollCooldownSecs -= Time.deltaTime;
    }

    private void FixedUpdate()
    {
        Vector2 posCheckForward = body.position + Vector2.right * collider.size / 2.0f * Mathf.Sign(transform.localScale.x) + collider.offset;
        Vector2 posCheckGround  = body.position + Vector2.down  * collider.size / 2.0f                                      + collider.offset;
        
        isWallInFront =
            Physics2D.Raycast(posCheckForward + Vector2.up   * collider.size / 2.0f, Vector2.right * Mathf.Sign(transform.localScale.x), 0.1f, 0b0100_0000 /* 0b1 << 6 */) ||
            Physics2D.Raycast(posCheckForward + Vector2.down * collider.size / 2.0f, Vector2.right * Mathf.Sign(transform.localScale.x), 0.1f, 0b0100_0000 /* 0b1 << 6 */);

        if (input.Player.MoveX.IsPressed() /* inputStateMoveX != 0.0f */)
        {
            if (!isWallInFront) body.linearVelocityX = inputStateMoveX * 3.6f;
        }
        else body.linearVelocityX *= 1.0f - (isLaunched ? 0.6f : 1.8f) * Time.fixedDeltaTime;

        if (attackAmtMoveDelaySecs > 0.0f) attackAmtMoveDelaySecs -= Time.fixedDeltaTime;
        else
        {
            if (!Mathf.Approximately(attackAmtMove, 0.0f))
            {
                body.AddForceX(attackAmtMove, ForceMode2D.Impulse);
                if (!input.Player.MoveX.IsPressed()) body.linearVelocityX = inputStateMoveX * 3.6f + attackAmtMove;
            }

            if (!input.Player.MoveX.IsPressed() /* inputStateMoveX == 0.0f */ || attackCooldownSecs < 0.16f) attackAmtMove = 0.0f;
        }

        if (!Mathf.Approximately(rollAmtMove, 0.0f))
        {
            body.AddForceX(rollAmtMove, ForceMode2D.Impulse);
            if (!input.Player.MoveX.IsPressed()) body.linearVelocityX = inputStateMoveX * 3.6f + rollAmtMove;
        }

        if (!input.Player.MoveX.IsPressed() /* inputStateMoveX == 0.0f */ || rollCooldownSecs < 0.48f) rollAmtMove = 0.0f;

        isGrounded =
            Physics2D.Raycast(posCheckGround + Vector2.left  * collider.size / 2.0f, Vector2.down, 0.1f, 0b0100_0000 /* 0b1 << 6 */) ||
            Physics2D.Raycast(posCheckGround + Vector2.right * collider.size / 2.0f, Vector2.down, 0.1f, 0b0100_0000 /* 0b1 << 6 */);

        if (isGrounded && Mathf.Abs(body.linearVelocityY) < 0.01f)
        {
            timeFallingSecs = 0.0f;
            isLaunched = false;
        }
        else timeFallingSecs += Time.fixedDeltaTime;

        if (inputStateJump && timeFallingSecs < 0.06f)
        {
            body.AddForceY(1.8f, ForceMode2D.Impulse);
            isLaunched = true;
        }

        Vector2 vel = body.linearVelocity;

        body.linearVelocityY = vel.y;

        animator.SetBool(idBIsMoving, Mathf.Abs(vel.x) > 0.48f);
        animator.SetFloat(idFVelY, vel.y);
    }

    private void OnDrawGizmosSelected()
    {
        if (body == null || collider == null) return;

        Vector2 posCheckForward = body.position + Vector2.right * collider.size / 2.0f * Mathf.Sign(transform.localScale.x) + collider.offset;
        Vector2 posCheckGround  = body.position + Vector2.down  * collider.size / 2.0f                                      + collider.offset;
        
        Gizmos.color = Color.blue;

        Gizmos.DrawSphere(posCheckForward + Vector2.up   * collider.size / 2.0f, 0.1f);
        Gizmos.DrawSphere(posCheckForward + Vector2.down * collider.size / 2.0f, 0.1f);

        Gizmos.DrawSphere(posCheckGround + Vector2.left  * collider.size / 2.0f, 0.1f);
        Gizmos.DrawSphere(posCheckGround + Vector2.right * collider.size / 2.0f, 0.1f);

        Gizmos.color = isWallInFront ? Color.green : Color.red;
        
        Gizmos.DrawLine(posCheckForward + Vector2.up   * collider.size / 2.0f, posCheckForward + Vector2.up   * collider.size / 2.0f + 0.1f * Mathf.Sign(transform.localScale.x) * Vector2.right);
        Gizmos.DrawLine(posCheckForward + Vector2.down * collider.size / 2.0f, posCheckForward + Vector2.down * collider.size / 2.0f + 0.1f * Mathf.Sign(transform.localScale.x) * Vector2.right);

        Gizmos.color = isGrounded ? Color.green : Color.red;

        Gizmos.DrawLine(posCheckGround + Vector2.left  * collider.size / 2.0f, posCheckGround + Vector2.left  * collider.size / 2.0f + 0.1f * Vector2.down);
        Gizmos.DrawLine(posCheckGround + Vector2.right * collider.size / 2.0f, posCheckGround + Vector2.right * collider.size / 2.0f + 0.1f * Vector2.down);
    }

    private void RefreshIdleVariantChance()
    {
        float chance = Random.value;
        animator.SetFloat(idFIdleVariantChance, chance);
    }
}

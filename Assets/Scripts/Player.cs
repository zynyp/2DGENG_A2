using UnityEngine;
using static UnityEngine.EventSystems.StandaloneInputModule;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(Animator))]
public class Player : MonoBehaviour
{
    private Rigidbody2D body;
    private new BoxCollider2D collider;

    private Animator animator;

    private InputMap input;

    private float inputStateMoveX;
    private bool inputStateJump;

    private bool isWallInFront;
    private bool isGrounded;

    private static readonly int idFVelY              = Animator.StringToHash("fVelY"             );

    private static readonly int idBIsMoving          = Animator.StringToHash("bIsMoving"         );
    private static readonly int idBIsGrounded        = Animator.StringToHash("bIsGrounded"       );

    private static readonly int idFIdleVariantChance = Animator.StringToHash("fIdleVariantChance");

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        collider = GetComponent<BoxCollider2D>();

        animator = GetComponent<Animator>();

        input = new();
    }

    private void Start()
    {
        inputStateMoveX = 0.0f;
        inputStateJump = false;

        isWallInFront = false;
        isGrounded = false;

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
        if (inputStateMoveX != 0.0f) transform.localScale = new Vector3(Mathf.Sign(inputStateMoveX), 1.0f, 1.0f);

        inputStateJump = input.Player.Jump.IsPressed();
    }

    private void FixedUpdate()
    {
        Vector2 posCheckForward = body.position + Vector2.right * collider.size / 2.0f * 1.01f * Mathf.Sign(transform.localScale.x);
        Vector2 posCheckGround = body.position + Vector2.down * collider.size * 0.99f;

        isWallInFront =
            Physics2D.Raycast(posCheckForward                                      , Vector2.right * Mathf.Sign(transform.localScale.x), 0.1f) ||
            Physics2D.Raycast(posCheckForward + Vector2.down * collider.size * 0.9f, Vector2.right * Mathf.Sign(transform.localScale.x), 0.1f);
        
        if (!isWallInFront) body.linearVelocityX = inputStateMoveX * 3.6f;

        isGrounded = Physics2D.Raycast(posCheckGround, Vector2.down, 0.1f);
        if (inputStateJump && isGrounded) body.AddForceY(3.6f, ForceMode2D.Impulse);

        Vector2 vel = body.linearVelocity;

        animator.SetBool(idBIsMoving, !Mathf.Approximately(vel.x, 0.0f));
        animator.SetFloat(idFVelY, vel.y);
    }

    private void OnDrawGizmosSelected()
    {
        if (body == null || collider != null) return;

        Vector2 posCheckForward = body.position + Vector2.right * collider.size / 2.0f * 1.01f * Mathf.Sign(transform.localScale.x);
        Vector2 posCheckGround = body.position + Vector2.down * collider.size * 0.99f; 
        
        Gizmos.color = Color.blue;

        Gizmos.DrawSphere(posCheckForward                                      , 0.1f);
        Gizmos.DrawSphere(posCheckForward + Vector2.down * collider.size * 0.9f, 0.1f);

        Gizmos.DrawSphere(posCheckGround , 0.1f);

        Gizmos.color = isWallInFront ? Color.green : Color.red;

        Gizmos.DrawLine(posCheckForward                                      , posCheckForward                                       + 0.1f * Mathf.Sign(transform.localScale.x) * Vector2.right);
        Gizmos.DrawLine(posCheckForward + Vector2.down * collider.size * 0.9f, posCheckForward + Vector2.down * collider.size * 0.9f + 0.1f * Mathf.Sign(transform.localScale.x) * Vector2.right);

        Gizmos.color = isGrounded ? Color.green : Color.red;
        Gizmos.DrawLine(posCheckGround, posCheckGround + Vector2.down * 0.1f);
    }

    private void RefreshIdleVariantChance()
    {
        float chance = Random.value;
        animator.SetFloat(idFIdleVariantChance, chance);
    }
}

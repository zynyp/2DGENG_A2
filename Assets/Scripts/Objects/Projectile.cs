using UnityEngine;
using Pathfinding;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CircleCollider2D))]
[RequireComponent(typeof(AIDestinationSetter))]
[RequireComponent(typeof(AIPath))]
public class Projectile : MonoBehaviour
{
    private Rigidbody2D body;
    private new CircleCollider2D collider;

    private AIDestinationSetter destSetter;
    private AIPath path;

    private Transform tSprite;
    private Animator animator;

    public Transform tOrigin;

    [SerializeField] private float speedMovePerSec = 6.4f;

    [SerializeField] private float damageOriginMin = 0.84f;
    [SerializeField] private float damageOriginMax = 1.16f;
    
    [SerializeField] private LayerMask maskTerrain;

    [SerializeField] private LayerMask maskPlayer;
    [SerializeField] private LayerMask maskEnemy;

    private bool pauseMovement;
    private bool targetOrigin;

    private static readonly int idTExplode = Animator.StringToHash("tExplode");

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        collider = GetComponent<CircleCollider2D>();

        destSetter = GetComponent<AIDestinationSetter>();
        path = GetComponent<AIPath>();

        tSprite = transform.GetChild(0);
        animator = tSprite.GetComponent<Animator>();
    }

    private void Start()
    {
        destSetter.target = tOrigin;
        path.enabled = false;

        pauseMovement = false;
        targetOrigin = false;
    }

    private void FixedUpdate()
    {
        if (!targetOrigin && !pauseMovement) transform.position += speedMovePerSec * Time.fixedDeltaTime * transform.right;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        bool shouldExplode = false;

        LayerMask mask = 1 << collision.gameObject.layer;

        if (mask == maskTerrain) shouldExplode = true;
        if (mask == (targetOrigin ? maskEnemy : maskPlayer))
        {
            shouldExplode = true;
            if (collision.gameObject.TryGetComponent<Bat>(out var b)) b.TakeDamage(Random.Range(damageOriginMin, damageOriginMax));
        }

        if (!shouldExplode) return;

        if (collision.transform == GameManager.Instance.Player.transform) GameManager.Instance.Player.GetHit();

        collider.enabled = false;

        animator.SetTrigger(idTExplode);
        AudioManager.Instance.PlayLocal(AudioManager.SOUND.PROJECTILE_EXPLODE, transform.position);

        animator.Update(0.0f);

        AnimatorStateInfo infoNext = animator.GetCurrentAnimatorStateInfo(0);
        Destroy(this.gameObject, infoNext.length);

        path.enabled = false;   
        pauseMovement = true;
    }

    public void ReturnBack()
    {
        body.bodyType = RigidbodyType2D.Static;

        path.enabled = true;
        targetOrigin = true;

        gameObject.layer = 0b1;
    }
}

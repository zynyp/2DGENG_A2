using UnityEngine;
using Pathfinding;

[RequireComponent(typeof(AIDestinationSetter))]
public class Projectile : MonoBehaviour
{
    private AIDestinationSetter destSetter;

    private Transform tSprite;
    private Animator animator;

    public Transform tOrigin;

    [SerializeField] private float speedMovePerSec = 2.4f;
    [SerializeField] private float speedRotateDegPerSec = 72.0f;

    private bool pauseMovement;
    private bool usePathfinder;

    private static readonly int idTExplode = Animator.StringToHash("tExplode");

    private void Awake()
    {
        destSetter = GetComponent<AIDestinationSetter>();

        tSprite = transform.GetChild(0);
        animator = tSprite.GetComponent<Animator>();
    }

    private void Start()
    {
        destSetter.enabled = false;

        pauseMovement = false;
        usePathfinder = false;
    }

    private void Update()
    {
        tSprite.localRotation *= Quaternion.AngleAxis(speedRotateDegPerSec * Time.deltaTime, Vector3.forward);
    }

    private void FixedUpdate()
    {
        if (!usePathfinder && !pauseMovement) transform.position += speedMovePerSec * Time.fixedDeltaTime * transform.right;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if
        (
            !collision.CompareTag("Terrain") &&

            !collision.CompareTag("Player") &&
            !collision.CompareTag( "Enemy")
        ) return;

        animator.SetTrigger(idTExplode);

        animator.Update(0.0f);

        AnimatorStateInfo infoNext = animator.GetCurrentAnimatorStateInfo(0);
        Destroy(this.gameObject, infoNext.length);

        pauseMovement = true;
    }

    public void ReturnBack()
    {
        destSetter.target = tOrigin;
        destSetter.enabled = true;
    }
}

using System.Collections.Generic;

using UnityEngine;
using Pathfinding;

[RequireComponent(typeof(AIDestinationSetter))]
public class Projectile : MonoBehaviour
{
    private AIDestinationSetter destSetter;

    private Transform tSprite;
    private Animator animator;

    public Transform tOrigin;

    [SerializeField] private float speedMovePerSec = 6.4f;

    [SerializeField] private List<LayerMask> maskExplode;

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
        destSetter.target = tOrigin;

        pauseMovement = false;
        usePathfinder = false;
    }

    private void FixedUpdate()
    {
        if (!usePathfinder && !pauseMovement) transform.position += speedMovePerSec * Time.fixedDeltaTime * transform.right;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        bool shouldExplode = false;

        foreach (LayerMask mask in maskExplode)
            if (mask == (1 << collision.gameObject.layer))
            {
                shouldExplode = true;
                break;
            }

        if (!shouldExplode) return;

        animator.SetTrigger(idTExplode);

        animator.Update(0.0f);

        AnimatorStateInfo infoNext = animator.GetCurrentAnimatorStateInfo(0);
        Destroy(this.gameObject, infoNext.length);

        pauseMovement = true;
    }

    public void ReturnBack()
    {
        destSetter.enabled = true;
    }
}

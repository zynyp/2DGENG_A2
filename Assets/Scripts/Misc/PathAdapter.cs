using UnityEngine;
using Pathfinding;
[RequireComponent(typeof(Seeker))]

[RequireComponent(typeof(AIDestinationSetter))]
public class PathAdapter : MonoBehaviour
{
    private AIDestinationSetter destSetter;
    private Seeker seeker;

    [SerializeField] private GraphMask maskGraphPrimary  ;
    [SerializeField] private GraphMask maskGraphSecondary;

    [SerializeField] private float distUseSecondaryPathMax = 1.2f;

    private void Awake()
    {
        destSetter = GetComponent<AIDestinationSetter>();
        seeker = GetComponent<Seeker>();
    }

    private void Update()
    {
        Transform tTarget = destSetter.target;

        GraphMask maskPrev = seeker.graphMask;

        float distToTarget = Vector2.Distance(transform.position, tTarget.position);
        seeker.graphMask = distToTarget > distUseSecondaryPathMax ? maskGraphPrimary : maskGraphSecondary;

        if (maskPrev != seeker.graphMask) seeker.StartPath(transform.position, tTarget.position);
    }
}

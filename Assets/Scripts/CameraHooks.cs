using UnityEngine;
using Unity.Cinemachine;

[RequireComponent(typeof(CinemachineCamera))]
[RequireComponent(typeof(CinemachinePositionComposer))]
public class CameraHooks : MonoBehaviour
{
    private new CinemachineCamera camera;
    private CinemachinePositionComposer composer;

    private Transform tTargetInitial;

    private void Awake()
    {
        camera = GetComponent<CinemachineCamera>();
        composer = GetComponent<CinemachinePositionComposer>();
    }

    private void Start()
    {
        tTargetInitial = camera.Target.TrackingTarget;
    }

    public void Focus(Transform tTarget)
    {
        camera.Follow = tTarget;
        composer.Composition.DeadZone.Enabled = false;
    }

    public void RevertToDefault()
    {
        camera.Follow = tTargetInitial;
        composer.Composition.DeadZone.Enabled = true;
    }
}

using UnityEngine;
using Unity.Cinemachine;

[RequireComponent(typeof(CinemachineCamera))]
[RequireComponent(typeof(CinemachinePositionComposer))]
[RequireComponent(typeof(CinemachineGroupFraming))]
public class CameraHooks : MonoBehaviour
{
    private new CinemachineCamera camera;

    private CinemachinePositionComposer composer;
    private CinemachineGroupFraming framing;

    private Transform tTargetInitial;

    private void Awake()
    {
        camera = GetComponent<CinemachineCamera>();

        composer = GetComponent<CinemachinePositionComposer>();
        framing = GetComponent<CinemachineGroupFraming>();
    }

    private void Start()
    {
        tTargetInitial = camera.Target.TrackingTarget;
        DontDestroyOnLoad(this.gameObject);
    }

    private void Update()
    {
        framing.enabled = camera.Target.TrackingTarget.GetComponent<CinemachineTargetGroup>() != null;
    }

    public void Focus(Transform tTarget)
    {
        camera.Follow = tTarget;
        LockCamera();
    }

    public void LockCamera()
    {
        composer.Composition.DeadZone.Enabled = false;
    }

    public void UnlockCamera()
    {
        composer.Composition.DeadZone.Enabled = true;
    }

    public void RevertToDefault()
    {
        camera.Follow = tTargetInitial;
        UnlockCamera();
    }
}

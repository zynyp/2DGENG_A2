using UnityEngine;

public class DeathZone : MonoBehaviour
{
    [SerializeField] private float timeAfterDamageTaken = 1.8f;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.transform != GameManager.Instance.Player.transform) return;

        GameManager.Instance.Player.GetHit();
        if (!GameManager.Instance.IsDead) Invoke(nameof(Respawn), timeAfterDamageTaken);

        GameManager.Instance.Input.Disable();
    }

    private void Respawn()
    {
        GameManager.Instance.RespawnPlayer();
        GameManager.Instance.Input.Enable();
    }
}

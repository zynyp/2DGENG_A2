using UnityEngine;

public class DeathZone : MonoBehaviour
{
    [SerializeField] private float timeAfterDamageTaken = 1.8f;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.transform != GameManager.Instance.Player.transform) return;

        GameManager.Instance.TakeDamage();
        Invoke(nameof(Respawn), timeAfterDamageTaken);
    }

    private void Respawn()
    {
        GameManager.Instance.RespawnPlayer();
    }
}

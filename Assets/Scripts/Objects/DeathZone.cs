using UnityEngine;

public class DeathZone : MonoBehaviour
{
    [SerializeField] private float timeAfterDamageTaken = 1.8f;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.transform != GameManager.Instance.Player.transform) return;

        GameManager.Instance.TakeDamage(true);
        AudioManager.Instance.PlayGlobal(AudioManager.SOUND.PLAYER_GET_HIT);

        Invoke(nameof(Respawn), timeAfterDamageTaken);
    }

    private void Respawn()
    {
        GameManager.Instance.RespawnPlayer();
    }
}

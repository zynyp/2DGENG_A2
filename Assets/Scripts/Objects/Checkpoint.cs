using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour
{
    private new Collider2D collider;

    private void Awake()
    {
        collider = GetComponent<Collider2D>();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.transform != GameManager.Instance.Player.transform) return;

        collider.enabled = false;
        Destroy(transform.parent.GetChild(0).gameObject);
    }
}

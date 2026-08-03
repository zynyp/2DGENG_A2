using UnityEngine;

public class Checkpoint : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.transform != GameManager.Instance.Player.transform) return;
        Destroy(transform.parent.GetChild(0).gameObject);
    }
}

using System;

using UnityEngine;
using UnityEngine.Events;

public class Collectable : MonoBehaviour
{
    private new SpriteRenderer renderer;
    private Transform tSprite;

    [SerializeField] private DataCollectable data;

    [SerializeField] private float bobDist = 0.06f;
    [SerializeField] private float bobSpeed = 5.6f;

    private readonly UnityEvent<DataCollectable> onCollect = new();

    private void Awake()
    {
        renderer = GetComponentInChildren<SpriteRenderer>();
        tSprite = renderer.transform;
    }

    private void OnEnable()
    {
        GameObject[] oPlayers = GameObject.FindGameObjectsWithTag("Player");

        foreach (GameObject oPlayer in oPlayers)
            if (oPlayer.TryGetComponent<Player>(out var p))
            {
                UnityAction<DataCollectable> action = data.type switch
                {
                    DataCollectable.TYPE.GEM => p.CollectGem,

                    DataCollectable.TYPE.POTION_HEAL => p.Heal,
                    DataCollectable.TYPE.POTION_LEAP => p.ConsumeLeap,
                    DataCollectable.TYPE.POTION_RUSH => p.ConsumeRush,

                    _ => null
                };

                onCollect.AddListener(action);
            }
    }

    private void OnDisable()
    {
        onCollect.RemoveAllListeners();
    }

    private void Update()
    {
        tSprite.position = new Vector2(0.0f, Mathf.Sin(Time.time * bobSpeed) * bobDist);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.transform.GetComponent<Player>() == null) return;
        onCollect.Invoke(data);

        Destroy(this.gameObject);
    }

    private void OnValidate()
    {
        if (renderer == null) renderer = GetComponentInChildren<SpriteRenderer>();
        renderer.sprite = data.sprite;
    }
}

using UnityEngine;
using UnityEngine.Events;
using UnityEditor;

public class Collectable : MonoBehaviour
{
    private new SpriteRenderer renderer;
    private Transform tSprite;

    [SerializeField] private DataCollectable data;

    [SerializeField] private float consumeDurationSecs = 0.5f;

    [SerializeField] private float consumeScaleIncreasePerSec = 2.4f;
    [SerializeField] private float consumeFadePerSec = 3.2f;

    [SerializeField] private Transform tKeyTarget;

    private Vector2 posInitial;

    [SerializeField] private float timeMove2TargetDurationSecs = 1.2f;
    private float timeMove2TargetCurrSecs;

    [SerializeField] private float bobDist = 0.06f;
    [SerializeField] private float bobSpeed = 5.6f;

    private bool hasBeenCollected;
    private bool isBeingConsumed;

    private readonly UnityEvent<DataCollectable> onCollect = new();

    private void Awake()
    {
        renderer = GetComponentInChildren<SpriteRenderer>();
        tSprite = renderer.transform;
    }

    private void Start()
    {
        posInitial = transform.position;

        timeMove2TargetCurrSecs = -1.0f;

        hasBeenCollected = false;
        isBeingConsumed = false;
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
        if (!hasBeenCollected) tSprite.localPosition = new Vector2(0.0f, Mathf.Sin(Time.time * bobSpeed) * bobDist);
        if (isBeingConsumed)
        {
            Vector2 scale = tSprite.localScale;
            scale += consumeScaleIncreasePerSec * Time.deltaTime * Vector2.one;

            tSprite.localScale = scale;

            Color color = renderer.color;

            color.a -= consumeFadePerSec * Time.deltaTime;
            renderer.color = color;
        }

        if (timeMove2TargetCurrSecs >= 0.0f) timeMove2TargetCurrSecs += Time.deltaTime;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (hasBeenCollected || collision.transform.GetComponent<Player>() == null) return;
        hasBeenCollected = true;

        onCollect.Invoke(data);

        bool isKey = data.type == DataCollectable.TYPE.KEY;

        Invoke(nameof(GetConsumed), isKey ? timeMove2TargetDurationSecs : 0.0f);
        if (isKey)
        {
            timeMove2TargetCurrSecs = 0.0f;

            InvokeRepeating(nameof(MoveToTarget), 0.0f, 0.01f);
            Invoke(nameof(UnlockTarget), timeMove2TargetDurationSecs);
        }

        if (data.type == DataCollectable.TYPE.END_EYE)
        {
            // TODO: show end screen
        }
    }

    private void OnValidate()
    {
        if (data == null) return;

        if (renderer == null) renderer = GetComponentInChildren<SpriteRenderer>();
        renderer.sprite = data.sprite;
    }

    private void GetConsumed()
    {
        isBeingConsumed = true;
        Destroy(this.gameObject, consumeDurationSecs);
    }

    private void UnlockTarget()
    {
        // TODO: unlock gate
    }

    private void MoveToTarget()
    {
        transform.position = Vector2.Lerp(posInitial, tKeyTarget.position, timeMove2TargetCurrSecs / timeMove2TargetDurationSecs);
    }
}

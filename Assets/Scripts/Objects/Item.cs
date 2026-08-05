using UnityEngine;

public class Item : MonoBehaviour
{
    public enum TYPE
    {
        KEY,

        GEM,

        POTION_HEAL,
        POTION_LEAP,
        POTION_RUSH,

        END_EYE
    }

    private new SpriteRenderer renderer;
    private Transform tSprite;

    [SerializeField] private DataItem data;

    [SerializeField] private float consumeDurationSecs = 0.5f;

    [SerializeField] private float consumeScaleIncreasePerSec = 2.4f;
    [SerializeField] private float consumeFadePerSec = 3.2f;

    private Vector2 posInitial;

    [SerializeField] private float timeMove2TargetDurationSecs = 1.2f;
    private float timeMove2TargetCurrSecs;

    [SerializeField] private float bobDist = 0.06f;
    [SerializeField] private float bobSpeed = 5.6f;

    private Transform tTargetGate;

    private bool hasBeenCollected;
    private bool isBeingConsumed;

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

    private void Update()
    {
        if (!hasBeenCollected) tSprite.localPosition = new Vector2(0.0f, Mathf.Sin(Time.time * bobSpeed) * bobDist);
        if (isBeingConsumed)
        {
            Vector2 scale = tSprite.localScale;
            scale += consumeScaleIncreasePerSec * Time.deltaTime * Vector2.one;

            tSprite.localScale = scale;

            Color color = Color.white;
            
            color.a = Mathf.Max(renderer.color.a - consumeFadePerSec * Time.deltaTime, 0.0f);
            renderer.color = color;
        }

        if (timeMove2TargetCurrSecs >= 0.0f) timeMove2TargetCurrSecs += Time.deltaTime;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (hasBeenCollected || GameManager.Instance.Player.transform != collision.transform) return;
        hasBeenCollected = true;

        bool skipNextSteps = false;
        bool playCollectInsteadOfUse = false;

        switch (data.type)
        {
            case TYPE.KEY:
            {
                tTargetGate = GameObject.Find("Gate").transform;

                timeMove2TargetCurrSecs = 0.0f;

                Invoke(nameof(GetConsumed), timeMove2TargetDurationSecs);

                InvokeRepeating(nameof(MoveToTarget), 0.0f, 0.01f);
                Invoke(nameof(UnlockTarget), timeMove2TargetDurationSecs);

                skipNextSteps = true;

                AudioManager.Instance.PlayLocal(data.soundCollect, transform.position);

                break;
            }

            case TYPE.GEM:
            {
                GameManager.Instance.TakeGem();
                break;
            }

            case TYPE.POTION_HEAL:
            {
                GameManager.Instance.Heal();
                break;
            }

            case TYPE.POTION_LEAP:
            case TYPE.POTION_RUSH:
            {
                GameManager.Instance.TakeItem(data.type);

                playCollectInsteadOfUse = true;
                break;
            }

            case TYPE.END_EYE:
            {
                GameManager.Instance.EndGame();
                break;
            }
        }

        if (skipNextSteps) return;

        GetConsumed(playCollectInsteadOfUse);
    }

    private void OnValidate()
    {
        if (data == null) return;

        if (renderer == null) renderer = GetComponentInChildren<SpriteRenderer>();
        renderer.sprite = data.sprite;
    }

    public void ChangeType(TYPE item)
    {
        data = DataItem.GetDataItem(item);
        renderer.sprite = data.sprite;
    }

    private void GetConsumed()
    {
        GetConsumed(false);
    }

    private void GetConsumed(bool playCollectInsteadOfUse)
    {
        isBeingConsumed = true;
        Destroy(this.gameObject, consumeDurationSecs);

        AudioManager.Instance.PlayLocal(playCollectInsteadOfUse ? data.soundCollect : data.soundUse, transform.position);
    }

    private void UnlockTarget()
    {
        Destroy(tTargetGate.gameObject);
    }

    private void MoveToTarget()
    {
        if (tTargetGate == null || tTargetGate.gameObject == null) return;
        transform.position = Vector2.Lerp(posInitial, tTargetGate.position, timeMove2TargetCurrSecs / timeMove2TargetDurationSecs);
    }
}

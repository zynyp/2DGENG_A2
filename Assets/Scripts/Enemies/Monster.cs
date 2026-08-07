using System;
using System.Collections.Generic;

using UnityEngine;

using Random = UnityEngine.Random;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public class Monster : MonoBehaviour
{
    public enum STATE
    {
        IDLE,

        CHASE,
        ATTACK,

        DEAD
    }

    private Rigidbody2D body;
    private Animator animator;

    [SerializeField] private Healthbar healthBar;
    [SerializeField] private float healthMax = 3.6f;

    [SerializeField] private float speedMoveMax = 2.2f;
    [SerializeField] private float showMovingMin = 0.6f;

    [SerializeField] private float xDiffMoveMin = 0.84f;
    [SerializeField] private float xDiffStopChasing = 0.72f;

    [SerializeField] private float xDiffStartActionFactor = 0.56f;

    [SerializeField] private float yDiffCanAttack = 1.12f;

    public Vector2 posPatrolArea;
    public float distPatrolArea;

    [SerializeField] private float durationAttackCooldownSecs = 2.0f;
    [SerializeField] private float durationAttackCooldownStartSecs = 1.2f;
    [SerializeField] private float durationAttackCooldownStartAnimSecs = 0.4f;

    [SerializeField] private float durationSpawnDelaySecs = 1.5f;
    
    [SerializeField] private float timeDespawnAfterDeathSecs = 1.16f;
    [SerializeField] private float timeSpawnItemBeforeDespawnSecs = 0.4f;

    [SerializeField] private Transform tCheckAttack;
    [SerializeField] private float distCheckAttack = 0.36f;

    [SerializeField] private GameObject pfItem;
    [SerializeField] private List<Item.TYPE> items;

    private STATE state;
    private STATE statePrev;

    private float healthCurr;

    private float timeAttackCooldownSecs;
    private float timeSpawnDelaySecs;

    private bool isPlayingAnimAttack;

    private static readonly int idBIsMoving    = Animator.StringToHash("bIsMoving"   );

    private static readonly int idTAttack = Animator.StringToHash("tAttack");
    private static readonly int idTHit    = Animator.StringToHash("tHit"   );
    private static readonly int idTDie    = Animator.StringToHash("tDie"   );

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
    }

    private void Start()
    {
        StartCoroutine(GameManager.WaitUntilReady(() =>
        {
            Transform tPlayer = GameManager.Instance.Player.transform;

            float distance = Vector2.Distance(tPlayer.position, posPatrolArea);

            state = distance > distPatrolArea ? STATE.IDLE : STATE.CHASE;
            statePrev = (STATE)Enum.GetValues(typeof(STATE)).Length;
        }));

        healthBar.healthMax = healthMax;
        healthCurr = healthMax;

        timeAttackCooldownSecs = 0.0f;
        timeSpawnDelaySecs = 0.0f;

        isPlayingAnimAttack = false;
    }

    private void Update()
    {
        if (statePrev != state)
        {
            statePrev = state;

            // setup new state
            switch (state)
            {
                case STATE.IDLE:
                {
                    animator.Update(0.0f);
                    animator.speed = 0.0f;

                    break;
                }
            }
        }

        Transform tPlayer = GameManager.Instance.Player.transform;
        float xDiff = tPlayer.position.x - transform.position.x;

        // do current state
        switch (state)
        {
            case STATE.IDLE:
            {
                float distance = Vector2.Distance(tPlayer.position, transform.position);
                if (distance < distPatrolArea && !GameManager.Instance.IsDead) 
                {
                    state = STATE.CHASE;
                    timeSpawnDelaySecs = durationSpawnDelaySecs;

                    animator.speed = 1.0f;

                    AudioManager.Instance.PlayLocal(AudioManager.SOUND.GROUND_POP_OUT, transform.position);
                }

                break;
            }

            case STATE.CHASE:
            {
                float yDiff = tPlayer.position.y - transform.position.y;

                if (Mathf.Abs(xDiff) < xDiffMoveMin && Mathf.Abs(yDiff) < yDiffCanAttack && !GameManager.Instance.IsDead)
                {
                    state = STATE.ATTACK;

                    timeAttackCooldownSecs = durationAttackCooldownStartSecs;
                    isPlayingAnimAttack = false;
                }

                break;
            }

            case STATE.ATTACK:
            {
                if (timeAttackCooldownSecs > 0.0f)
                {
                    if (timeAttackCooldownSecs < durationAttackCooldownStartAnimSecs && !isPlayingAnimAttack)
                    {
                        animator.SetTrigger(idTAttack);
                        isPlayingAnimAttack = true;
                    }

                    break;
                }

                if (Mathf.Abs(xDiff) > xDiffMoveMin || GameManager.Instance.IsDead) state = GameManager.Instance.IsDead ? STATE.IDLE : STATE.CHASE;
                else
                {
                    Collider2D[] hitColliders = Physics2D.OverlapCircleAll(tCheckAttack.position, distCheckAttack);
                    foreach (Collider2D collider in hitColliders)
                    {
                        if (collider.transform != GameManager.Instance.Player.transform) continue;
                        GameManager.Instance.Player.GetHit();
                    }

                    timeAttackCooldownSecs = durationAttackCooldownSecs;
                    isPlayingAnimAttack = false;
                }

                break;
            }
        }

        transform.localScale = new Vector3(Mathf.Sign(xDiff), 1.0f, 1.0f);

        if (healthBar != null)
        {
            healthBar.healthCurr = healthCurr;

            Vector3 scaleHealthbar = healthBar.transform.localScale;
            scaleHealthbar.x = Mathf.Abs(scaleHealthbar.x) / transform.localScale.x;

            healthBar.transform.localScale = scaleHealthbar;
        }

        timeAttackCooldownSecs -= Time.deltaTime;
        timeSpawnDelaySecs -= Time.deltaTime;
    }

    private void FixedUpdate()
    {
        Transform tPlayer = GameManager.Instance.Player.transform;

        Vector2 posPrev = body.position;
        Vector2 pos     = body.position;

        // do current state
        switch (state)
        {
            case STATE.CHASE:
            {
                if (timeSpawnDelaySecs > 0.0f) break;

                float xDiff = tPlayer.position.x - transform.position.x;
                pos.x += Mathf.Sign(xDiff) * Mathf.Min(Mathf.Abs(xDiff) - xDiffStopChasing * xDiffStartActionFactor, speedMoveMax) * Time.fixedDeltaTime;

                body.position = pos;

                break;
            }
        }

        animator.SetBool(idBIsMoving, Mathf.Abs(pos.x - posPrev.x) > showMovingMin);
    }

    private void OnDrawGizmosSelected()
    {
        Transform tPlayer = GameManager.Instance == null ? null : GameManager.Instance.Player.transform;

        Gizmos.color = Color.blue;
        Gizmos.DrawSphere(posPatrolArea, 0.1f);

        Gizmos.color = tPlayer == null || Vector2.Distance(tPlayer.position, transform.position) > distPatrolArea ? Color.red : Color.green;
        Gizmos.DrawWireSphere(posPatrolArea, distPatrolArea);

        Gizmos.color = Color.blue;
        Gizmos.DrawSphere(tCheckAttack.position, 0.1f);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(tCheckAttack.position, distCheckAttack);
    }

    public void TakeDamage(float damage)
    {
        bool isDead = healthCurr < 0.0f;
        if (isDead) return;

        healthCurr -= damage;
        
        isDead = healthCurr < 0.0f;
        if (isDead)
        {
            state = STATE.DEAD;

            Destroy(this.gameObject, timeDespawnAfterDeathSecs);

            Destroy(healthBar.gameObject);
            healthBar = null;

            Destroy(this.gameObject, timeDespawnAfterDeathSecs);
            if (items.Count > 0) Invoke(nameof(SpawnItem), timeDespawnAfterDeathSecs - timeSpawnItemBeforeDespawnSecs);

            if (healthBar != null && healthBar.gameObject != null)
            {
                Destroy(healthBar.gameObject);
                healthBar = null;
            }
        }

        animator.SetTrigger(isDead ? idTDie : idTHit);
        AudioManager.Instance.PlayLocal(isDead ? AudioManager.SOUND.ENEMY_FINAL_BLOW_SMALL : AudioManager.SOUND.ENEMY_HIT_SMALL, transform.position);
    }

    private void SpawnItem()
    {
        GameObject item = Instantiate(pfItem);

        item.transform.position = transform.position;
        if (item.TryGetComponent<Item>(out var i)) i.ChangeType(items[Mathf.FloorToInt(Random.Range(0, items.Count))]);

        item.SetActive(true);
    }
}

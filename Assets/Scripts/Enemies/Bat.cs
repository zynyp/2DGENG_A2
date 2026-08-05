using System;
using System.Collections.Generic;

using UnityEngine;

using Random = UnityEngine.Random;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CircleCollider2D))]
[RequireComponent(typeof(Animator))]
public class Bat : MonoBehaviour
{
    public enum STATE
    { 
        IDLE,

        FLY,
        CHASE,

        ATTACK_SHOOT,
        ATTACK_DIVE,

        DEAD
    }

    private Rigidbody2D body;
    private new CircleCollider2D collider;

    private Animator animator;

    [SerializeField] private float distCheck = 0.24f;
    [SerializeField] private LayerMask maskTerrain;

    [SerializeField] private float healthMax = 2.7f;

    [SerializeField] private Vector2 posPatrolArea;

    [SerializeField] private float distPatrolArea;
    [SerializeField] private float distStartFlying = 8.4f;

    [SerializeField] private float idleGravityFactor = 0.54f;

    [SerializeField] private float speedMaxFly = 1.6f;
    [SerializeField] private float speedMaxChase = 5.6f;

    [SerializeField] private float speedDiveAttack = 8.4f;

    [SerializeField] private float heightFlyFromPlayer = 2.8f;

    [SerializeField] private float xDiffStartChasing = 5.4f;
    [SerializeField] private float xDiffStopChasing = 2.4f;

    [SerializeField] private float xDiffStartActionFactor = 0.84f;

    [SerializeField] private float yDiffCanDoFlyActionMax = 0.6f;

    [SerializeField] private float rangeDoDiveAttack = 0.6f;

    [SerializeField] private float durationFlyActionDelaySecs = 1.0f;
    [SerializeField] private float durationFlyActionFromShootDelaySecs = 2.4f;

    [SerializeField] private float durationDiveDelaySecs  = 0.18f;

    [SerializeField] private float durationRangeMinShootDelaySecs = 0.64f;
    [SerializeField] private float durationRangeMaxShootDelaySecs = 1.2f;

    [SerializeField] private float timeDespawnAfterDeathSecs = 1.75f;
    [SerializeField] private float timeSpawnItemBeforeDespawnSecs = 0.4f;

    [SerializeField] private Healthbar healthBar;

    [SerializeField] private GameObject pfItem;
    [SerializeField] private List<Item.TYPE> items;

    [SerializeField] private GameObject pfProjectile;
    [SerializeField] private Transform tSpawnProjectile;

    private STATE state;
    private STATE statePrev;

    private bool isGrounded;

    private float healthCurr;

    private float timeFlyActionDelaySecs;

    private float timeDiveDelaySecs ;
    private float timeShootDelaySecs;

    private static readonly int idBIsFlying = Animator.StringToHash("bIsFlying");

    private static readonly int idTDive    = Animator.StringToHash("tDive"   );
    private static readonly int idTAttack  = Animator.StringToHash("tAttack" );
    private static readonly int idTRelease = Animator.StringToHash("tRelease");
    private static readonly int idTDie     = Animator.StringToHash("tDie"    );

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        collider = GetComponent<CircleCollider2D>();

        animator = GetComponent<Animator>();
    }

    private void Start()
    {
        StartCoroutine(GameManager.WaitUntilReady(() =>
        {
            Transform tPlayer = GameManager.Instance.Player.transform;

            float distance = Vector2.Distance(tPlayer.position, transform.position);

            state = distance > distStartFlying ? STATE.IDLE : STATE.FLY;
            statePrev = (STATE)Enum.GetValues(typeof(STATE)).Length;
        }));

        isGrounded = false;

        healthBar.healthMax = healthMax;
        healthCurr = healthMax;

        timeFlyActionDelaySecs = 0.0f;

        timeDiveDelaySecs  = 0.0f;
        timeShootDelaySecs = 0.0f;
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
                    body.gravityScale = idleGravityFactor;
                    break;
                }

                case STATE.FLY:
                case STATE.CHASE:

                case STATE.ATTACK_SHOOT:
                case STATE.ATTACK_DIVE:

                case STATE.DEAD:
                {
                    body.gravityScale = 0.0f;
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
                body.gravityScale = 0.6f;
                animator.SetBool(idBIsFlying, !isGrounded);

                float distance = Vector2.Distance(tPlayer.position, transform.position);
                if (distance < distStartFlying && !GameManager.Instance.IsDead) state = STATE.FLY;

                break;
            }

            case STATE.FLY  :
            case STATE.CHASE:
            {
                animator.SetBool(idBIsFlying, !isGrounded);
                    
                float distance = Vector2.Distance(tPlayer.position, posPatrolArea);
                if (distance > distPatrolArea || GameManager.Instance.IsDead) state = STATE.IDLE;

                if (state == STATE.FLY)
                {
                    if (timeFlyActionDelaySecs > 0.0f) break;

                    if (Mathf.Abs(xDiff) > xDiffStartChasing)
                    {
                        state = STATE.CHASE;
                        break;
                    }

                    float yDiff = (tPlayer.position.y + heightFlyFromPlayer) - transform.position.y;
                    if (Mathf.Abs(yDiff) > yDiffCanDoFlyActionMax) break;
                        
                    if (xDiffStopChasing - rangeDoDiveAttack < Mathf.Abs(xDiff) && Mathf.Abs(xDiff) < xDiffStopChasing + rangeDoDiveAttack)
                    {
                        state = STATE.ATTACK_DIVE;
                        timeDiveDelaySecs = durationDiveDelaySecs;

                        animator.SetTrigger(idTDive);

                        AudioManager.Instance.PlayLocal(AudioManager.SOUND.DIVE_DOWN_SWOSH, transform.position, durationDiveDelaySecs);
                    }
                    else
                    {
                        state = STATE.ATTACK_SHOOT;
                        timeShootDelaySecs = Random.Range(durationRangeMinShootDelaySecs, durationRangeMaxShootDelaySecs);

                        animator.SetTrigger(idTAttack);

                        AudioManager.Instance.PlayLocal(AudioManager.SOUND.PROJECTILE_PREPARE, transform.position);
                    }
                }

                if (state == STATE.CHASE)
                    if (Mathf.Abs(xDiff) < xDiffStopChasing) 
                    {
                        state = STATE.FLY;
                        timeFlyActionDelaySecs = durationFlyActionDelaySecs;
                    }

                break;
            }

            case STATE.ATTACK_DIVE:
            {
                if (isGrounded) 
                {
                    state = STATE.FLY;
                    timeFlyActionDelaySecs = durationFlyActionDelaySecs;

                    if (Vector2.Distance(GameManager.Instance.Player.transform.position, transform.position) < collider.radius) GameManager.Instance.Player.GetHit();
                }

                break;
            }

            case STATE.ATTACK_SHOOT:
            {
                if (timeShootDelaySecs > 0.0f) break;

                state = STATE.FLY;
                timeFlyActionDelaySecs = durationFlyActionFromShootDelaySecs;

                animator.SetTrigger(idTRelease);

                Vector2 dirToPlayer = (tPlayer.position - tSpawnProjectile.position).normalized;

                float angToPlayerDeg = Mathf.Atan2(dirToPlayer.y, dirToPlayer.x) * Mathf.Rad2Deg;

                GameObject projectile = Instantiate(pfProjectile);
                projectile.transform.SetPositionAndRotation(tSpawnProjectile.position, Quaternion.AngleAxis(angToPlayerDeg, Vector3.forward));
                
                if (projectile.TryGetComponent<Projectile>(out var p)) p.tOrigin = this.transform;

                projectile.SetActive(true);

                break;
            }
        }

        if (state != STATE.ATTACK_DIVE) transform.localScale = new Vector3(Mathf.Sign(xDiff), 1.0f, 1.0f);

        if (healthBar != null)
        {
            healthBar.healthCurr = healthCurr;

            Vector3 scaleHealthbar = healthBar.transform.localScale;
            scaleHealthbar.x = Mathf.Abs(scaleHealthbar.x) / transform.localScale.x;

            healthBar.transform.localScale = scaleHealthbar;
        }    

        timeFlyActionDelaySecs -= Time.deltaTime;

        timeDiveDelaySecs  -= Time.deltaTime;
        timeShootDelaySecs -= Time.deltaTime;
    }

    private void FixedUpdate()
    {
        Vector2 posCheckGround = body.position + Vector2.down * collider.radius * 0.9f + collider.offset;
        isGrounded = Physics2D.Raycast(posCheckGround, Vector2.down, distCheck, maskTerrain);

        Transform tPlayer = GameManager.Instance.Player.transform;

        // do current state
        switch (state)
        {
            case STATE.FLY  :
            case STATE.CHASE:

            case STATE.ATTACK_SHOOT:
            {
                float yDiff = (tPlayer.position.y + heightFlyFromPlayer) - transform.position.y;

                Vector2 pos = body.position;
                pos.y += Mathf.Sign(yDiff) * Mathf.Min(Mathf.Abs(yDiff), speedMaxFly) * Time.fixedDeltaTime;

                if (state == STATE.CHASE)
                {
                    float xDiff = tPlayer.position.x - transform.position.x;
                    pos.x += Mathf.Sign(xDiff) * Mathf.Min(Mathf.Abs(xDiff) - xDiffStopChasing * xDiffStartActionFactor, speedMaxChase) * Time.fixedDeltaTime;
                }

                body.position = pos;
                
                break;
            }

            case STATE.ATTACK_DIVE:
            {
                if (timeDiveDelaySecs > 0.0f) break;

                Vector2 pos = body.position;
                pos += speedDiveAttack * Time.fixedDeltaTime * Vector2.Normalize(Vector2.right * transform.localScale.x + Vector2.down);

                body.position = pos;

                break;
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (body == null) body = GetComponent<Rigidbody2D>();
        if (collider == null) collider = GetComponent<CircleCollider2D>();
        
        Vector2 posCheckGround = body.position + Vector2.down * collider.radius + collider.offset;

        Gizmos.color = Color.blue;
        Gizmos.DrawSphere(posCheckGround, distCheck);
        
        Gizmos.color = isGrounded ? Color.green : Color.red;
        Gizmos.DrawLine(posCheckGround, posCheckGround + distCheck * Vector2.down);

        Transform tPlayer = GameManager.Instance == null ? null : GameManager.Instance.Player.transform;

        Gizmos.color = Color.blue;
        Gizmos.DrawSphere(posPatrolArea, 0.1f);
       
        Gizmos.color = tPlayer == null || Vector2.Distance(tPlayer.position, transform.position) > distStartFlying ? Color.red : Color.green;
        Gizmos.DrawWireSphere(transform.position, distStartFlying);

        Gizmos.color = tPlayer == null || Vector2.Distance(tPlayer.position, transform.position) > distPatrolArea ? Color.red : Color.green;
        Gizmos.DrawWireSphere(posPatrolArea, distPatrolArea);

        Gizmos.color = Color.blue;
        Gizmos.DrawSphere(tSpawnProjectile.position, 0.1f);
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

            animator.SetTrigger(idTDie);

            Destroy(this.gameObject, timeDespawnAfterDeathSecs);
            if (items.Count > 0) Invoke(nameof(SpawnItem), timeDespawnAfterDeathSecs - timeSpawnItemBeforeDespawnSecs);

            if (healthBar != null && healthBar.gameObject != null)
            {
                Destroy(healthBar.gameObject);
                healthBar = null;
            }
        }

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

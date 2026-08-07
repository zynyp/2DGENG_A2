using System;
using System.Collections.Generic;

using UnityEngine;

using Random = UnityEngine.Random;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CapsuleCollider2D))]
public class KingBoss : MonoBehaviour
{
    public enum STATE
    {
        IDLE,

        CHASE,
        ATTACK,

        CHARGE,
        TELEPORT,
        SUMMON,

        DEAD
    }

    private Rigidbody2D body;
    private new CapsuleCollider2D collider;

    private Animator animator;

    [SerializeField] private Transform tSprite;

    [SerializeField] private Vector2 posArena;
    [SerializeField] private Vector2 sizeArena;

    [SerializeField] private LayerMask maskTerrain;
    [SerializeField] private float distCheckCollider = 0.24f;

    [SerializeField] private float stepCheckIsInTerrain = 0.1f;

    private float timePostNoActionSecs;

    [SerializeField] private float durationChargePostNoActionSecs = 1.12f;

    [SerializeField] private float durationTeleportMovePostNoActionSecs = 1.92f;
    [SerializeField] private float durationSummonEnemiesPostNoActionSecs = 2.24f;

    [SerializeField] private float speedMoveMax = 2.8f;

    [SerializeField] private float xDiffMoveMin = 1.64f;
    [SerializeField] private float xDiffStopChasing = 1.36f;

    [SerializeField] private float xDiffStartActionFactor = 0.72f;

    [SerializeField] private float yDiffCanAttack = 1.12f;

    [SerializeField] private float jumpMaxSecs = 0.04f;
    [SerializeField] private float jumpAmt     = 2.4f;

    [SerializeField] private float healAmtMin = 1.8f;
    [SerializeField] private float healAmtMax = 4.2f;

    [SerializeField] private float xDiffTeleportProximityMin = 0.48f;
    [SerializeField] private float xDiffTeleportMoveMin = 5.6f;

    [SerializeField] private float xDiffTeleportNearPlayerMin = 2.4f;
    [SerializeField] private float xDiffTeleportNearPlayerMax = 3.2f;

    [SerializeField] private float xDiffSummonEnemiesMin = 3.6f;
    [SerializeField] private float xDiffSummonEnemiesMax = 6.4f;

    [SerializeField] private float durationAttackCooldownSecs = 2.0f;
    [SerializeField] private float durationAttackCooldownStartSecs = 1.2f;
    [SerializeField] private float durationAttackCooldownStartAnimSecs = 0.4f;

    [SerializeField] private float durationChargeDelaySecs = 0.56f;

    [SerializeField] private float durationTeleportMoveDelaySecs  = 0.92f;
    [SerializeField] private float durationSummonEnemiesDelaySecs = 0.84f;

    [SerializeField] private List<GameObject> pfEnemies;

    [SerializeField] private uint nEnemiesToSummonMin = 2;
    [SerializeField] private uint nEnemiesToSummonMax = 3;

    [SerializeField] private float distBatDetectPlayer = 6.4f;

    [SerializeField] private float percentHealthPanic = 0.32f;

    [SerializeField] private float chanceToHealAgain   = 0.20f;
    [SerializeField] private float chanceToSummonAgain = 0.08f;

    [SerializeField] private Transform tCheckAttack;
    [SerializeField] private float distCheckAttack = 0.36f;

    [SerializeField] private Healthbar healthBar;

    [SerializeField] private float healthMax = 27.0f;
    private float healthCurr;

    [SerializeField] private float durationDespawnAfterDeathSecs = 2.42f;
    [SerializeField] private float durationSpawnItemBeforeDespawnSecs = 0.84f;

    [SerializeField] private GameObject pfItem;
    [SerializeField] private List<Item.TYPE> items;

    [SerializeField] private Vector2 offsetSpawnItem;

    private STATE state;
    private STATE statePrev;

    private float timeFallingSecs;
    private float timeAttackCooldownSecs;

    private bool isGrounded;
    private bool isMoving  ;

    private bool isWallInFront;

    private bool hasSummoned;

    private bool isPlayingAnimAttack;

    private static readonly int idTAttack = Animator.StringToHash("tAttack");
    private static readonly int idTCharge = Animator.StringToHash("tCharge");

    private static readonly int idTTeleport = Animator.StringToHash("tTeleport");
    private static readonly int idTSummon = Animator.StringToHash("tSummon");

    private static readonly int idBIsDead = Animator.StringToHash("bIsDead");
    private static readonly int idBIsGrounded = Animator.StringToHash("bIsGrounded");
    private static readonly int idBIsMoving = Animator.StringToHash("bIsMoving");

    private static readonly int idFVelY = Animator.StringToHash("fVelY");

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        collider = GetComponent<CapsuleCollider2D>();

        animator = tSprite.GetComponent<Animator>();
    }

    private void Start()
    {
        state = STATE.IDLE;
        statePrev = (STATE)Enum.GetValues(typeof(STATE)).Length;

        timeFallingSecs = 0.0f;

        isGrounded = false;
        isMoving   = false;

        isWallInFront = false;

        hasSummoned = false;

        timePostNoActionSecs = 0.0f;
        timeAttackCooldownSecs = 0.0f;

        healthBar.healthMax = healthMax;
        healthCurr = healthMax;
    }

    private void Update()
    {
        if (!DataKingBossAnim.IsReady) return;

        if (statePrev != state)
        {
            statePrev = state;

            // setup new state
            switch (state)
            {
                case STATE.CHARGE:
                {
                    timePostNoActionSecs = durationChargePostNoActionSecs;

                    Invoke(nameof(Heal), durationChargeDelaySecs);

                    animator.SetTrigger(idTCharge);

                    break;
                }

                case STATE.TELEPORT:
                {
                    timePostNoActionSecs = durationTeleportMovePostNoActionSecs;

                    Invoke(nameof(SearchAndTelportCloseToPlayer), durationTeleportMoveDelaySecs);

                    animator.SetBool(idBIsDead, false);
                    animator.SetTrigger(idTTeleport);

                    break;
                }

                case STATE.SUMMON:
                {
                    timePostNoActionSecs = durationSummonEnemiesPostNoActionSecs;

                    Invoke(nameof(SummonRandomEnemies), durationSummonEnemiesDelaySecs);

                    animator.SetTrigger(idTSummon);

                    break;
                }

                case STATE.DEAD:
                {
                    animator.SetBool(idBIsDead, true);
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
            case STATE.CHASE:
            {
                tSprite.localScale = new Vector3(Mathf.Sign(xDiff), 1.0f, 1.0f);

                if (timePostNoActionSecs > 0.0f) break;

                if (Mathf.Abs(xDiff) < xDiffTeleportProximityMin && !GameManager.Instance.IsDead)
                {
                    state = STATE.TELEPORT;
                    break;
                }

                if (Mathf.Abs(xDiff) > xDiffTeleportMoveMin && !GameManager.Instance.IsDead)
                {
                    if (healthCurr / healthMax < percentHealthPanic) state = Random.value switch
                        {
                            var rand when                  rand < chanceToHealAgain                                                    => STATE.CHARGE,
                            var rand when !hasSummoned || (rand > chanceToHealAgain && rand < chanceToHealAgain + chanceToSummonAgain) => STATE.SUMMON,

                            _ => STATE.TELEPORT
                        };
                    else state = STATE.TELEPORT;

                    if (state == STATE.SUMMON) hasSummoned = true;
                }

                float yDiff = tPlayer.position.y - transform.position.y;

                if (state == STATE.CHASE)
                {
                    bool isMoving = Mathf.Abs(xDiff) > xDiffMoveMin;
                    if (!isMoving && Mathf.Abs(yDiff) < yDiffCanAttack && !GameManager.Instance.IsDead)
                    {
                        state = STATE.ATTACK;

                        timeAttackCooldownSecs = durationAttackCooldownStartSecs;
                        isPlayingAnimAttack = false;
                    }

                    animator.SetBool(idBIsMoving, isMoving);

                    if (Mathf.Abs(xDiff) < xDiffStopChasing || GameManager.Instance.IsDead) state = STATE.IDLE;
                    break;
                }

                if (Mathf.Abs(xDiff) > xDiffMoveMin && Mathf.Abs(xDiff) < xDiffTeleportMoveMin && !GameManager.Instance.IsDead)
                {
                    state = STATE.CHASE;
                    break;
                }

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
                tSprite.localScale = new Vector3(Mathf.Sign(xDiff), 1.0f, 1.0f);
                    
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
                    Collider2D[] hitColliders = Physics2D.OverlapCircleAll(transform.position + Vector3.Scale(tCheckAttack.localPosition, tSprite.localScale), distCheckAttack);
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

            case STATE.CHARGE:
            case STATE.TELEPORT:
            case STATE.SUMMON:
            {
                if (timePostNoActionSecs < 0.0f || GameManager.Instance.IsDead) state = STATE.IDLE;
                break;
            }
        }

        animator.SetBool(idBIsGrounded, isGrounded);
        animator.SetBool(idBIsMoving  , isMoving  );

        animator.SetFloat(idFVelY, body.linearVelocityY);

        if (healthBar != null)
        {
            healthBar.healthCurr = healthCurr;

            Vector3 scaleHealthbar = healthBar.transform.localScale;
            scaleHealthbar.x = Mathf.Abs(scaleHealthbar.x) / transform.localScale.x;

            healthBar.transform.localScale = scaleHealthbar;
        }

        timePostNoActionSecs -= Time.deltaTime;
        timeAttackCooldownSecs -= Time.deltaTime;
    }

    private void FixedUpdate()
    {
        Transform tPlayer = GameManager.Instance.Player.transform;

        // do current state
        switch (state)
        {
            case STATE.CHASE:
            {
                Vector2 pos = body.position;

                float xDiff = tPlayer.position.x - transform.position.x;
                pos.x += Mathf.Sign(xDiff) * Mathf.Min(Mathf.Abs(xDiff) - xDiffStopChasing * xDiffStartActionFactor, speedMoveMax) * Time.fixedDeltaTime;

                body.position = pos;

                if (isGrounded && Mathf.Abs(body.linearVelocityY) < 0.01f) timeFallingSecs = 0.0f;
                else timeFallingSecs += Time.fixedDeltaTime;

                if (isWallInFront && timeFallingSecs < jumpMaxSecs) body.AddForceY(jumpAmt, ForceMode2D.Impulse);

                break;
            }
        }

        Vector2 posCheckForward = body.position + Vector2.right * collider.size / 2.0f * Mathf.Sign(tSprite.localScale.x) + collider.offset;
        Vector2 posCheckGround = body.position + Vector2.down * collider.size / 2.0f + collider.offset;

        isGrounded =
            Physics2D.Raycast(posCheckGround + Vector2.left * collider.size / 2.0f, Vector2.down, distCheckCollider, maskTerrain) ||
            Physics2D.Raycast(posCheckGround + Vector2.right * collider.size / 2.0f, Vector2.down, distCheckCollider, maskTerrain);

        bool wallIsReallyInFront = false;

        RaycastHit2D[] hits = Physics2D.RaycastAll(posCheckForward + Vector2.up * 0.84f * collider.size / 2.0f, Vector2.right * Mathf.Sign(transform.localScale.x), distCheckCollider, maskTerrain);
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.transform.name.Contains("Platform")) continue;

            wallIsReallyInFront = true;
            break;
        }

        if (!wallIsReallyInFront)
        {
            hits = Physics2D.RaycastAll(posCheckForward + Vector2.down * 0.84f * collider.size / 2.0f, Vector2.right * Mathf.Sign(transform.localScale.x), distCheckCollider, maskTerrain);
            foreach (RaycastHit2D hit in hits)
            {
                if (hit.transform.name.Contains("Platform")) continue;

                wallIsReallyInFront = true;
                break;
            }
        }

        isWallInFront = wallIsReallyInFront;
    }

    private void LateUpdate()
    {
        AnimatorClipInfo[] info = animator.GetCurrentAnimatorClipInfo(0);

        if (info == null || info.Length == 0) return;

        AnimationClip clip = info[0].clip;
        if (clip == null) return;

        Vector2? posOffsetSprite = DataKingBossAnim.GetPosOffset(clip);
        tSprite.localPosition = posOffsetSprite == null ? Vector2.zero : (Vector2)posOffsetSprite * tSprite.localScale;
    }

    private void OnDrawGizmos()
    {
        if (body == null) body = GetComponent<Rigidbody2D>();
        if (collider == null) collider = GetComponent<CapsuleCollider2D>();

        Vector2 posCheckForward = body.position + Vector2.right * collider.size / 2.0f * Mathf.Sign(tSprite.localScale.x) + collider.offset ;
        Vector2 posCheckGround = body.position + Vector2.down * collider.size / 2.0f + collider.offset;

        Gizmos.color = Color.blue;

        Gizmos.DrawSphere(posCheckForward + Vector2.up * collider.size / 2.0f, distCheckCollider);
        Gizmos.DrawSphere(posCheckForward + Vector2.down * collider.size / 2.0f, distCheckCollider);

        Gizmos.DrawSphere(posCheckGround + Vector2.left * collider.size / 2.0f, distCheckCollider);
        Gizmos.DrawSphere(posCheckGround + Vector2.right * collider.size / 2.0f, distCheckCollider);

        Gizmos.color = isWallInFront ? Color.green : Color.red;

        Gizmos.DrawLine(posCheckForward + Vector2.up * collider.size / 2.0f, posCheckForward + Vector2.up * collider.size / 2.0f + distCheckCollider * Mathf.Sign(transform.localScale.x) * Vector2.right);
        Gizmos.DrawLine(posCheckForward + Vector2.down * collider.size / 2.0f, posCheckForward + Vector2.down * collider.size / 2.0f + distCheckCollider * Mathf.Sign(transform.localScale.x) * Vector2.right);

        Gizmos.color = isGrounded ? Color.green : Color.red;

        Gizmos.DrawLine(posCheckGround + Vector2.left * collider.size / 2.0f, posCheckGround + Vector2.left * collider.size / 2.0f + distCheckCollider * Vector2.down);
        Gizmos.DrawLine(posCheckGround + Vector2.right * collider.size / 2.0f, posCheckGround + Vector2.right * collider.size / 2.0f + distCheckCollider * Vector2.down);

        Gizmos.color = Color.blue;
        Gizmos.DrawSphere(posArena, 0.1f);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(posArena, sizeArena);

        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(transform.position, collider.size);

        Gizmos.color = Color.blue;
        Gizmos.DrawSphere(transform.position + Vector3.Scale(tCheckAttack.localPosition, tCheckAttack.localScale), 0.1f);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position + Vector3.Scale(tCheckAttack.localPosition, tCheckAttack.localScale), distCheckAttack);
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

            Destroy(this.gameObject, durationDespawnAfterDeathSecs);

            Destroy(healthBar.gameObject);
            healthBar = null;

            Destroy(this.gameObject, durationDespawnAfterDeathSecs);
            if (items.Count > 0) Invoke(nameof(SpawnItem), durationDespawnAfterDeathSecs - durationSpawnItemBeforeDespawnSecs);

            if (healthBar != null && healthBar.gameObject != null)
            {
                Destroy(healthBar.gameObject);
                healthBar = null;
            }
        }

        AudioManager.Instance.PlayLocal(isDead ? AudioManager.SOUND.ENEMY_FINAL_BLOW_BIG : AudioManager.SOUND.ENEMY_HIT_BIG, transform.position);
    }

    private void SpawnItem()
    {
        GameObject item = Instantiate(pfItem);

        item.transform.position = transform.position + Vector3.Scale((Vector3)offsetSpawnItem, tSprite.localScale);
        if (item.TryGetComponent<Item>(out var i)) i.ChangeType(items[Mathf.FloorToInt(Random.Range(0, items.Count))]);

        item.SetActive(true);
    }

    private void SearchAndTelportCloseToPlayer()
    {
        Transform tPlayer = GameManager.Instance.Player.transform;

        Vector2 posNext = tPlayer.position;
        posNext.x += Random.Range(xDiffTeleportNearPlayerMin, xDiffTeleportNearPlayerMax) * (Random.value > 0.5f ? 1.0f : -1.0f);

        posNext.x = Mathf.Clamp(posNext.x, posArena.x - sizeArena.x / 2.0f, posArena.x + sizeArena.x / 2.0f);
        
        while ( Physics2D.OverlapCapsule(posNext, collider.size, collider.direction, 0.0f, maskTerrain)) posNext.y += stepCheckIsInTerrain;
        while (!Physics2D.OverlapCapsule(posNext, collider.size, collider.direction, 0.0f, maskTerrain)) posNext.y -= stepCheckIsInTerrain;

        transform.position = posNext;

        float xDiff = tPlayer.position.x - transform.position.x;
        tSprite.localScale = new Vector3(Mathf.Sign(xDiff), 1.0f, 1.0f);
    }

    private void SummonRandomEnemies()
    {
        Transform tPlayer = GameManager.Instance.Player.transform;

        uint nEnemies = (uint)Random.Range(nEnemiesToSummonMin, nEnemiesToSummonMax);

        for (uint i = 0; i < nEnemies; i++)
        {
            Vector2 posNext = tPlayer.position;
            posNext.x += Random.Range(xDiffSummonEnemiesMin, xDiffSummonEnemiesMax) * (Random.value > 0.5f ? 1.0f : -1.0f);

            posNext.x = Mathf.Clamp(posNext.x, posArena.x - sizeArena.x / 2.0f, posArena.x + sizeArena.x / 2.0f);

            while ( Physics2D.OverlapCapsule(posNext, collider.size, collider.direction, 0.0f, maskTerrain)) posNext.y += stepCheckIsInTerrain;
            while (!Physics2D.OverlapCapsule(posNext, collider.size, collider.direction, 0.0f, maskTerrain)) posNext.y -= stepCheckIsInTerrain;

            GameObject enemy = Instantiate(pfEnemies[Mathf.FloorToInt(Random.Range(0, pfEnemies.Count))]);

            if (enemy.TryGetComponent<Monster>(out var m))
            {
                m.posPatrolArea = Vector2.zero;
                m.distPatrolArea = 100.0f;
            }

            if (enemy.TryGetComponent<Bat>(out var b))
            {
                b.posPatrolArea = Vector2.zero;
                b.distPatrolArea = 100.0f;

                b.distStartFlying = distBatDetectPlayer;
            }

            enemy.transform.position = posNext;

            enemy.SetActive(true);
        }
    }

    private void Heal()
    {
        healthCurr += Random.Range(healAmtMin, healAmtMax);
        AudioManager.Instance.PlayLocal(AudioManager.SOUND.BOSS_HEAL, transform.position);
    }
}

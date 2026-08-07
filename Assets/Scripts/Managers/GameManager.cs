using System;
using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

using Unity.Cinemachine;

[RequireComponent(typeof(CinemachineImpulseSource))]
public class GameManager : MonoBehaviour
{
    public enum SCENE
    { 
        MAIN,
        BOSS
    }
    
    public static GameManager Instance { get; private set; }
    public static bool IsReady { get { return Instance != null; } }

    public bool IsGameOver { get; private set; }

    public SCENE Scene { get; private set; }
    public Player Player { get; private set; }

    public uint Health { get; private set; }
    public bool IsDead { get { return Health == 0; } }

    public uint GemsCount { get; private set; }

    public List<Item.TYPE> Inventory { get; private set; }

    public AudioSource SourceMusic { get; private set; }

    public InputMap Input { get; private set; }

    private float timeStartSecs;

    private Transform tCheckpoints;

    private BoxCollider2D cameraCollider;

    private CinemachineConfiner2D cameraConfiner;
    private CameraHooks cameraHooks;

    private CinemachineImpulseSource impulseSource;

    [SerializeField] private SCENE sceneInitial;
    [SerializeField] private Player player;

    [SerializeField] private uint healthMax = 6;

    [SerializeField] private uint takeDamageAmt = 1;
    [SerializeField] private uint healAmt = 2;

    [SerializeField] private uint takeGemAmt = 1;

    [SerializeField] private new Camera camera;
    [SerializeField] private Transform tCinemachine;

    [SerializeField] private float timeRespawnUnlockCameraSecs = 0.8f;

    [SerializeField] private Image imgHUDBlack;
    [SerializeField] private EndDialog endDialog;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(this.gameObject);

            return;
        }

        if (Instance != this) Destroy(this.gameObject);
    }

    private void Start()
    {
        IsGameOver = false;

        Scene = sceneInitial;
        Player = player;

        Health = healthMax;
        GemsCount = 0;

        Inventory = new(){ Capacity = 2 };

        timeStartSecs = Time.time;

        tCheckpoints = GameObject.Find("Checkpoints").transform;

        cameraCollider = gameObject.AddComponent<BoxCollider2D>();
        cameraCollider.isTrigger = true;

        cameraConfiner = tCinemachine.GetComponent<CinemachineConfiner2D>();

        cameraHooks = tCinemachine.GetComponent<CameraHooks>();

        impulseSource = GetComponent<CinemachineImpulseSource>();

        DataSound[] soundData = Resources.LoadAll<DataSound>("");
        foreach (DataSound data in soundData) DataSound.AddEntry(data.type, data);

        DataItem[] itemData = Resources.LoadAll<DataItem>("");
        foreach (DataItem data in itemData) DataItem.AddEntry(data.type, data);

        DataScene[] sceneData = Resources.LoadAll<DataScene>("");
        foreach (DataScene data in sceneData) DataScene.AddEntry(data.type, data);

        DataKingBossAnim[] kingBossAnimData = Resources.LoadAll<DataKingBossAnim>("");
        foreach (DataKingBossAnim data in kingBossAnimData)
            foreach (AnimationClip clip in data.clips) DataKingBossAnim.AddEntry(clip, data.posOffset);

        SceneManager.sceneLoaded += (Scene scene, LoadSceneMode mode) => DoPostSwitchScene();
        StartCoroutine(DataScene.WaitUntilReady(() => StartCoroutine(AudioManager.WaitUntilReady(() => SwitchScene(sceneInitial)))));
    }

    private void OnEnable()
    {
        Input = new(); // Cannot be defined at Start since OnEnable runs first.
        Input.Enable();
    }

    private void OnDisable()
    {
        Input.Disable();
    }

    public static IEnumerator WaitUntilReady()
    {
        yield return new WaitUntil(() => IsReady);
    }

    public static IEnumerator WaitUntilReady(Action callback)
    {
        yield return WaitUntilReady();
        callback();
    }

    public void SwitchScene(SCENE scene)
    {
        Scene = scene;
        
        if (SourceMusic != null) AudioManager.Instance.Stop(SourceMusic);

        SCENE? sceneCurr = DataScene.GetSceneFromName(SceneManager.GetActiveScene().name);

        if (sceneCurr == scene) DoPostSwitchScene();
        else SceneManager.LoadScene(DataScene.GetName(scene));
    }

    private void DoPostSwitchScene()
    {
        tCheckpoints = GameObject.Find("Checkpoints").transform;
        Player.transform.position = tCheckpoints.GetChild(0).position;

        float zCamera = Mathf.Abs(tCinemachine.position.z);

        float hAdditional = zCamera * 2 * Mathf.Tan(camera.fieldOfView / 2.0f * Mathf.Deg2Rad);
        float wAdditional = hAdditional * camera.aspect;

        cameraCollider.size = (Vector2)DataScene.GetSizeConfinerCamera(Scene) + new Vector2(wAdditional, hAdditional);
        cameraCollider.offset = (Vector2)DataScene.GetOffsetConfinerCamera(Scene);

        cameraConfiner.BoundingShape2D = cameraCollider;

        AudioManager.SOUND? soundMusic = DataScene.GetSoundMusic(Scene);
        SourceMusic = soundMusic == null ? null : AudioManager.Instance.PlayGlobal((AudioManager.SOUND)soundMusic, 0.0f, true);

        imgHUDBlack.color = Color.clear;
    }

    public void TakeDamage(bool fallIntoDeathZone = false)
    {
        if (IsDead || IsGameOver) return;

        impulseSource.GenerateImpulse();

        if (takeDamageAmt > Health) Health = 0;
        else Health -= takeDamageAmt;

        if (IsDead) EndGame();
    }

    public void Heal()
    {
        if (IsDead || IsGameOver) return;
        Health += healAmt;
    }

    public void TakeGem()
    {
        if (IsDead || IsGameOver) return;
        GemsCount += takeGemAmt;
    }

    public void TakeItem(Item.TYPE item)
    {
        if (IsDead || IsGameOver) return;

        while (Inventory.Count >= Inventory.Capacity) Inventory.RemoveAt(Inventory.Capacity - 1);
        Inventory.Add(item);
    }

    public Item.TYPE? UseItem(bool useOther = false)
    {
        if (IsDead || IsGameOver || Inventory.Count == 0) return null;

        Item.TYPE? item = GetItem(useOther);
        if (item != null)
        {
            int iItem = useOther ? 1 : 0;
            Inventory.RemoveAt(iItem);
        }

        return item;
    }

    public Item.TYPE? GetItem(bool getOther = false)
    {
        if (Inventory.Count == 0) return null;

        int iItem = getOther ? 1 : 0;
        return Inventory.Count <= iItem ? null : Inventory[iItem];
    }

    public void RespawnPlayer()
    {
        Player.transform.position = tCheckpoints.GetChild(0).position;

        Player.BecomeImmune();
        Player.BrieflyHideTrail();

        cameraHooks.LockCamera();
        Invoke(nameof(UnlockCamera), timeRespawnUnlockCameraSecs);
    }

    private void UnlockCamera()
    {
        cameraHooks.UnlockCamera();
    }

    public void EndGame()
    {
        if (IsGameOver) return;
        IsGameOver = true;

        Input.Disable();

        endDialog.Init();
    }

    public float ComputeTimeTaken()
    {
        return Time.time - timeStartSecs;
    }
}

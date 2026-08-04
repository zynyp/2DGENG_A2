using System;
using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.SceneManagement;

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

    public InputMap Input { get; private set; }

    private float timeStartSecs;
    private AudioSource sourceMusic;

    [SerializeField] private SCENE sceneInitial;
    [SerializeField] private Player player;

    [SerializeField] private uint healthMax = 6;

    [SerializeField] private uint takeDamageAmt = 1;
    [SerializeField] private uint healAmt = 2;

    [SerializeField] private uint takeGemAmt = 1;

    [SerializeField] private new CameraHooks camera;

    [SerializeField] private float timeRespawnUnlockCameraSecs = 1.2f;

    [SerializeField] private Transform tCheckpoints;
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

        Resources.LoadAll<DataScene>("");

        Resources.LoadAll<DataItem>("");
        Resources.LoadAll<DataSound>("");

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
        SCENE? sceneCurr = DataScene.GetSceneFromName(SceneManager.GetActiveScene().name);

        if (sceneCurr != scene) 
        {
            Scene sceneNext = SceneManager.GetSceneByName(DataScene.GetName(scene));
            if (sceneNext != null) SceneManager.SetActiveScene(sceneNext);
        }

        if (sourceMusic != null) AudioManager.Instance.Stop(sourceMusic);

        AudioManager.SOUND? soundMusic = DataScene.GetSoundMusic(scene);
        sourceMusic = soundMusic == null ? null : AudioManager.Instance.PlayGlobal((AudioManager.SOUND)soundMusic, 0.0f, true);

        Scene = scene;
    }

    public void TakeDamage()
    {
        if (IsDead || IsGameOver) return;

        if (takeDamageAmt > Health) Health = 0;
        else Health -= takeDamageAmt;

        if (IsDead) Input.Disable();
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
        while (IsDead || IsGameOver || Inventory.Capacity >= 2 || Inventory.Count != 0) Inventory.RemoveAt(0);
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
        return Inventory.Count < iItem ? Inventory[iItem] : null;
    }

    public void RespawnPlayer()
    {
        Player.transform.position = tCheckpoints.GetChild(0).position;

        Player.BecomeImmune();
        Player.BrieflyHideTrail();

        camera.LockCamera();
        Invoke(nameof(UnlockCamera), timeRespawnUnlockCameraSecs);
    }

    private void UnlockCamera()
    {
        camera.UnlockCamera();
    }

    public void EndGame()
    {
        if (IsGameOver) return;
        IsGameOver = true;

        endDialog.Init();
    }

    public float ComputeTimeTaken()
    {
        return Time.time - timeStartSecs;
    }
}

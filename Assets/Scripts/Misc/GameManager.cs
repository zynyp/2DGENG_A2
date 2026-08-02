using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public Player Player { get; private set; }

    public uint Health { get; private set; }
    public bool IsDead { get { return Health == 0; } }

    public uint GemsCount { get; private set; }

    public Queue<Item.TYPE> Inventory { get; private set; }

    public InputMap Input { get; private set; }

    private float timeStartSecs;

    [SerializeField] private Player player;

    [SerializeField] private uint healthMax = 6;

    [SerializeField] private uint takeDamageAmt = 1;
    [SerializeField] private uint healAmt = 2;

    [SerializeField] private uint takeGemAmt = 1;

    [SerializeField] private int sizeInventory = 2;

    [SerializeField] private GameObject pfEndDialog;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(Instance);

            return;
        }

        if (Instance != this) Destroy(this.gameObject);
    }

    private void Start()
    {
        Player = player;

        Health = healthMax;
        GemsCount = 0;

        Inventory = new();

        timeStartSecs = Time.time;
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

    public void TakeDamage()
    {
        if (IsDead) return;

        if (takeDamageAmt > Health) Health = 0;
        else Health -= takeDamageAmt;

        if (IsDead) Input.Disable();
    }

    public void Heal()
    {
        if (IsDead) return;
        Health += healAmt;
    }

    public void TakeGem()
    {
        if (IsDead) return;
        GemsCount += takeGemAmt;
    }

    public void TakeItem(Item.TYPE item)
    {
        while (Inventory.Count >= sizeInventory || Inventory.Count != 0) Inventory.Dequeue();
        Inventory.Enqueue(item);
    }

    public Item.TYPE? UseItem()
    {
        if (Inventory.TryDequeue(out Item.TYPE item)) return item;
        return null;
    }

    public void ShowEndScreen()
    {
        GameObject endScreen = Instantiate(pfEndDialog);
        endScreen.SetActive(true);
    }
}

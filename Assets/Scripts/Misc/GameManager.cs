using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public uint Health { get; private set; }
    public uint GemsCount { get; private set; }

    public bool IsDead { get { return Health == 0; } }

    public InputMap Input { get; private set; }

    [SerializeField] private uint healthMax = 6;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(Instance);

            return;
        }

        Destroy(this.gameObject);
    }

    private void Start()
    {
        Health = healthMax;
        GemsCount = 0;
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

    public void TakeDamage(uint health)
    {
        if (IsDead) return;

        if (health > Health) Health = 0;
        else Health -= health;

        if (IsDead) DisableInput();
    }

    public void Heal(uint health)
    {
        if (IsDead) return;
        Health += health;
    }

    public void ObtainGem(uint nGems)
    {
        GemsCount += nGems;
    }

    public void EnableInput()
    {
        Input.Enable();
    }

    public void DisableInput()
    {
        Input.Disable();
    }
}

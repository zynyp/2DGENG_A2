using UnityEngine;
using TMPro;

[RequireComponent(typeof(Canvas))]
public class EndDialog : MonoBehaviour
{
    private Canvas canvas;

    [SerializeField] private TextMeshProUGUI textTitle;

    [SerializeField] private TextMeshProUGUI textTimeTaken;
    [SerializeField] private TextMeshProUGUI textGemsCollected;

    private void Awake()
    {
        canvas = GetComponent<Canvas>();
    }

    private void Start()
    {
        canvas.enabled = false;
        DontDestroyOnLoad(this.gameObject);
    }

    public void Init()
    {
        canvas.enabled = true;

        textTitle.text = GameManager.Instance.IsDead ? "You Died!" : "You Won!";

        float timeTakenSecs = GameManager.Instance.ComputeTimeTaken();

        textTimeTaken.text = $"Time Taken: {Mathf.Floor(timeTakenSecs / 60.0f)}:{Mathf.Floor(timeTakenSecs % 60.0f)}.{Mathf.Round((timeTakenSecs % 1.0f) * 1000.0f)}";
        textGemsCollected.text = $": {GameManager.Instance.GemsCount}";
    }
}

using UnityEngine;
using TMPro;

[RequireComponent(typeof(Canvas))]
public class EndDialog : MonoBehaviour
{
    [SerializeField] private Transform tTimeTaken;
    [SerializeField] private Transform tGemsCollected;

    private Canvas canvas;

    private TextMeshProUGUI textTimeTaken;
    private TextMeshProUGUI textGemsCollected;

    private void Awake()
    {
        canvas = GetComponent<Canvas>();

        textTimeTaken = tTimeTaken.GetComponent<TextMeshProUGUI>();
        textGemsCollected = tGemsCollected.GetComponentInChildren<TextMeshProUGUI>();
    }

    private void Start()
    {
        canvas.enabled = false;
        DontDestroyOnLoad(this.gameObject);
    }

    public void Init()
    {
        canvas.enabled = true;

        float timeTakenSecs = GameManager.Instance.ComputeTimeTaken();

        textTimeTaken.text = $"Time Taken: {Mathf.Floor(timeTakenSecs / 60.0f)}:{Mathf.Floor(timeTakenSecs % 60.0f)}.{Mathf.Round((timeTakenSecs % 1.0f) * 1000.0f)}";
        textGemsCollected.text = $": {GameManager.Instance.GemsCount}";
    }
}

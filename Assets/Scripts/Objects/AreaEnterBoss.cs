using UnityEngine;
using UnityEngine.UI;

public class AreaEnterBoss : MonoBehaviour
{
    [SerializeField] private Image imgHUDBlack;

    [SerializeField] private float durationFadeBlackSecs = 1.4f;
    private float timeFadeBlackSecs;

    [SerializeField] private float durationSwitchSceneSecs = 2.4f;
        
    private bool doFadeToBlack;

    private void Start()
    {
        imgHUDBlack.color = Color.clear;

        timeFadeBlackSecs = 0.0f;
        doFadeToBlack = false;
    }

    private void Update()
    {
        if (doFadeToBlack) timeFadeBlackSecs += Time.deltaTime;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.transform != GameManager.Instance.Player.transform) return;

        Invoke(nameof(SwitchScene), durationSwitchSceneSecs);

        doFadeToBlack = true;
        InvokeRepeating(nameof(FadeToBlack), 0.0f, 0.01f);
    }

    private void SwitchScene()
    {
        GameManager.Instance.SwitchScene(GameManager.SCENE.BOSS);
    }

    private void FadeToBlack()
    {
        Color color = Color.black;
        color.a = timeFadeBlackSecs / durationFadeBlackSecs;

        imgHUDBlack.color = color;
    }
}

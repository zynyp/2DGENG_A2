using UnityEngine;
using UnityEngine.UI;

using TMPro;

public class UI : MonoBehaviour
{
    [SerializeField] private Transform tHealth;
    [SerializeField] private Transform tGems;

    [SerializeField] private Sprite spriteHeartFull;
    [SerializeField] private Sprite spriteHeartHalf;

    [SerializeField] private float heartSize = 24.0f;
    [SerializeField] private float heartMoveX = 28.0f;

    private TextMeshProUGUI textGems;

    private void Awake()
    {
        textGems = tGems.GetComponentInChildren<TextMeshProUGUI>();
    }

    private void Update()
    {
        uint healthCurr = 0;
        foreach (Transform tHeart in tHealth)
        {
            Image image = tHeart.GetComponent<Image>();

            healthCurr += image.sprite switch
            {
                var sprite when sprite == spriteHeartFull => 2,
                var sprite when sprite == spriteHeartHalf => 1,

                _ => 0
            };
        }

        if (GameManager.Instance.Health != healthCurr)
        {
            foreach (Transform tHeart in tHealth) Destroy(tHeart.gameObject);

            Vector2 posHeart = Vector2.zero;

            healthCurr = GameManager.Instance.Health;
            while (healthCurr != 0)
            {
                GameObject oHeart = new("Heart");
                Sprite sprite = healthCurr switch
                {
                    var _ when healthCurr >= 2 => spriteHeartFull,
                    var _ when healthCurr == 1 => spriteHeartHalf,

                    _ => null
                };

                Image img = oHeart.AddComponent<Image>();
                img.sprite = sprite;

                oHeart.transform.SetParent(tHealth);

                oHeart.transform.localPosition = posHeart;
                ((RectTransform)oHeart.transform).sizeDelta = new Vector2(heartSize, heartSize * sprite.textureRect.height / sprite.textureRect.width);

                oHeart.SetActive(true);

                posHeart.x += heartMoveX;

                healthCurr -= healthCurr switch
                {
                    var _ when healthCurr >= 2 => 2,
                    var _ when healthCurr == 1 => 1,

                    _ => 0
                };
            }
        }

        textGems.text = GameManager.Instance.GemsCount.ToString();
    }
}

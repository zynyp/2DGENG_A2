using UnityEngine;

public class Healthbar : MonoBehaviour
{
    public float healthCurr;
    public float healthMax;
    
    [SerializeField] private RectTransform tBar;

    private void Update()
    {
        Vector3 scale = tBar.localScale;
        scale.x = healthMax == 0.0f ? 0.0f : Mathf.Max(healthCurr / healthMax, 0.0f);

        tBar.localScale = scale;
    }
}

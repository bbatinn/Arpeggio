using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Lightweight 3D floating HP bar anchored above enemies; appears once damaged.
    /// </summary>
    public class EnemyWorldHpBar : MonoBehaviour
    {
        [SerializeField] private Transform fillBar;
        [SerializeField] private float barWidth = 1.3f;

        public void Configure(Transform fill, float width = 1.3f)
        {
            fillBar = fill;
            barWidth = width;
            gameObject.SetActive(false);
        }

        public void SetRatio(float ratio)
        {
            ratio = Mathf.Clamp01(ratio);
            if (ratio < 0.999f && !gameObject.activeSelf)
                gameObject.SetActive(true);

            if (fillBar != null)
            {
                float w = Mathf.Max(0.01f, barWidth * ratio);
                fillBar.localScale = new Vector3(w, 0.14f, 0.06f);
                fillBar.localPosition = new Vector3(-(barWidth - w) * 0.5f, 0f, -0.02f);
            }
        }
    }
}

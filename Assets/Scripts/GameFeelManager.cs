using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>
    /// Handles combat juice: micro hit-stop, world-to-screen floating damage/energy popups,
    /// and crisp procedural particle bursts for slashes, dashes, chord smashes, and landings.
    /// </summary>
    public class GameFeelManager : MonoBehaviour
    {
        public static GameFeelManager Instance { get; private set; }

        [Header("UI Reference (Auto-wired by Scene Builder)")]
        [SerializeField] private RectTransform floatingTextLayer;

        [Header("Juice Tuning (Editable in Inspector)")]
        [SerializeField] private float defaultHitStop = 0.045f;
        [SerializeField] private float hitStopTimeScale = 0.06f;

        private Coroutine _hitStopRoutine;
        private Font _font;
        private Camera _cam;
        private Material _burstMat;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private void OnDestroy()
        {
            if (Time.timeScale < 1f) Time.timeScale = 1f;
        }

        public void Configure(RectTransform uiLayer, Material burstMaterial)
        {
            floatingTextLayer = uiLayer;
            _burstMat = burstMaterial;
        }

        public void TriggerHitStop(float duration = -1f)
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;
            float d = duration > 0f ? duration : defaultHitStop;
            if (_hitStopRoutine != null) StopCoroutine(_hitStopRoutine);
            _hitStopRoutine = StartCoroutine(HitStopRoutine(d));
        }

        private IEnumerator HitStopRoutine(float duration)
        {
            Time.timeScale = hitStopTimeScale;
            yield return new WaitForSecondsRealtime(duration);
            if (GameManager.Instance == null || GameManager.Instance.IsGameplayActive)
                Time.timeScale = 1f;
            _hitStopRoutine = null;
        }

        public void SpawnFloatingText(Vector3 worldPos, string text, Color color, int fontSize = 24)
        {
            if (floatingTextLayer == null) return;
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            Vector3 screenPos = _cam.WorldToScreenPoint(worldPos);
            if (screenPos.z < 0f) return;

            var go = new GameObject("FloatingPopup", typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(floatingTextLayer, false);

            var rt = go.GetComponent<RectTransform>();
            rt.position = screenPos;
            rt.sizeDelta = new Vector2(260f, 44f);

            var txt = go.GetComponent<Text>();
            txt.font = _font;
            txt.text = text;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;

            var shadow = go.GetComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);

            go.AddComponent<FloatingPopupBehaviour>();
        }

        public void SpawnParticleBurst(Vector3 worldPos, Color color, int count = 10, float speed = 4.5f, float scale = 0.22f)
        {
            for (int i = 0; i < count; i++)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                p.name = "BurstMote";
                p.transform.position = worldPos;
                p.transform.localScale = Vector3.one * Random.Range(scale * 0.6f, scale * 1.25f);

                var col = p.GetComponent<Collider>();
                if (col != null) Destroy(col);

                var r = p.GetComponent<Renderer>();
                if (r != null)
                {
                    if (_burstMat != null) r.sharedMaterial = _burstMat;
                    r.material.color = color;
                    if (r.material.HasProperty("_EmissionColor"))
                    {
                        r.material.EnableKeyword("_EMISSION");
                        r.material.SetColor("_EmissionColor", color * 1.8f);
                    }
                }

                Vector3 vel = new Vector3(
                    Random.Range(-1f, 1f),
                    Random.Range(0.15f, 1.15f),
                    Random.Range(-0.35f, 0.35f)).normalized * Random.Range(speed * 0.6f, speed * 1.2f);

                p.AddComponent<BurstParticleBehaviour>().Init(vel, Random.Range(0.28f, 0.52f));
            }
        }
    }

    public class FloatingPopupBehaviour : MonoBehaviour
    {
        private float _elapsed;
        private const float Life = 0.85f;
        private Text _text;
        private Color _startColor;

        private void Awake()
        {
            _text = GetComponent<Text>();
            if (_text != null) _startColor = _text.color;
        }

        private void Update()
        {
            _elapsed += Time.unscaledDeltaTime;
            transform.position += Vector3.up * (52f * Time.unscaledDeltaTime);
            if (_text != null)
            {
                float alpha = 1f - Mathf.Clamp01(_elapsed / Life);
                _text.color = new Color(_startColor.r, _startColor.g, _startColor.b, alpha);
            }
            if (_elapsed >= Life) Destroy(gameObject);
        }
    }

    public class BurstParticleBehaviour : MonoBehaviour
    {
        private Vector3 _vel;
        private float _life;
        private float _elapsed;
        private Vector3 _startScale;

        public void Init(Vector3 velocity, float duration)
        {
            _vel = velocity;
            _life = duration;
            _startScale = transform.localScale;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _elapsed += dt;
            _vel.y -= 9.5f * dt;
            transform.position += _vel * dt;
            float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.01f, _life));
            transform.localScale = Vector3.Lerp(_startScale, Vector3.zero, t);
            if (_elapsed >= _life) Destroy(gameObject);
        }
    }
}

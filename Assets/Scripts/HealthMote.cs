using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Green healing mote dropped by defeated enemies on the Z = 0 lane; restores +1 Life Cell when collected.
    /// </summary>
    public class HealthMote : MonoBehaviour
    {
        [SerializeField] private int healAmount = 1;
        [SerializeField] private float magnetRadius = 3.5f;
        [SerializeField] private float pickupRadius = 1.0f;
        [SerializeField] private float moveSpeed = 7.5f;

        private Transform _player;
        private float _baseY;
        private float _bobSeed;

        private void Start()
        {
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) _player = pc.transform;
            _baseY = transform.position.y;
            _bobSeed = Random.Range(0f, 6.28f);
        }

        private void Update()
        {
            if (_player == null) return;

            Vector3 pPos = _player.position + Vector3.up * 0.7f;
            float dist = Vector3.Distance(transform.position, pPos);

            if (dist <= pickupRadius)
            {
                if (_player.TryGetComponent<PlayerController>(out var pc))
                    pc.Heal(healAmount);
                Destroy(gameObject);
                return;
            }

            if (dist <= magnetRadius)
            {
                transform.position = Vector3.MoveTowards(transform.position, pPos, moveSpeed * Time.deltaTime);
            }
            else
            {
                Vector3 pos = transform.position;
                pos.y = _baseY + Mathf.Sin(Time.time * 3.2f + _bobSeed) * 0.14f;
                pos.z = 0f;
                transform.position = pos;
            }

            transform.Rotate(Vector3.up, 90f * Time.deltaTime);
        }

        public static void SpawnAt(Vector3 worldPos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "HealthMote";
            go.transform.position = new Vector3(worldPos.x, worldPos.y + 0.55f, 0f);
            go.transform.localScale = Vector3.one * 0.42f;

            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);

            var rend = go.GetComponent<Renderer>();
            if (rend != null && rend.material != null)
            {
                rend.material.color = new Color(0.25f, 0.95f, 0.45f);
                if (rend.material.HasProperty("_EmissionColor"))
                {
                    rend.material.EnableKeyword("_EMISSION");
                    rend.material.SetColor("_EmissionColor", new Color(0.2f, 0.9f, 0.4f) * 1.6f);
                }
            }

            go.AddComponent<HealthMote>();
        }
    }
}

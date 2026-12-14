using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// 2.5D linear projectile flying strictly in the X-Y gameplay plane (Z = 0).
    /// Player projectiles can ring Resonance Bells in addition to damaging enemies/boss.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private float speed = 16f;
        [SerializeField] private int damage = 1;
        [SerializeField] private float lifeTime = 2.4f;
        [SerializeField] private float hitRadius = 0.55f;

        private Vector3 _dir;
        private bool _fromPlayer;
        private float _timer;

        public void Launch(Vector3 direction, bool fromPlayer, int dmg, float moveSpeed = 16f)
        {
            _dir = direction;
            _dir.z = 0f;
            if (_dir.sqrMagnitude < 0.001f) _dir = Vector3.right;
            _dir.Normalize();

            _fromPlayer = fromPlayer;
            damage = dmg;
            speed = moveSpeed;
            _timer = lifeTime;

            Vector3 pos = transform.position;
            transform.position = new Vector3(pos.x, pos.y, 0f);
        }

        private void Update()
        {
            transform.position += _dir * (speed * Time.deltaTime);
            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            Collider[] hits = Physics.OverlapSphere(transform.position, hitRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i];

                if (_fromPlayer)
                {
                    if (col.TryGetComponent<ResonanceBell>(out var bell))
                    {
                        bell.RingBell();
                        Destroy(gameObject);
                        return;
                    }
                    if (col.isTrigger) continue;

                    if (col.TryGetComponent<EnemyController>(out var enemy))
                    {
                        enemy.TakeDamage(damage, isHeavySmash: false);
                        Destroy(gameObject);
                        return;
                    }
                    if (col.TryGetComponent<BossController>(out var boss))
                    {
                        boss.TakeDamage(damage, isHeavySmash: false);
                        Destroy(gameObject);
                        return;
                    }
                    if (!col.TryGetComponent<PlayerController>(out _))
                    {
                        Destroy(gameObject);
                        return;
                    }
                }
                else
                {
                    if (col.isTrigger) continue;

                    if (col.TryGetComponent<PlayerController>(out var player))
                    {
                        player.TakeDamage(damage);
                        Destroy(gameObject);
                        return;
                    }
                    if (!col.TryGetComponent<EnemyController>(out _) && !col.TryGetComponent<BossController>(out _))
                    {
                        Destroy(gameObject);
                        return;
                    }
                }
            }
        }
    }
}

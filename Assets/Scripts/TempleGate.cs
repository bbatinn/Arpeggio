using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// North Temple Gate sealing the Boss Arena until all 4 Seasonal Notes (Do, Mi, Sol, Si) are gathered.
    /// </summary>
    public class TempleGate : MonoBehaviour
    {
        [SerializeField] private float openDropDistance = 4.5f;
        [SerializeField] private float openSpeed = 3.0f;

        private bool _isOpen;
        private Vector3 _closedPos;
        private Vector3 _openPos;
        private Collider _gateCollider;

        private void Awake()
        {
            _closedPos = transform.position;
            _openPos = _closedPos + Vector3.down * openDropDistance;
            _gateCollider = GetComponent<Collider>();
        }

        public void OpenGate()
        {
            if (_isOpen) return;
            _isOpen = true;
            if (_gateCollider != null) _gateCollider.enabled = false;
        }

        private void Update()
        {
            if (_isOpen)
            {
                transform.position = Vector3.MoveTowards(transform.position, _openPos, openSpeed * Time.deltaTime);
            }
        }
    }
}

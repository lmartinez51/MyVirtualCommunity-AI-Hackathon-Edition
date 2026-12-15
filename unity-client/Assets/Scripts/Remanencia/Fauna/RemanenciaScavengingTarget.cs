using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    /// <summary>
    /// Minimal BehaviorLab target marker identifying an eligible scavenging object,
    /// tracking deposited/unavailable state without introducing an inventory system.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RemanenciaScavengingTarget : MonoBehaviour
    {
        [SerializeField] private bool initiallyAvailable = true;

        private bool _isAvailable = true;
        private bool _isDeposited;

        public bool InitiallyAvailable => initiallyAvailable;
        public bool IsAvailable => _isAvailable;
        public bool IsDeposited => _isDeposited;

        public bool IsEligibleForScavenging =>
            isActiveAndEnabled &&
            gameObject.activeInHierarchy &&
            _isAvailable &&
            !_isDeposited;

        private void Awake()
        {
            ResetAvailability();
        }

        public void SetAvailable(bool available)
        {
            _isAvailable = available;
        }

        public void MarkDeposited()
        {
            _isDeposited = true;
            _isAvailable = false;
        }

        public void ResetAvailability()
        {
            _isAvailable = initiallyAvailable;
            _isDeposited = false;
        }
    }
}

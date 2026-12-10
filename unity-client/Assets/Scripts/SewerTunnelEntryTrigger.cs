using UnityEngine;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Entry trigger for the Sewer Tunnel steel door (Phase 2). Lives on the
    /// "EntryTrigger" child of the door root, JUST IN FRONT of the door on the
    /// sewer-branch side (local centre (0, 0.9, -0.55), size (1.0, 1.8, 1.1)
    /// relative to the door root at (21, -3.20, 29.70) — i.e. world Z 28.6-29.7).
    ///
    /// It must stay south of the wall face (Z &lt;= 29.70): Wall_North is solid
    /// masonry and the player can never stand north of it, so a trigger there
    /// could never fire. The controller itself guards the call: it only
    /// transitions when the door is open and no transition is already running.
    ///
    /// OnTriggerStay covers the case where the player was already standing
    /// inside the volume when the door swung open (OnTriggerEnter already
    /// fired while the door was closed); the controller's isTransitioning
    /// guard makes the repeated calls harmless.
    /// </summary>
    public class SewerTunnelEntryTrigger : MonoBehaviour
    {
        // Assigned by SewerTunnelDoorBuilder.
        public SewerTunnelDoorController doorController;

        private void OnTriggerEnter(Collider other)
        {
            TryEnter(other);
        }

        private void OnTriggerStay(Collider other)
        {
            TryEnter(other);
        }

        private void TryEnter(Collider other)
        {
            if (doorController == null) return;
            FirstPersonPlayer player = other.GetComponentInParent<FirstPersonPlayer>();
            if (player != null)
            {
                doorController.TryEnterTunnel(player);
            }
        }
    }
}

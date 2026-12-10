using UnityEngine;

namespace MyVirtualCommunity.Client.World
{
    /// <summary>
    /// Return trigger inside the hand-dug Sewer Tunnel (Phase 2). Lives in
    /// SewerTunnelScene under Tunnel_Geometry ("Tunnel_ReturnTrigger", centre
    /// (23.8, -3.20, 28), size (1.2, 1.8, 1.6) — i.e. world X 23.2-24.4).
    ///
    /// The player enters the tunnel at X = 25.5, EAST of this volume, so it
    /// does not fire on arrival; walking back west across X = 24.4 triggers
    /// the return to the sewer branch. The door controller still lives in
    /// BorderCorridorScene (never unloaded), so it is found with
    /// FindFirstObjectByType.
    /// </summary>
    public class SewerTunnelReturnTrigger : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            FirstPersonPlayer player = other.GetComponentInParent<FirstPersonPlayer>();
            if (player == null) return;
            SewerTunnelDoorController doorController = FindFirstObjectByType<SewerTunnelDoorController>();
            if (doorController != null)
            {
                doorController.ReturnToSewer(player);
            }
        }
    }
}

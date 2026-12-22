using System;
using MyVirtualCommunity.Client.Progression;

namespace MyVirtualCommunity.Client.Remanencia
{
    /// <summary>
    /// Explicit local destination registry for Hotel de las Palomas departure authorizations (07.55).
    /// Contains exactly ONE executable destination: "origin" (return to Ciudad Juárez surface context).
    /// Alternate Remanencia territories remain unregistered and non-executable.
    /// </summary>
    public static class RemanenciaHotelDestinationRegistry
    {
        public const string OriginDestinationKey = ProgressionIds.HotelDestinationOrigin;

        public static bool IsExecutableDestination(string destinationKey)
        {
            return string.Equals(destinationKey, OriginDestinationKey, StringComparison.Ordinal);
        }

        public static bool TryResolveProposalToDestination(string decisionProposal, out string destinationKey)
        {
            destinationKey = null;
            if (string.Equals(decisionProposal, "GRANT_ORIGIN", StringComparison.Ordinal))
            {
                destinationKey = OriginDestinationKey;
                return true;
            }
            // GRANT_OTHER_REMANENCIA is explicitly NOT registered / NOT executable in 07.55.
            return false;
        }
    }
}

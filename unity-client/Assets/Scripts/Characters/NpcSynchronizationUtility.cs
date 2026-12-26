using System;
using System.Globalization;

namespace MyVirtualCommunity.Client.World
{
    public enum NpcSnapshotAuthority
    {
        WorldCore = 0,
        LocalFallback = 1
    }

    public enum SnapshotAcceptResult
    {
        Accepted = 0,
        AcceptedNoTimestamp = 1,
        AcceptedForcedResync = 2,
        DuplicateTimestamp = 3,
        RejectedStaleTimestamp = 4,
        RejectedInvalidTimestamp = 5,
        RejectedMissingTimestamp = 6
    }

    /// <summary>
    /// Monotonic ISO-8601 UTC watermark for a single temporal authority.
    /// Rejects strictly older timestamps EVEN when <c>forceResync</c> is requested,
    /// so an out-of-order response from the same authority can never overwrite a newer state.
    /// </summary>
    public sealed class NpcSnapshotClockGuard
    {
        private bool _hasWatermark;
        private DateTime _lastAcceptedUtc;

        public bool HasWatermark => _hasWatermark;
        public DateTime LastAcceptedUtc => _lastAcceptedUtc;

        public void Reset()
        {
            _hasWatermark = false;
            _lastAcceptedUtc = DateTime.MinValue;
        }

        public static bool TryParseUtcIso(string evaluatedAtIso, out DateTime parsedUtc)
        {
            if (string.IsNullOrWhiteSpace(evaluatedAtIso))
            {
                parsedUtc = DateTime.MinValue;
                return false;
            }
            return DateTime.TryParse(
                evaluatedAtIso.Trim(),
                CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                out parsedUtc);
        }

        public SnapshotAcceptResult EvaluateAndAccept(
            string evaluatedAtIso,
            bool forceResync = false,
            bool requireTimestamp = false)
        {
            if (string.IsNullOrWhiteSpace(evaluatedAtIso))
            {
                if (requireTimestamp)
                {
                    return SnapshotAcceptResult.RejectedMissingTimestamp;
                }
                return SnapshotAcceptResult.AcceptedNoTimestamp;
            }

            if (!TryParseUtcIso(evaluatedAtIso, out DateTime parsedUtc))
            {
                return SnapshotAcceptResult.RejectedInvalidTimestamp;
            }

            if (_hasWatermark)
            {
                if (parsedUtc < _lastAcceptedUtc)
                {
                    // Even forceResync MUST NOT accept an older snapshot from the same authority.
                    return SnapshotAcceptResult.RejectedStaleTimestamp;
                }
                if (parsedUtc == _lastAcceptedUtc)
                {
                    return forceResync
                        ? SnapshotAcceptResult.AcceptedForcedResync
                        : SnapshotAcceptResult.DuplicateTimestamp;
                }
            }

            _hasWatermark = true;
            _lastAcceptedUtc = parsedUtc;
            return forceResync
                ? SnapshotAcceptResult.AcceptedForcedResync
                : SnapshotAcceptResult.Accepted;
        }
    }

    /// <summary>
    /// Coordinates two completely independent monotonic watermarks:
    /// - <see cref="NpcSnapshotAuthority.WorldCore"/> (may be real, simulated, paused, or scaled)
    /// - <see cref="NpcSnapshotAuthority.LocalFallback"/> (typically wall-clock <c>DateTime.UtcNow</c>)
    ///
    /// A fallback timestamp NEVER advances or invalidates World Core's watermark, and
    /// World Core's timestamp NEVER advances or invalidates the fallback's watermark.
    /// </summary>
    public sealed class NpcAuthorityClockCoordinator
    {
        private readonly NpcSnapshotClockGuard _worldCoreGuard = new NpcSnapshotClockGuard();
        private readonly NpcSnapshotClockGuard _localFallbackGuard = new NpcSnapshotClockGuard();
        private bool _hasActiveAuthority;
        private NpcSnapshotAuthority _activeAuthority;

        public bool HasActiveAuthority => _hasActiveAuthority;
        public NpcSnapshotAuthority ActiveAuthority => _activeAuthority;

        public bool HasWorldCoreWatermark => _worldCoreGuard.HasWatermark;
        public DateTime LastWorldCoreWatermarkUtc => _worldCoreGuard.LastAcceptedUtc;

        public bool HasLocalFallbackWatermark => _localFallbackGuard.HasWatermark;
        public DateTime LastLocalFallbackWatermarkUtc => _localFallbackGuard.LastAcceptedUtc;

        public NpcSnapshotClockGuard GetGuard(NpcSnapshotAuthority authority)
        {
            return authority == NpcSnapshotAuthority.LocalFallback
                ? _localFallbackGuard
                : _worldCoreGuard;
        }

        public void ResetAll()
        {
            _worldCoreGuard.Reset();
            _localFallbackGuard.Reset();
            _hasActiveAuthority = false;
        }

        public void ResetAuthority(NpcSnapshotAuthority authority)
        {
            GetGuard(authority).Reset();
        }

        public static bool IsFreshAcceptance(SnapshotAcceptResult result)
        {
            return result == SnapshotAcceptResult.Accepted ||
                   result == SnapshotAcceptResult.AcceptedForcedResync ||
                   result == SnapshotAcceptResult.AcceptedNoTimestamp;
        }

        public SnapshotAcceptResult EvaluateAndAccept(
            NpcSnapshotAuthority authority,
            string evaluatedAtIso,
            bool forceResync = false,
            bool requireTimestamp = false)
        {
            NpcSnapshotClockGuard guard = GetGuard(authority);
            SnapshotAcceptResult res = guard.EvaluateAndAccept(evaluatedAtIso, forceResync, requireTimestamp);
            if (IsFreshAcceptance(res))
            {
                _hasActiveAuthority = true;
                _activeAuthority = authority;
            }
            return res;
        }
    }
}

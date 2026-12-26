using System;
using System.Diagnostics;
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
    /// Rejects strictly older timestamps and treats identical timestamps as
    /// strictly idempotent duplicates (<see cref="SnapshotAcceptResult.DuplicateTimestamp"/>)
    /// EVEN when <c>forceResync</c> is requested, so an out-of-order or repeated
    /// response from the same authority can never overwrite or re-apply state.
    /// </summary>
    public sealed class NpcSnapshotClockGuard
    {
        private bool _hasWatermark;
        private DateTime _lastAcceptedUtc;

        public bool HasWatermark => _hasWatermark;
        public DateTime LastAcceptedUtc => _lastAcceptedUtc;

        /// <summary>
        /// Clears this authority's watermark. Intended EXCLUSIVELY for explicit
        /// session reinitialization or deterministic tests — never for ordinary
        /// snapshot reception or <c>forceResync</c> handling.
        /// </summary>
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
                    // Strict idempotency: identical timestamps NEVER become AcceptedForcedResync.
                    return SnapshotAcceptResult.DuplicateTimestamp;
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
    /// Coordinates two completely independent monotonic watermarks plus independent
    /// monotonic runtime availability tracking for World Core:
    /// - <see cref="NpcSnapshotAuthority.WorldCore"/> (may be real, simulated, paused, or scaled)
    /// - <see cref="NpcSnapshotAuthority.LocalFallback"/> (typically wall-clock <c>DateTime.UtcNow</c>)
    ///
    /// A fallback timestamp NEVER advances or invalidates World Core's watermark, and
    /// World Core's timestamp NEVER advances or invalidates the fallback's watermark.
    /// Server availability is tracked via monotonic runtime seconds so a valid HTTP response
    /// carrying a duplicate timestamp (e.g., paused World Core clock) keeps World Core as the
    /// available authority without advancing temporal watermarks or re-applying duplicate state.
    /// </summary>
    public sealed class NpcAuthorityClockCoordinator
    {
        private readonly NpcSnapshotClockGuard _worldCoreGuard = new NpcSnapshotClockGuard();
        private readonly NpcSnapshotClockGuard _localFallbackGuard = new NpcSnapshotClockGuard();
        private bool _hasActiveAuthority;
        private NpcSnapshotAuthority _activeAuthority;
        private bool _hasWorldCoreAvailability;
        private double _lastWorldCoreResponseMonotonicSec;

        public bool HasActiveAuthority => _hasActiveAuthority;
        public NpcSnapshotAuthority ActiveAuthority => _activeAuthority;

        public bool HasWorldCoreAvailability => _hasWorldCoreAvailability;
        public double LastWorldCoreResponseMonotonicSec => _lastWorldCoreResponseMonotonicSec;

        public bool HasWorldCoreWatermark => _worldCoreGuard.HasWatermark;
        public DateTime LastWorldCoreWatermarkUtc => _worldCoreGuard.LastAcceptedUtc;

        public bool HasLocalFallbackWatermark => _localFallbackGuard.HasWatermark;
        public DateTime LastLocalFallbackWatermarkUtc => _localFallbackGuard.LastAcceptedUtc;

        public static double GetMonotonicRuntimeSeconds()
        {
            return Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
        }

        public static bool IsValidServerAvailabilityResponse(SnapshotAcceptResult result)
        {
            return IsFreshAcceptance(result) || result == SnapshotAcceptResult.DuplicateTimestamp;
        }

        public NpcSnapshotClockGuard GetGuard(NpcSnapshotAuthority authority)
        {
            return authority == NpcSnapshotAuthority.LocalFallback
                ? _localFallbackGuard
                : _worldCoreGuard;
        }

        /// <summary>
        /// Clears all watermarks, active authority, and World Core availability tracking.
        /// Intended EXCLUSIVELY for explicit session reinitialization or deterministic tests —
        /// never for ordinary snapshot reception or <c>forceResync</c> handling.
        /// </summary>
        public void ResetAll()
        {
            _worldCoreGuard.Reset();
            _localFallbackGuard.Reset();
            _hasActiveAuthority = false;
            _hasWorldCoreAvailability = false;
            _lastWorldCoreResponseMonotonicSec = 0.0;
        }

        /// <summary>
        /// Clears a single authority's temporal watermark.
        /// Intended EXCLUSIVELY for explicit session reinitialization or deterministic tests —
        /// never for ordinary snapshot reception or <c>forceResync</c> handling.
        /// </summary>
        public void ResetAuthority(NpcSnapshotAuthority authority)
        {
            GetGuard(authority).Reset();
        }

        public void RecordWorldCoreAvailability(SnapshotAcceptResult result, double monotonicNowSeconds)
        {
            if (!IsValidServerAvailabilityResponse(result))
            {
                return;
            }
            _hasWorldCoreAvailability = true;
            _lastWorldCoreResponseMonotonicSec = monotonicNowSeconds;
            _hasActiveAuthority = true;
            _activeAuthority = NpcSnapshotAuthority.WorldCore;
        }

        public double GetSecondsSinceLastWorldCoreResponse(double monotonicNowSeconds)
        {
            if (!_hasWorldCoreAvailability)
            {
                return double.PositiveInfinity;
            }
            return Math.Max(0.0, monotonicNowSeconds - _lastWorldCoreResponseMonotonicSec);
        }

        public bool IsWorldCoreAvailable(double monotonicNowSeconds, double unavailabilityThresholdSeconds)
        {
            return _hasWorldCoreAvailability &&
                   GetSecondsSinceLastWorldCoreResponse(monotonicNowSeconds) <= unavailabilityThresholdSeconds;
        }

        /// <summary>
        /// Deterministic test helper that ages the monotonic World Core availability timestamp
        /// without requiring real wall-clock waits.
        /// </summary>
        public void ShiftWorldCoreAvailabilityForTesting(double deltaSeconds)
        {
            if (!_hasWorldCoreAvailability)
            {
                return;
            }
            _lastWorldCoreResponseMonotonicSec -= deltaSeconds;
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

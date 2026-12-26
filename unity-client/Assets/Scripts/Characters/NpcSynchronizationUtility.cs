using System;
using System.Globalization;

namespace MyVirtualCommunity.Client.World
{
    public enum SnapshotAcceptResult
    {
        Accepted = 0,
        AcceptedNoTimestamp = 1,
        AcceptedForcedResync = 2,
        DuplicateTimestamp = 3,
        RejectedStaleTimestamp = 4,
        RejectedInvalidTimestamp = 5
    }

    /// <summary>
    /// Monotonic ISO-8601 UTC timestamp guard ensuring older/out-of-order HTTP snapshots
    /// never overwrite newer authoritative state or reset freshness timers.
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

        public SnapshotAcceptResult EvaluateAndAccept(string evaluatedAtIso, bool forceResync = false)
        {
            if (string.IsNullOrWhiteSpace(evaluatedAtIso))
            {
                return forceResync
                    ? SnapshotAcceptResult.AcceptedForcedResync
                    : SnapshotAcceptResult.AcceptedNoTimestamp;
            }

            if (!DateTime.TryParse(
                    evaluatedAtIso.Trim(),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                    out DateTime parsedUtc))
            {
                return SnapshotAcceptResult.RejectedInvalidTimestamp;
            }

            if (forceResync)
            {
                _hasWatermark = true;
                _lastAcceptedUtc = parsedUtc;
                return SnapshotAcceptResult.AcceptedForcedResync;
            }

            if (_hasWatermark)
            {
                if (parsedUtc < _lastAcceptedUtc)
                {
                    return SnapshotAcceptResult.RejectedStaleTimestamp;
                }
                if (parsedUtc == _lastAcceptedUtc)
                {
                    return SnapshotAcceptResult.DuplicateTimestamp;
                }
            }

            _hasWatermark = true;
            _lastAcceptedUtc = parsedUtc;
            return SnapshotAcceptResult.Accepted;
        }
    }
}

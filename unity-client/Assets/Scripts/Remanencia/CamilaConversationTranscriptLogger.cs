using System;
using System.Collections.Concurrent;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace MyVirtualCommunity.Client.Remanencia
{
    [Serializable]
    public sealed class CamilaTranscriptRecord
    {
        public string timestampUtc;
        public string conversationId;
        public string turnId;
        public int turnNumber;
        public string speaker;
        public string language;
        public string text;
        public string source;
    }

    [Serializable]
    public sealed class CamilaShadowEvidenceRecord
    {
        public string timestampUtc;
        public string eventType;
        public string conversationId;
        public string turnId;
        public int turnNumber;
        public string speaker;
        public string sourceId;
        public string status;
        public string conversationStatus;
        public string evaluatorMode;
        public string progressionOutcome;
        public string[] newlySupportedConcepts;
        public string[] accumulatedSupportedConcepts;
        public string failureCategory;
    }

    /// <summary>
    /// Optional, local-only append-only JSONL transcript logger for Camila (07.42E).
    /// Records strictly player-visible conversation messages and safe provider-error categories
    /// under Application.persistentDataPath/Remanencia/CamilaLogs/. Never logs prompts,
    /// private recollections, verifier facts, progression flags, or credentials.
    /// </summary>
    public sealed class CamilaConversationTranscriptLogger
    {
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        private static readonly Regex UnsafeIdChars = new Regex(@"[^A-Za-z0-9_-]", RegexOptions.Compiled);

        private readonly ConcurrentQueue<string> pendingLines = new ConcurrentQueue<string>();
        private readonly object fileLock = new object();
        private readonly string baseDirectoryOverride;

        private string activeConversationId = string.Empty;
        private string activeFilePath = string.Empty;
        private bool loggedPathToConsole;
        private int workerRunning;

        public CamilaConversationTranscriptLogger(string baseDirectoryOverride = null)
        {
            this.baseDirectoryOverride = baseDirectoryOverride;
        }

        public string ActiveFilePath => activeFilePath;

        public string GetLogsDirectory()
        {
            if (!string.IsNullOrEmpty(baseDirectoryOverride))
            {
                return baseDirectoryOverride;
            }
            return Path.Combine(Application.persistentDataPath, "Remanencia", "CamilaLogs");
        }

        public static string SanitizeConversationId(string conversationId)
        {
            if (string.IsNullOrWhiteSpace(conversationId)) return "session";
            string cleaned = UnsafeIdChars.Replace(conversationId.Trim(), "_");
            if (cleaned.Length > 48) cleaned = cleaned.Substring(0, 48);
            return string.IsNullOrEmpty(cleaned) ? "session" : cleaned;
        }

        public void ResetSession()
        {
            FlushPendingForTesting();
            activeConversationId = string.Empty;
            activeFilePath = string.Empty;
            loggedPathToConsole = false;
        }

        public void LogPlayerMessage(
            bool enabled,
            string conversationId,
            string turnId,
            int turnNumber,
            string language,
            string visibleText)
        {
            if (!enabled || string.IsNullOrEmpty(visibleText)) return;
            EnqueueRecord(conversationId, turnId, turnNumber, "player", language, visibleText, string.Empty);
        }

        public void LogCamilaMessage(
            bool enabled,
            string conversationId,
            string turnId,
            int turnNumber,
            string language,
            string visibleText,
            string source)
        {
            if (!enabled || string.IsNullOrEmpty(visibleText)) return;
            EnqueueRecord(conversationId, turnId, turnNumber, "camila", language, visibleText, source ?? string.Empty);
        }

        public void LogProviderDiagnostic(
            bool enabled,
            string conversationId,
            string turnId,
            int turnNumber,
            string language,
            string safeCategory)
        {
            if (!enabled) return;
            string category = string.IsNullOrWhiteSpace(safeCategory) ? "provider_unavailable" : safeCategory.Trim();
            EnqueueRecord(conversationId, turnId, turnNumber, "diagnostic", language, category, "provider_error");
        }

        public void LogSourceEvidenceShadowDispatched(
            bool enabled,
            string conversationId,
            string turnId,
            int turnNumber,
            string sourceId)
        {
            if (!enabled) return;
            EnqueueShadowRecord(
                "evaluation_dispatched",
                conversationId,
                turnId,
                turnNumber,
                sourceId,
                "dispatched",
                "pending",
                "pending",
                "none",
                Array.Empty<string>(),
                Array.Empty<string>(),
                string.Empty);
        }

        public void LogSourceEvidenceShadowSkipped(
            bool enabled,
            string conversationId,
            string turnId,
            int turnNumber,
            string sourceId)
        {
            if (!enabled) return;
            EnqueueShadowRecord(
                "evaluation_skipped_already_completed",
                conversationId,
                turnId,
                turnNumber,
                sourceId,
                "skipped",
                "already_completed",
                "skipped",
                "already_completed",
                Array.Empty<string>(),
                Array.Empty<string>(),
                string.Empty);
        }

        public void LogSourceEvidenceShadowIgnored(
            bool enabled,
            string conversationId,
            string turnId,
            int turnNumber,
            string sourceId,
            string reason)
        {
            if (!enabled) return;
            EnqueueShadowRecord(
                "evaluation_ignored",
                conversationId,
                turnId,
                turnNumber,
                sourceId,
                "ignored",
                "ignored",
                "unknown",
                "none",
                Array.Empty<string>(),
                Array.Empty<string>(),
                string.IsNullOrWhiteSpace(reason) ? "obsolete_conversation" : reason.Trim());
        }

        public void LogSourceEvidenceShadowResult(
            bool enabled,
            string conversationId,
            string turnId,
            int turnNumber,
            string sourceId,
            string status,
            string[] newlySupportedConcepts,
            string[] accumulatedSupportedConcepts,
            string conversationStatus = null,
            string evaluatorMode = null,
            string progressionOutcome = "none")
        {
            if (!enabled) return;
            EnqueueShadowRecord(
                "evaluation_completed",
                conversationId,
                turnId,
                turnNumber,
                sourceId,
                status,
                string.IsNullOrEmpty(conversationStatus) ? status : conversationStatus,
                string.IsNullOrEmpty(evaluatorMode) ? "unknown" : evaluatorMode,
                string.IsNullOrEmpty(progressionOutcome) ? "none" : progressionOutcome,
                newlySupportedConcepts,
                accumulatedSupportedConcepts,
                string.Empty);
        }

        public void LogSourceEvidenceShadowFailure(
            bool enabled,
            string conversationId,
            string turnId,
            int turnNumber,
            string sourceId,
            string safeFailureCategory,
            string preservedConversationStatus = "not_indicated",
            string[] preservedAccumulatedConcepts = null,
            string evaluatorMode = null,
            string eventType = "evaluation_failed")
        {
            if (!enabled) return;
            string failure = string.IsNullOrWhiteSpace(safeFailureCategory)
                ? "evaluator_unavailable"
                : safeFailureCategory.Trim();
            EnqueueShadowRecord(
                string.IsNullOrWhiteSpace(eventType) ? "evaluation_failed" : eventType,
                conversationId,
                turnId,
                turnNumber,
                sourceId,
                "failed",
                string.IsNullOrEmpty(preservedConversationStatus) ? "not_indicated" : preservedConversationStatus,
                string.IsNullOrEmpty(evaluatorMode) ? "unknown" : evaluatorMode,
                "none",
                Array.Empty<string>(),
                preservedAccumulatedConcepts ?? Array.Empty<string>(),
                failure);
        }

        public void FlushPendingForTesting()
        {
            DrainQueueToFile();
        }

        private void EnqueueShadowRecord(
            string eventType,
            string conversationId,
            string turnId,
            int turnNumber,
            string sourceId,
            string status,
            string conversationStatus,
            string evaluatorMode,
            string progressionOutcome,
            string[] newlySupportedConcepts,
            string[] accumulatedSupportedConcepts,
            string failureCategory)
        {
            try
            {
                EnsureSessionFile(conversationId);
                if (string.IsNullOrEmpty(activeFilePath)) return;

                var record = new CamilaShadowEvidenceRecord
                {
                    timestampUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                    eventType = eventType ?? "evaluation_completed",
                    conversationId = conversationId ?? string.Empty,
                    turnId = turnId ?? string.Empty,
                    turnNumber = Math.Max(0, turnNumber),
                    speaker = "source_evidence_shadow",
                    sourceId = sourceId ?? string.Empty,
                    status = status ?? string.Empty,
                    conversationStatus = conversationStatus ?? string.Empty,
                    evaluatorMode = evaluatorMode ?? "unknown",
                    progressionOutcome = progressionOutcome ?? "none",
                    newlySupportedConcepts = newlySupportedConcepts ?? Array.Empty<string>(),
                    accumulatedSupportedConcepts = accumulatedSupportedConcepts ?? Array.Empty<string>(),
                    failureCategory = failureCategory ?? string.Empty
                };

                EnqueueSerializedLine(JsonUtility.ToJson(record));
            }
            catch
            {
                // Logging must never interrupt or crash gameplay/conversation.
            }
        }

        private void EnqueueRecord(
            string conversationId,
            string turnId,
            int turnNumber,
            string speaker,
            string language,
            string text,
            string source)
        {
            try
            {
                EnsureSessionFile(conversationId);
                if (string.IsNullOrEmpty(activeFilePath)) return;

                var record = new CamilaTranscriptRecord
                {
                    timestampUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                    conversationId = conversationId ?? string.Empty,
                    turnId = turnId ?? string.Empty,
                    turnNumber = Math.Max(0, turnNumber),
                    speaker = speaker ?? string.Empty,
                    language = language == "es" ? "es" : "en",
                    text = text ?? string.Empty,
                    source = source ?? string.Empty
                };

                EnqueueSerializedLine(JsonUtility.ToJson(record));
            }
            catch
            {
                // Logging must never interrupt or crash gameplay/conversation.
            }
        }

        private void EnqueueSerializedLine(string jsonLine)
        {
            pendingLines.Enqueue(jsonLine);

            if (Interlocked.CompareExchange(ref workerRunning, 1, 0) == 0)
            {
                Task.Run(() =>
                {
                    try
                    {
                        DrainQueueToFile();
                    }
                    finally
                    {
                        Interlocked.Exchange(ref workerRunning, 0);
                        if (!pendingLines.IsEmpty && Interlocked.CompareExchange(ref workerRunning, 1, 0) == 0)
                        {
                            try { DrainQueueToFile(); }
                            finally { Interlocked.Exchange(ref workerRunning, 0); }
                        }
                    }
                });
            }
        }

        private void EnsureSessionFile(string conversationId)
        {
            lock (fileLock)
            {
                string safeId = SanitizeConversationId(conversationId);
                if (!string.IsNullOrEmpty(activeFilePath) && string.Equals(activeConversationId, safeId, StringComparison.Ordinal))
                {
                    return;
                }

                string dir = GetLogsDirectory();
                Directory.CreateDirectory(dir);

                string stamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
                string fileName = $"camila_{stamp}_{safeId}.jsonl";
                string candidate = Path.Combine(dir, fileName);
                int suffix = 1;
                while (File.Exists(candidate))
                {
                    candidate = Path.Combine(dir, $"camila_{stamp}_{safeId}_{suffix}.jsonl");
                    suffix++;
                }

                activeConversationId = safeId;
                activeFilePath = candidate;

                if (!loggedPathToConsole)
                {
                    loggedPathToConsole = true;
                    Debug.Log($"[CamilaTranscript] Local conversation log: {activeFilePath}");
                }
            }
        }

        private void DrainQueueToFile()
        {
            lock (fileLock)
            {
                if (string.IsNullOrEmpty(activeFilePath) || pendingLines.IsEmpty) return;

                try
                {
                    using (var fs = new FileStream(activeFilePath, FileMode.Append, FileAccess.Write, FileShare.Read))
                    using (var writer = new StreamWriter(fs, Utf8NoBom))
                    {
                        while (pendingLines.TryDequeue(out string line))
                        {
                            writer.WriteLine(line);
                        }
                        writer.Flush();
                    }
                }
                catch
                {
                    // Drain failed lines silently so memory cannot grow unbounded on persistent disk error.
                    while (pendingLines.TryDequeue(out _)) { }
                }
            }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace MyVirtualCommunity.Client.Progression
{
    public enum DiscoveryNotificationKind
    {
        Evidence,
        Knowledge,
        Artifact,
        Milestone
    }

    public sealed class ProgressionDiscoveryNotification
    {
        public DiscoveryNotificationKind Kind { get; }
        public string EntryId { get; }

        public ProgressionDiscoveryNotification(DiscoveryNotificationKind kind, string entryId)
        {
            Kind = kind;
            EntryId = entryId ?? string.Empty;
        }
    }

    /// <summary>
    /// Authoritative local single-player narrative progression service.
    /// Operates 100% offline using LocalProgressionStorage (Application.persistentDataPath),
    /// separates Permanent, Evolving, and Temporal state categories, and enforces strict
    /// separation from World Core simulation authority and player world transforms.
    /// </summary>
    public sealed class PlayerProgressionService
    {
        private static PlayerProgressionService sharedInstance;
        private static bool quitHookRegistered = false;

        private readonly LocalProgressionStorage storage;
        private readonly Func<DateTime> utcNowProvider;

        private ProgressionSaveData currentData;
        private ProgressionLoadResult lastLoadResult;
        private ProgressionSaveResult lastSaveResult;
        private bool isInitialized = false;
        private bool isWriteProtectedDueToLoadFailure = false;
        private bool recoveredFromBackupOnInit = false;
        private bool hasUnsavedChanges = false;
        // Option A per-visit transient runtime state: resets on every new Hotel visit and never persists.
        private bool hasReachedSurveillanceRoomThisVisit = false;

        public event Action<ProgressionSaveData> OnProgressionChanged;
        public event Action<ProgressionDiscoveryNotification> OnNewDiscoveryRecorded;

        public LocalProgressionStorage Storage => storage;
        public ProgressionSaveData CurrentData
        {
            get
            {
                EnsureInitialized();
                return currentData;
            }
        }

        public ProgressionLoadResult LastLoadResult
        {
            get
            {
                EnsureInitialized();
                return lastLoadResult;
            }
        }

        public ProgressionSaveResult LastSaveResult => lastSaveResult;
        public bool IsWriteProtectedDueToLoadFailure => isWriteProtectedDueToLoadFailure;
        public bool HasLoadedExistingSave => lastLoadResult != null && lastLoadResult.IsSuccess;
        public bool HasUnsavedChanges => hasUnsavedChanges;

        public static bool HasSharedInstance => sharedInstance != null;

        public static PlayerProgressionService Shared
        {
            get
            {
                if (sharedInstance == null)
                {
                    sharedInstance = new PlayerProgressionService(new LocalProgressionStorage());
                    sharedInstance.EnsureInitialized();
                    RegisterQuitHook();
                }
                return sharedInstance;
            }
        }

        public PlayerProgressionService(LocalProgressionStorage storage, Func<DateTime> utcNowProvider = null)
        {
            this.storage = storage ?? throw new ArgumentNullException(nameof(storage));
            this.utcNowProvider = utcNowProvider ?? (() => DateTime.UtcNow);
        }

        /// <summary>
        /// Allows automated tests to substitute an isolated temp-directory progression service.
        /// </summary>
        public static void SetSharedForTesting(PlayerProgressionService service)
        {
            sharedInstance = service;
        }

        public static void ResetSharedForTesting()
        {
            sharedInstance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticsOnSubsystemRegistration()
        {
            Application.quitting -= HandleApplicationQuitting;
            quitHookRegistered = false;
            sharedInstance = null;
        }

        private static void RegisterQuitHook()
        {
            if (quitHookRegistered) return;
            quitHookRegistered = true;
            Application.quitting -= HandleApplicationQuitting;
            Application.quitting += HandleApplicationQuitting;
        }

        private static void HandleApplicationQuitting()
        {
            if (sharedInstance != null && sharedInstance.hasUnsavedChanges && !sharedInstance.isWriteProtectedDueToLoadFailure)
            {
                sharedInstance.SaveNow();
            }
        }

        /// <summary>
        /// Loads existing local progression on first access. Never silently overwrites corrupted
        /// or unsupported save files.
        /// </summary>
        public ProgressionLoadResult EnsureInitialized()
        {
            if (isInitialized) return lastLoadResult;
            return ReloadFromDisk();
        }

        public ProgressionLoadResult ReloadFromDisk()
        {
            isInitialized = true;
            hasUnsavedChanges = false;
            recoveredFromBackupOnInit = false;
            isWriteProtectedDueToLoadFailure = false;

            ProgressionLoadResult result = storage.Load();
            lastLoadResult = result;

            switch (result.Status)
            {
                case ProgressionLoadStatus.Loaded:
                    currentData = result.Data;
                    currentData.Normalize();
                    // El Señor payment buys a single crossing in the active night/session only;
                    // never carry an expired crossing payment across app restarts.
                    currentData.evolving.hasPaidSenor = false;
                    break;

                case ProgressionLoadStatus.LoadedFromBackup:
                    currentData = result.Data;
                    currentData.Normalize();
                    currentData.evolving.hasPaidSenor = false;
                    recoveredFromBackupOnInit = true;
                    Debug.LogWarning($"[Progression] {result.ErrorMessage}");
                    break;

                case ProgressionLoadStatus.NotFound:
                    currentData = ProgressionSaveData.CreateNew(utcNowProvider());
                    break;

                case ProgressionLoadStatus.Corrupted:
                case ProgressionLoadStatus.UnsupportedVersion:
                case ProgressionLoadStatus.IoError:
                    currentData = ProgressionSaveData.CreateNew(utcNowProvider());
                    isWriteProtectedDueToLoadFailure = true;
                    Debug.LogWarning(
                        $"[Progression] Local save load failed ({result.Status}): {result.ErrorMessage}. " +
                        "Existing save file has been preserved untouched; automatic writes are paused until a New Game is explicitly started.");
                    break;
            }

            OnProgressionChanged?.Invoke(currentData);
            return result;
        }

        /// <summary>
        /// Starts a clean new playthrough. If a prior save (valid, corrupted, or unsupported) exists
        /// on disk, it is archived safely rather than silently destroyed.
        /// </summary>
        public ProgressionSaveResult StartNewGame(bool archiveExisting = true)
        {
            isInitialized = true;
            if (archiveExisting && (storage.HasPrimaryFile || storage.HasBackupFile))
            {
                storage.ArchiveExistingSavesForNewGame("newgame");
            }

            currentData = ProgressionSaveData.CreateNew(utcNowProvider());
            isWriteProtectedDueToLoadFailure = false;
            recoveredFromBackupOnInit = false;
            hasUnsavedChanges = true;

            ProgressionSaveResult saveResult = SaveNow(allowArchiveUnreadable: archiveExisting);
            if (saveResult.Success)
            {
                lastLoadResult = new ProgressionLoadResult(
                    ProgressionLoadStatus.Loaded,
                    currentData,
                    storage.PrimaryFilePath,
                    backupUsed: false,
                    detectedSchemaVersion: currentData.schemaVersion,
                    errorMessage: string.Empty);
            }
            OnProgressionChanged?.Invoke(currentData);
            return saveResult;
        }

        /// <summary>
        /// Persists the current player progression atomically to disk.
        /// Refuses to overwrite an unreadable or unsupported save unless explicitly permitted.
        /// </summary>
        public ProgressionSaveResult SaveNow(bool allowArchiveUnreadable = false)
        {
            EnsureInitialized();

            if (isWriteProtectedDueToLoadFailure && !allowArchiveUnreadable)
            {
                string msg = lastLoadResult != null
                    ? $"Write skipped to protect unreadable/unsupported save ({lastLoadResult.Status}: {lastLoadResult.ErrorMessage})."
                    : "Write skipped due to prior load failure.";
                lastSaveResult = new ProgressionSaveResult(false, storage.PrimaryFilePath, false, string.Empty, msg);
                return lastSaveResult;
            }

            DateTime now = utcNowProvider();
            currentData.Normalize();
            currentData.updatedAtUtc = ProgressionSaveData.FormatUtc(now);
            currentData.saveSequence++;

            bool shouldArchiveUnreadable = allowArchiveUnreadable || recoveredFromBackupOnInit;
            ProgressionSaveResult result = storage.Save(currentData, archiveUnreadableExisting: shouldArchiveUnreadable);
            lastSaveResult = result;

            if (result.Success)
            {
                hasUnsavedChanges = false;
                recoveredFromBackupOnInit = false;
                if (allowArchiveUnreadable)
                {
                    isWriteProtectedDueToLoadFailure = false;
                }
            }
            else
            {
                // Roll back sequence counter when write was refused/failed
                currentData.saveSequence = Math.Max(0, currentData.saveSequence - 1);
                Debug.LogWarning($"[Progression] Save failed: {result.ErrorMessage}");
            }

            return result;
        }

        // ---------------------------------------------------------------------
        // Read Queries (Permanent, Evolving, Temporal, Checkpoint)
        // ---------------------------------------------------------------------

        public string LatestCheckpointId => CurrentData.latestCheckpointId;

        public bool HasDiscoveredEvidence(string evidenceId)
        {
            string canonical = ProgressionIds.CanonicalizeEvidenceId(evidenceId);
            return ContainsId(CurrentData.permanent.discoveredEvidenceIds, canonical);
        }

        public bool HasLearnedCode(string codeId)
        {
            return ContainsId(CurrentData.permanent.learnedCodeIds, codeId);
        }

        public bool HasLearnedCodeForDoor(string doorId)
        {
            if (doorId == ProgressionIds.DoorBuildingASouth)
            {
                // Explicitly require the sewer-clue sequence learned-code ID so legacy saves
                // holding the old demonstration code do not falsely claim discovery of 581926.
                return HasLearnedCode(ProgressionIds.CodeBuildingASouthFromSewerClues);
            }
            if (doorId == ProgressionIds.SafeBackroomsOmegaVault)
            {
                return HasLearnedCode(ProgressionIds.CodeOmegaVaultSafe) ||
                       IsDoorPuzzleSolved(ProgressionIds.SafeBackroomsOmegaVault);
            }
            return IsDoorPuzzleSolved(doorId);
        }

        public bool HasDiscoveredAllThreeSewerClues()
        {
            return HasDiscoveredEvidence(ProgressionIds.ClueSewerSectorC0) &&
                   HasDiscoveredEvidence(ProgressionIds.ClueCisternElNudo) &&
                   HasDiscoveredEvidence(ProgressionIds.ClueAbasoloSiphon);
        }

        public bool IsPuzzleSolved(string puzzleId)
        {
            return ContainsId(CurrentData.permanent.solvedPuzzleIds, puzzleId);
        }

        public bool IsDoorPuzzleSolved(string doorId)
        {
            return IsPuzzleSolved(ProgressionIds.PuzzleForDoor(doorId));
        }

        public bool HasAcquiredArtifact(string artifactId)
        {
            return ContainsId(CurrentData.permanent.acquiredArtifactIds, artifactId);
        }

        public bool HasMilestone(string milestoneId)
        {
            return ContainsId(CurrentData.permanent.unlockedMilestoneIds, milestoneId);
        }

        public bool IsHoldingOjoDelUmbral =>
            HasAcquiredArtifact(ProgressionIds.ArtifactOjoDelUmbral) &&
            CurrentData.evolving.ojoDelUmbralPlacement == ProgressionIds.PlacementCarried;

        public bool IsLasserPortalCurrentlyActive =>
            HasAcquiredArtifact(ProgressionIds.ArtifactOjoDelUmbral) &&
            CurrentData.evolving.lasserPortalCurrentlyActive &&
            CurrentData.evolving.ojoDelUmbralPlacement == ProgressionIds.PlacementSocketedLasserPortal;

        public bool IsSewerOutflowGateOpened => CurrentData.evolving.sewerOutflowGateOpened;

        public bool HasTunnelKey => CurrentData.evolving.hasTunnelKey;

        public bool HasPaidSenor => CurrentData.evolving.hasPaidSenor;

        public bool IsSewerTunnelDoorOpened => CurrentData.evolving.sewerTunnelDoorOpened;

        public string GetEvolvingFlag(string key, string defaultValue = "")
        {
            if (string.IsNullOrWhiteSpace(key)) return defaultValue;
            string trimmed = key.Trim();
            List<NarrativeStateEntry> flags = CurrentData.evolving.flags;
            for (int i = 0; i < flags.Count; i++)
            {
                if (string.Equals(flags[i].key, trimmed, StringComparison.Ordinal))
                {
                    return flags[i].value;
                }
            }
            return defaultValue;
        }

        public TemporalProgressionEntry GetTemporalEntry(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            string trimmed = id.Trim();
            List<TemporalProgressionEntry> list = CurrentData.temporal.entries;
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].id, trimmed, StringComparison.Ordinal))
                {
                    return list[i];
                }
            }
            return null;
        }

        // ---------------------------------------------------------------------
        // Gameplay Integration Operations (Explicit, Minimal, Side-Effect Clear)
        // ---------------------------------------------------------------------

        public bool RecordUndergroundEntered(bool autoSave = true)
        {
            EnsureInitialized();
            bool addedMilestone = AddUnique(currentData.permanent.unlockedMilestoneIds, ProgressionIds.MilestoneUndergroundNetworkEntered);
            bool changed = addedMilestone;
            changed |= TryAdvanceCheckpoint(ProgressionIds.CheckpointUndergroundEntered);
            ProgressionDiscoveryNotification notification = addedMilestone
                ? new ProgressionDiscoveryNotification(DiscoveryNotificationKind.Milestone, ProgressionIds.MilestoneUndergroundNetworkEntered)
                : null;
            return FinalizeMutation(changed, autoSave, notification);
        }

        public bool RecordSewerOutflowGateState(bool isOpen, bool autoSave = true)
        {
            EnsureInitialized();
            bool addedMilestone = false;
            bool changed = false;
            if (isOpen)
            {
                addedMilestone = AddUnique(currentData.permanent.unlockedMilestoneIds, ProgressionIds.MilestoneRioBravoOutflowOpened);
                changed |= addedMilestone;
            }
            if (currentData.evolving.sewerOutflowGateOpened != isOpen)
            {
                currentData.evolving.sewerOutflowGateOpened = isOpen;
                changed = true;
            }
            ProgressionDiscoveryNotification notification = addedMilestone
                ? new ProgressionDiscoveryNotification(DiscoveryNotificationKind.Milestone, ProgressionIds.MilestoneRioBravoOutflowOpened)
                : null;
            return FinalizeMutation(changed, autoSave, notification);
        }

        /// <summary>
        /// Records that the player acquired the unique key to the steel door in the
        /// Gardenias East sewer branch (Sewer Tunnel, Phase 2).
        /// </summary>
        /// <remarks>
        /// Design correction (El Señor de Los Suelos, approved 2026-12-10): El Señor
        /// does NOT hand the player this key and the payment does NOT grant it.
        /// Paying him buys ONE crossing (see RecordSenorPaymentSimulated); the key
        /// itself remains a separate acquisition. Do not call this from his flow.
        /// </remarks>
        public bool RecordTunnelKeyAcquired(bool autoSave = true)
        {
            EnsureInitialized();
            if (currentData.evolving.hasTunnelKey) return false;
            currentData.evolving.hasTunnelKey = true;
            return FinalizeMutation(true, autoSave);
        }

        /// <summary>
        /// Records the simulated payment to El Señor de Los Suelos for ONE crossing
        /// through the steel door during the active night/cycle only.
        /// Not a permanent task or mission: never grants the tunnel key, never unlocks
        /// a permanent milestone, and is always reset on session load or cycle end so
        /// every crossing requires a fresh payment.
        /// </summary>
        public bool RecordSenorPaymentSimulated(bool autoSave = true)
        {
            EnsureInitialized();
            if (currentData.evolving.hasPaidSenor) return false;
            currentData.evolving.hasPaidSenor = true;
            // Transactional per-crossing toll only: keep in-memory for the active cycle
            // and never persist as a completed mission/task across sessions.
            OnProgressionChanged?.Invoke(currentData);
            return true;
        }

        /// <summary>
        /// Clears the per-night payment flag when El Señor despawns (off_stage).
        /// The permanent milestone:el-senor-paid history is kept: only the
        /// evolving "paid for tonight" flag is reset, so the next night the
        /// player must pay again for a new crossing.
        /// </summary>
        public bool ClearSenorPayment(bool autoSave = true)
        {
            EnsureInitialized();
            if (!currentData.evolving.hasPaidSenor) return false;
            currentData.evolving.hasPaidSenor = false;
            return FinalizeMutation(true, autoSave);
        }

        /// <summary>
        /// Records the open/closed state of the Sewer Tunnel steel door. Mirror of
        /// RecordSewerOutflowGateState without the milestone: opening this door is
        /// not itself a milestone; entering the tunnel is (see RecordSewerTunnelEntered).
        /// </summary>
        public bool RecordSewerTunnelDoorState(bool isOpen, bool autoSave = true)
        {
            EnsureInitialized();
            if (currentData.evolving.sewerTunnelDoorOpened == isOpen) return false;
            currentData.evolving.sewerTunnelDoorOpened = isOpen;
            return FinalizeMutation(true, autoSave);
        }

        /// <summary>
        /// Records the player's first entry into the hand-dug Sewer Tunnel (Phase 2).
        /// Mirror of RecordUndergroundEntered: milestone only, no checkpoint advance
        /// (no tunnel checkpoint exists yet).
        /// </summary>
        public bool RecordSewerTunnelEntered(bool autoSave = true)
        {
            EnsureInitialized();
            bool addedMilestone = AddUnique(currentData.permanent.unlockedMilestoneIds, ProgressionIds.MilestoneSewerTunnelEntered);
            ProgressionDiscoveryNotification notification = addedMilestone
                ? new ProgressionDiscoveryNotification(DiscoveryNotificationKind.Milestone, ProgressionIds.MilestoneSewerTunnelEntered)
                : null;
            return FinalizeMutation(addedMilestone, autoSave, notification);
        }

        /// <summary>
        /// Records the player's first emergence through the exit manhole onto E 6th Ave, El Paso (Phase 4/5).
        /// Permanent, idempotent milestone with a single deduplicated Discovery Journal notification.
        /// </summary>
        public bool RecordElPasoE6thAveReached(bool autoSave = true)
        {
            EnsureInitialized();
            bool addedMilestone = AddUnique(currentData.permanent.unlockedMilestoneIds, ProgressionIds.MilestoneElPasoE6thAveReached);
            ProgressionDiscoveryNotification notification = addedMilestone
                ? new ProgressionDiscoveryNotification(DiscoveryNotificationKind.Milestone, ProgressionIds.MilestoneElPasoE6thAveReached)
                : null;
            return FinalizeMutation(addedMilestone, autoSave, notification);
        }

        public bool RecordKeypadDoorUnlocked(string doorId, bool autoSave = true)
        {
            EnsureInitialized();
            if (string.IsNullOrWhiteSpace(doorId)) return false;

            bool changed = false;
            string puzzleId = ProgressionIds.PuzzleForDoor(doorId);
            bool addedPuzzle = AddUnique(currentData.permanent.solvedPuzzleIds, puzzleId);
            changed |= addedPuzzle;

            ProgressionDiscoveryNotification notification = null;
            if (doorId == ProgressionIds.DoorBuildingASouth)
            {
                bool addedCode = AddUnique(currentData.permanent.learnedCodeIds, ProgressionIds.CodeBuildingASouthFromSewerClues);
                changed |= addedCode;
                changed |= AddUnique(currentData.permanent.unlockedMilestoneIds, ProgressionIds.MilestoneSecretRoomKeypadUnlocked);
                changed |= TryAdvanceCheckpoint(ProgressionIds.CheckpointSecretDoorUnlocked);
                if (addedCode || addedPuzzle)
                {
                    notification = new ProgressionDiscoveryNotification(
                        DiscoveryNotificationKind.Knowledge,
                        addedCode ? ProgressionIds.CodeBuildingASouthFromSewerClues : puzzleId);
                }
            }
            else if (doorId == ProgressionIds.SafeBackroomsOmegaVault)
            {
                bool addedCode = AddUnique(currentData.permanent.learnedCodeIds, ProgressionIds.CodeOmegaVaultSafe);
                changed |= addedCode;
                changed |= AddUnique(currentData.permanent.unlockedMilestoneIds, ProgressionIds.MilestoneOmegaSafeUnlocked);
                changed |= TryAdvanceCheckpoint(ProgressionIds.CheckpointOmegaSafeUnlocked);
                if (addedPuzzle)
                {
                    notification = new ProgressionDiscoveryNotification(DiscoveryNotificationKind.Knowledge, puzzleId);
                }
            }
            else if (addedPuzzle)
            {
                notification = new ProgressionDiscoveryNotification(DiscoveryNotificationKind.Knowledge, puzzleId);
            }

            return FinalizeMutation(changed, autoSave, notification);
        }

        public bool RecordBackroomsEntered(bool viaAzucenasManhole, bool autoSave = true)
        {
            EnsureInitialized();
            bool addedMain = AddUnique(currentData.permanent.unlockedMilestoneIds, ProgressionIds.MilestoneBackroomsEntered);
            string routeMilestone = viaAzucenasManhole
                ? ProgressionIds.MilestoneBackroomsEnteredViaAzucenas
                : ProgressionIds.MilestoneBackroomsEnteredViaVeil;
            bool addedRoute = AddUnique(currentData.permanent.unlockedMilestoneIds, routeMilestone);
            bool changed = addedMain || addedRoute;
            changed |= TryAdvanceCheckpoint(ProgressionIds.CheckpointBackroomsEntered);

            ProgressionDiscoveryNotification notification = null;
            if (addedMain)
            {
                notification = new ProgressionDiscoveryNotification(DiscoveryNotificationKind.Milestone, ProgressionIds.MilestoneBackroomsEntered);
            }
            else if (addedRoute)
            {
                notification = new ProgressionDiscoveryNotification(DiscoveryNotificationKind.Milestone, routeMilestone);
            }

            return FinalizeMutation(changed, autoSave, notification);
        }

        /// <summary>
        /// Records returning from BackroomsLevel1Scene to BorderCorridorScene.
        /// Explicitly never resets permanent discoveries, evolving states, or narrative checkpoints.
        /// </summary>
        public bool RecordReturnedFromBackroomsToCorridor(bool autoSave = true)
        {
            EnsureInitialized();
            bool added = AddUnique(currentData.permanent.unlockedMilestoneIds, ProgressionIds.MilestoneReturnedFromBackrooms);
            ProgressionDiscoveryNotification notification = added
                ? new ProgressionDiscoveryNotification(DiscoveryNotificationKind.Milestone, ProgressionIds.MilestoneReturnedFromBackrooms)
                : null;
            return FinalizeMutation(added, autoSave, notification);
        }

        /// <summary>
        /// Explicitly and idempotently records that the player learned the Building A South
        /// Secret Room access code from the three underground clues, independently of whether
        /// the keypad door has been unlocked yet.
        /// </summary>
        public bool RecordBuildingASouthCodeLearnedFromSewerClues(bool autoSave = true)
        {
            EnsureInitialized();
            bool addedCode = AddUnique(currentData.permanent.learnedCodeIds, ProgressionIds.CodeBuildingASouthFromSewerClues);
            if (!addedCode) return false;

            var notification = new ProgressionDiscoveryNotification(
                DiscoveryNotificationKind.Knowledge,
                ProgressionIds.CodeBuildingASouthFromSewerClues);
            return FinalizeMutation(true, autoSave, notification);
        }

        public bool RecordEvidenceInspected(string evidenceId, bool autoSave = true)
        {
            EnsureInitialized();
            string trimmed = ProgressionIds.CanonicalizeEvidenceId(evidenceId);
            if (string.IsNullOrEmpty(trimmed)) return false;

            bool addedEvidence = AddUnique(currentData.permanent.discoveredEvidenceIds, trimmed);
            bool changed = addedEvidence;
            bool addedOmegaCode = false;

            if (trimmed == ProgressionIds.ArtifactEvidenceBoardPdn00)
            {
                addedOmegaCode = AddUnique(currentData.permanent.learnedCodeIds, ProgressionIds.CodeOmegaVaultSafe);
                changed |= addedOmegaCode;
                changed |= AddUnique(currentData.permanent.unlockedMilestoneIds, ProgressionIds.MilestoneEvidenceBoardPdn00Discovered);
                changed |= TryAdvanceCheckpoint(ProgressionIds.CheckpointEvidenceBoardPdn00Inspected);
            }

            ProgressionDiscoveryNotification primaryNotification = null;
            if (addedOmegaCode)
            {
                primaryNotification = new ProgressionDiscoveryNotification(DiscoveryNotificationKind.Knowledge, ProgressionIds.CodeOmegaVaultSafe);
            }
            else if (addedEvidence)
            {
                primaryNotification = new ProgressionDiscoveryNotification(DiscoveryNotificationKind.Evidence, trimmed);
            }

            bool sewerSequenceCompletedNow =
                (trimmed == ProgressionIds.ClueSewerSectorC0 ||
                 trimmed == ProgressionIds.ClueCisternElNudo ||
                 trimmed == ProgressionIds.ClueAbasoloSiphon) &&
                HasDiscoveredAllThreeSewerClues() &&
                !HasLearnedCode(ProgressionIds.CodeBuildingASouthFromSewerClues);

            // If all three sewer clues are now discovered, defer the disk flush until the learned-code
            // entry is also recorded so both mutations persist atomically while emitting both deduplicated notifications.
            bool recordedPrimary = FinalizeMutation(changed, autoSave && !sewerSequenceCompletedNow, primaryNotification);
            bool recordedCode = false;
            if (sewerSequenceCompletedNow)
            {
                recordedCode = RecordBuildingASouthCodeLearnedFromSewerClues(autoSave);
            }

            return recordedPrimary || recordedCode;
        }

        /// <summary>
        /// Evaluates true only when ALL THREE canonical primary Hotel de las Palomas evidence clues
        /// (Newspaper QR + Riemann remains + Riemann badge) have been discovered.
        /// Derived purely from permanent evidence records with no redundant flag.
        /// </summary>
        public bool HasCompletedPrimaryHotelEvidence()
        {
            EnsureInitialized();
            var discovered = currentData.permanent.discoveredEvidenceIds;
            if (discovered == null || discovered.Count < 3) return false;

            bool hasNewspaperQr = false;
            bool hasRiemannRemains = false;
            bool hasRiemannBadge = false;
            for (int i = 0; i < discovered.Count; i++)
            {
                string canonical = ProgressionIds.CanonicalizeEvidenceId(discovered[i]);
                if (canonical == ProgressionIds.ClueRemanenciaHotelNewspaperQr05)
                {
                    hasNewspaperQr = true;
                }
                else if (canonical == ProgressionIds.ClueRemanenciaHotelRiemannRemains06)
                {
                    hasRiemannRemains = true;
                }
                else if (canonical == ProgressionIds.ClueRemanenciaHotelRiemannBadge07)
                {
                    hasRiemannBadge = true;
                }
                if (hasNewspaperQr && hasRiemannRemains && hasRiemannBadge)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Intermediate checkpoint helper: true when the initial two Hotel clues
        /// (Newspaper QR + Riemann remains) have been discovered, regardless of the badge.
        /// Distinct from the full three-evidence <see cref="HasCompletedPrimaryHotelEvidence"/> contract.
        /// </summary>
        public bool HasCompletedInitialTwoHotelClues()
        {
            EnsureInitialized();
            var discovered = currentData.permanent.discoveredEvidenceIds;
            if (discovered == null || discovered.Count < 2) return false;

            bool hasNewspaperQr = false;
            bool hasRiemannRemains = false;
            for (int i = 0; i < discovered.Count; i++)
            {
                string canonical = ProgressionIds.CanonicalizeEvidenceId(discovered[i]);
                if (canonical == ProgressionIds.ClueRemanenciaHotelNewspaperQr05)
                {
                    hasNewspaperQr = true;
                }
                else if (canonical == ProgressionIds.ClueRemanenciaHotelRiemannRemains06)
                {
                    hasRiemannRemains = true;
                }
                if (hasNewspaperQr && hasRiemannRemains)
                {
                    return true;
                }
            }
            return false;
        }

        // ---------------------------------------------------------------------
        // Remanencia 07.41 — Silent Newspaper Attention & Diegetic Laptop State
        // (Explicitly separate from permanent evidence discovery and journal toasts)
        // ---------------------------------------------------------------------

        public bool HasAttendedRemanenciaNewspaper()
        {
            return string.Equals(
                GetEvolvingFlag(ProgressionIds.FlagRemanenciaNewspaperAttended),
                "true",
                StringComparison.OrdinalIgnoreCase);
        }

        public bool RecordRemanenciaNewspaperAttended(bool autoSave = true)
        {
            if (HasAttendedRemanenciaNewspaper()) return false;
            return SetEvolvingFlag(ProgressionIds.FlagRemanenciaNewspaperAttended, "true", autoSave);
        }

        public bool HasRemanenciaLaptopActivated()
        {
            return string.Equals(
                GetEvolvingFlag(ProgressionIds.FlagRemanenciaLaptopActivated),
                "true",
                StringComparison.OrdinalIgnoreCase);
        }

        public bool RecordRemanenciaLaptopActivated(bool autoSave = true)
        {
            if (HasRemanenciaLaptopActivated()) return false;
            return SetEvolvingFlag(ProgressionIds.FlagRemanenciaLaptopActivated, "true", autoSave);
        }

        // ---------------------------------------------------------------------
        // Remanencia 07.42 — Deterministic Laptop Article Verification Progress
        // (Persists verified canonical fact IDs only; never raw chat text.)
        // ---------------------------------------------------------------------

        public bool HasStartedRemanenciaLaptopConversation()
        {
            return string.Equals(
                GetEvolvingFlag(ProgressionIds.FlagRemanenciaLaptopConversationStarted),
                "true",
                StringComparison.OrdinalIgnoreCase);
        }

        public bool RecordRemanenciaLaptopConversationStarted(bool autoSave = true)
        {
            if (HasStartedRemanenciaLaptopConversation()) return false;
            return SetEvolvingFlag(ProgressionIds.FlagRemanenciaLaptopConversationStarted, "true", autoSave);
        }

        public List<string> GetRemanenciaLaptopVerifiedFacts()
        {
            var result = new List<string>();
            string raw = GetEvolvingFlag(ProgressionIds.FlagRemanenciaLaptopVerifiedFacts);
            if (string.IsNullOrWhiteSpace(raw)) return result;

            var seen = new HashSet<string>(StringComparer.Ordinal);
            string[] parts = raw.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                string trimmed = parts[i].Trim();
                if (!string.IsNullOrEmpty(trimmed) && seen.Add(trimmed))
                {
                    result.Add(trimmed);
                }
            }
            return result;
        }

        public bool RecordRemanenciaLaptopVerifiedFacts(IEnumerable<string> factIds, bool autoSave = true)
        {
            if (factIds == null) return false;

            var merged = new HashSet<string>(GetRemanenciaLaptopVerifiedFacts(), StringComparer.Ordinal);
            bool addedAny = false;
            foreach (string rawId in factIds)
            {
                if (string.IsNullOrWhiteSpace(rawId)) continue;
                string trimmed = rawId.Trim();
                if (merged.Add(trimmed))
                {
                    addedAny = true;
                }
            }
            if (!addedAny) return false;

            var sorted = new List<string>(merged);
            sorted.Sort(StringComparer.Ordinal);
            return SetEvolvingFlag(ProgressionIds.FlagRemanenciaLaptopVerifiedFacts, string.Join(",", sorted), autoSave);
        }

        /// <summary>
        /// Evaluates whether stored verified facts satisfy the mandatory 07.42 threshold
        /// (F1 AND F3 AND F_DATE) and, if met, idempotently records clue:remanencia-hotel-newspaper-qr-05
        /// and unlocks the one-time 07.42B character memory fragment.
        /// </summary>
        public bool TryCompleteRemanenciaNewspaperEvidenceFromVerifiedFacts(bool autoSave = true)
        {
            List<string> verified = GetRemanenciaLaptopVerifiedFacts();
            bool hasF1 = false;
            bool hasF3 = false;
            bool hasFDate = false;
            for (int i = 0; i < verified.Count; i++)
            {
                if (verified[i] == "F1") hasF1 = true;
                else if (verified[i] == "F3") hasF3 = true;
                else if (verified[i] == "F_DATE") hasFDate = true;
            }

            if (!hasF1 || !hasF3 || !hasFDate) return false;
            bool recordedEvidence = RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelNewspaperQr05, autoSave: false);
            bool unlockedMemory = UnlockRemanenciaLaptopLegMemory(autoSave: false);
            if ((recordedEvidence || unlockedMemory) && autoSave)
            {
                SaveNow();
            }
            return recordedEvidence;
        }

        /// <summary>
        /// Completes the 07.44 OR progression gate from validated live semantic source-access verification:
        /// records <see cref="ProgressionIds.ClueRemanenciaHotelNewspaperQr05"/> and unlocks the one-time
        /// missing-leg reference memory without writing deterministic F1/F3/F_DATE facts, concept IDs, or quotes.
        /// Idempotent and combines the save mutation once.
        /// </summary>
        public bool TryCompleteRemanenciaNewspaperEvidenceFromSemanticSourceAccess(bool autoSave = true)
        {
            bool recordedEvidence = RecordEvidenceInspected(ProgressionIds.ClueRemanenciaHotelNewspaperQr05, autoSave: false);
            bool unlockedMemory = UnlockRemanenciaLaptopLegMemory(autoSave: false);
            if ((recordedEvidence || unlockedMemory) && autoSave)
            {
                SaveNow();
            }
            return recordedEvidence || unlockedMemory;
        }

        public bool HasUnlockedRemanenciaLaptopLegMemory()
        {
            return string.Equals(
                GetEvolvingFlag(ProgressionIds.FlagRemanenciaLaptopMemoryLegUnlocked),
                "true",
                StringComparison.OrdinalIgnoreCase);
        }

        public bool HasDisclosedRemanenciaLaptopLegMemory()
        {
            return string.Equals(
                GetEvolvingFlag(ProgressionIds.FlagRemanenciaLaptopMemoryLegDisclosed),
                "true",
                StringComparison.OrdinalIgnoreCase);
        }

        public bool HasPendingRemanenciaLaptopLegMemory()
        {
            return HasUnlockedRemanenciaLaptopLegMemory() && !HasDisclosedRemanenciaLaptopLegMemory();
        }

        /// <summary>
        /// Unlocks the 07.42B reported-missing-leg memory fragment idempotently, strictly gated
        /// on completed article verification (ClueRemanenciaHotelNewspaperQr05 or F1 + F3 + F_DATE).
        /// </summary>
        public bool UnlockRemanenciaLaptopLegMemory(bool autoSave = true)
        {
            if (HasUnlockedRemanenciaLaptopLegMemory()) return false;

            bool thresholdEligible = HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelNewspaperQr05);
            if (!thresholdEligible)
            {
                List<string> verified = GetRemanenciaLaptopVerifiedFacts();
                thresholdEligible =
                    verified.Contains("F1") &&
                    verified.Contains("F3") &&
                    verified.Contains("F_DATE");
            }
            if (!thresholdEligible) return false;

            return SetEvolvingFlag(ProgressionIds.FlagRemanenciaLaptopMemoryLegUnlocked, "true", autoSave);
        }

        public bool MarkRemanenciaLaptopLegMemoryDisclosed(bool autoSave = true)
        {
            if (!HasUnlockedRemanenciaLaptopLegMemory() || HasDisclosedRemanenciaLaptopLegMemory()) return false;
            return SetEvolvingFlag(ProgressionIds.FlagRemanenciaLaptopMemoryLegDisclosed, "true", autoSave);
        }

        public bool HasRemanenciaLaptopBatteryDepleted()
        {
            return string.Equals(
                GetEvolvingFlag(ProgressionIds.FlagRemanenciaLaptopBatteryDepleted),
                "true",
                StringComparison.OrdinalIgnoreCase);
        }

        public bool RecordRemanenciaLaptopBatteryDepleted(bool autoSave = true)
        {
            if (HasRemanenciaLaptopBatteryDepleted()) return false;
            return SetEvolvingFlag(ProgressionIds.FlagRemanenciaLaptopBatteryDepleted, "true", autoSave);
        }

        public bool HasReadRemanenciaRiemannBadgeAfterCamila()
        {
            return string.Equals(
                GetEvolvingFlag(ProgressionIds.FlagRemanenciaRiemannBadgeReadAfterCamila),
                "true",
                StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Marks the start of a new Hotel visit, resetting transient per-visit attraction state
        /// (surveillance-room arrival / ringing suppression) WITHOUT modifying permanent badge
        /// evidence, Camila disclosure, or any legacy persisted flag.
        /// Must be called before BackroomsLevel1Scene is additively loaded.
        /// </summary>
        public void BeginRemanenciaVisit()
        {
            hasReachedSurveillanceRoomThisVisit = false;
        }

        public bool HasReachedRemanenciaSurveillanceRoom()
        {
            return hasReachedSurveillanceRoomThisVisit;
        }

        /// <summary>
        /// Marks the current Hotel visit as having physically entered the Housekeeping Surveillance Room,
        /// silencing the continuous desk telephone ring for the remainder of this visit only.
        /// </summary>
        public bool TryMarkRemanenciaSurveillanceRoomReached(bool autoSave = true)
        {
            hasReachedSurveillanceRoomThisVisit = true;
            return true;
        }

        public bool HasRemanenciaCam03LadderFallen()
        {
            return string.Equals(
                GetEvolvingFlag(ProgressionIds.FlagRemanenciaCam03LadderFallen),
                "true",
                StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Transactionally persists that the one-time CAM 03 live ladder-fall event has occurred
        /// and was witnessed by the player. Idempotent once committed; rolls back cleanly on save failure.
        /// </summary>
        public bool RecordRemanenciaCam03LadderFallen(bool autoSave = true)
        {
            if (HasRemanenciaCam03LadderFallen()) return true;
            return TryCommitFlagsTransactionally(
                autoSave,
                (ProgressionIds.FlagRemanenciaCam03LadderFallen, "true"));
        }

        /// <summary>
        /// Records the first valid Riemann badge reading after Camila's missing-leg disclosure (07.53D / 07.53D.1).
        /// Requires HasDisclosedRemanenciaLaptopLegMemory(). Records ClueRemanenciaHotelRiemannBadge07
        /// idempotently and sets FlagRemanenciaRiemannBadgeReadAfterCamila exactly once in a single save.
        /// Transactional: if autoSave is enabled and durable persistence fails, rolls back only the newly
        /// added badge evidence and flag and returns false without emitting the one-time cue.
        /// </summary>
        public bool RecordRemanenciaRiemannBadgeReadAfterCamila(bool autoSave = true)
        {
            if (!HasDisclosedRemanenciaLaptopLegMemory()) return false;
            if (HasReadRemanenciaRiemannBadgeAfterCamila()) return false;

            EnsureInitialized();
            bool hadBadge = HasDiscoveredEvidence(ProgressionIds.ClueRemanenciaHotelRiemannBadge07);
            NarrativeStateEntry prevFlagEntry = null;
            var flags = currentData.evolving.flags;
            for (int i = 0; i < flags.Count; i++)
            {
                if (flags[i].key == ProgressionIds.FlagRemanenciaRiemannBadgeReadAfterCamila)
                {
                    prevFlagEntry = new NarrativeStateEntry
                    {
                        key = flags[i].key,
                        value = flags[i].value,
                        updatedAtUtc = flags[i].updatedAtUtc
                    };
                    break;
                }
            }
            bool prevHasUnsavedChanges = hasUnsavedChanges;

            if (!hadBadge)
            {
                currentData.permanent.discoveredEvidenceIds.Add(ProgressionIds.ClueRemanenciaHotelRiemannBadge07);
            }
            SetEvolvingFlagInternal(ProgressionIds.FlagRemanenciaRiemannBadgeReadAfterCamila, "true");
            hasUnsavedChanges = true;

            if (autoSave)
            {
                ProgressionSaveResult saveResult = SaveNow();
                if (!saveResult.Success)
                {
                    if (!hadBadge)
                    {
                        currentData.permanent.discoveredEvidenceIds.Remove(ProgressionIds.ClueRemanenciaHotelRiemannBadge07);
                    }
                    if (prevFlagEntry == null)
                    {
                        currentData.evolving.flags.RemoveAll(f => f.key == ProgressionIds.FlagRemanenciaRiemannBadgeReadAfterCamila);
                    }
                    else
                    {
                        // Re-read current list reference because SaveNow() -> Normalize() replaces currentData.evolving.flags.
                        var currentFlags = currentData.evolving.flags;
                        bool restored = false;
                        for (int i = 0; i < currentFlags.Count; i++)
                        {
                            if (currentFlags[i].key == ProgressionIds.FlagRemanenciaRiemannBadgeReadAfterCamila)
                            {
                                currentFlags[i].value = prevFlagEntry.value;
                                currentFlags[i].updatedAtUtc = prevFlagEntry.updatedAtUtc;
                                restored = true;
                                break;
                            }
                        }
                        if (!restored)
                        {
                            currentFlags.Add(prevFlagEntry);
                        }
                    }
                    hasUnsavedChanges = prevHasUnsavedChanges;
                    return false;
                }
            }

            OnProgressionChanged?.Invoke(currentData);
            return true;
        }

        private void SetEvolvingFlagInternal(string key, string value)
        {
            string nowIso = ProgressionSaveData.FormatUtc(utcNowProvider());
            var flags = currentData.evolving.flags;
            for (int i = 0; i < flags.Count; i++)
            {
                if (flags[i].key == key)
                {
                    flags[i].value = value;
                    flags[i].updatedAtUtc = nowIso;
                    return;
                }
            }
            flags.Add(new NarrativeStateEntry { key = key, value = value, updatedAtUtc = nowIso });
        }

        // ------------------------------------------------------------------
        // 07.54 Full Hotel Phone Call & Monitor Retention (Transactional)
        // ------------------------------------------------------------------

        public string GetRemanenciaHotelCallState()
        {
            string raw = GetEvolvingFlag(ProgressionIds.FlagRemanenciaHotelCallState);
            return string.IsNullOrWhiteSpace(raw) ? ProgressionIds.HotelCallStateNotStarted : raw.Trim();
        }

        public string GetRemanenciaHotelCallConversationId()
        {
            return GetEvolvingFlag(ProgressionIds.FlagRemanenciaHotelCallConversationId);
        }

        public string GetRemanenciaHotelCallLastTurnId()
        {
            return GetEvolvingFlag(ProgressionIds.FlagRemanenciaHotelCallLastTurnId);
        }

        public bool HasRemanenciaHotelMonitorRetentionCommitted()
        {
            return string.Equals(
                GetEvolvingFlag(ProgressionIds.FlagRemanenciaHotelMonitorRetentionCommitted),
                "true",
                StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Transactionally starts the 07.54 full Hotel call once all three primary evidence IDs exist.
        /// Emits OnProgressionChanged and sets <paramref name="newlyTransitioned"/> to true ONLY after
        /// SaveNow() succeeds durably. Safe and idempotent across retries and reloads.
        /// </summary>
        public bool TryStartRemanenciaHotelFullCall(out bool newlyTransitioned, bool autoSave = true)
        {
            newlyTransitioned = false;
            if (!HasCompletedPrimaryHotelEvidence()) return false;

            string currentState = GetRemanenciaHotelCallState();
            if (!string.Equals(currentState, ProgressionIds.HotelCallStateNotStarted, StringComparison.Ordinal))
            {
                return true;
            }

            string convId = GetRemanenciaHotelCallConversationId();
            if (string.IsNullOrWhiteSpace(convId))
            {
                convId = "hotel-" + Guid.NewGuid().ToString("N");
            }

            bool ok = TryCommitFlagsTransactionally(
                autoSave,
                (ProgressionIds.FlagRemanenciaHotelCallState, ProgressionIds.HotelCallStateCallPending),
                (ProgressionIds.FlagRemanenciaHotelCallConversationId, convId));
            if (ok)
            {
                newlyTransitioned = true;
            }
            return ok;
        }

        public bool TryMarkRemanenciaHotelCallAnswered(bool autoSave = true)
        {
            string currentState = GetRemanenciaHotelCallState();
            if (string.Equals(currentState, ProgressionIds.HotelCallStateCallAnswered, StringComparison.Ordinal))
            {
                return true;
            }
            if (!string.Equals(currentState, ProgressionIds.HotelCallStateCallPending, StringComparison.Ordinal))
            {
                return false;
            }
            return TryCommitFlagsTransactionally(
                autoSave,
                (ProgressionIds.FlagRemanenciaHotelCallState, ProgressionIds.HotelCallStateCallAnswered));
        }

        public bool TryRecordRemanenciaHotelAcceptedTurn(string conversationId, string turnId, bool autoSave = true)
        {
            if (string.IsNullOrWhiteSpace(conversationId) || string.IsNullOrWhiteSpace(turnId)) return false;
            string currentState = GetRemanenciaHotelCallState();
            if (!string.Equals(currentState, ProgressionIds.HotelCallStateCallAnswered, StringComparison.Ordinal))
            {
                return false;
            }
            return TryCommitFlagsTransactionally(
                autoSave,
                (ProgressionIds.FlagRemanenciaHotelCallConversationId, conversationId.Trim()),
                (ProgressionIds.FlagRemanenciaHotelCallLastTurnId, turnId.Trim()));
        }

        public bool TryRecordRemanenciaHotelRetain(string conversationId, string turnId, bool autoSave = true)
        {
            if (string.IsNullOrWhiteSpace(conversationId) || string.IsNullOrWhiteSpace(turnId)) return false;
            string currentState = GetRemanenciaHotelCallState();
            if (!string.Equals(currentState, ProgressionIds.HotelCallStateCallAnswered, StringComparison.Ordinal))
            {
                return false;
            }
            return TryCommitFlagsTransactionally(
                autoSave,
                (ProgressionIds.FlagRemanenciaHotelCallState, ProgressionIds.HotelCallStateRetentionSequence),
                (ProgressionIds.FlagRemanenciaHotelCallOutcome, "RETAIN"),
                (ProgressionIds.FlagRemanenciaHotelCallConversationId, conversationId.Trim()),
                (ProgressionIds.FlagRemanenciaHotelCallLastTurnId, turnId.Trim()));
        }

        public bool TryCommitRemanenciaHotelHeldAtMonitor(bool autoSave = true)
        {
            string currentState = GetRemanenciaHotelCallState();
            if (string.Equals(currentState, ProgressionIds.HotelCallStateHeldAtMonitor, StringComparison.Ordinal) &&
                HasRemanenciaHotelMonitorRetentionCommitted())
            {
                return true;
            }
            if (!string.Equals(currentState, ProgressionIds.HotelCallStateRetentionSequence, StringComparison.Ordinal))
            {
                return false;
            }
            return TryCommitFlagsTransactionally(
                autoSave,
                (ProgressionIds.FlagRemanenciaHotelCallState, ProgressionIds.HotelCallStateHeldAtMonitor),
                (ProgressionIds.FlagRemanenciaHotelMonitorRetentionCommitted, "true"));
        }

        // ------------------------------------------------------------------
        // 07.55 Post-Retention Departure Decision & Single-Use Origin Permit
        // ------------------------------------------------------------------

        public string GetRemanenciaHotelDepartureConversationId()
        {
            return GetEvolvingFlag(ProgressionIds.FlagRemanenciaHotelDepartureConversationId);
        }

        public string GetRemanenciaHotelExitPermitId()
        {
            return GetEvolvingFlag(ProgressionIds.FlagRemanenciaHotelExitPermitId);
        }

        public string GetRemanenciaHotelExitDestination()
        {
            return GetEvolvingFlag(ProgressionIds.FlagRemanenciaHotelExitDestination);
        }

        public bool IsRemanenciaHotelExitPermitConsumed()
        {
            return string.Equals(
                GetEvolvingFlag(ProgressionIds.FlagRemanenciaHotelExitPermitConsumed),
                "true",
                StringComparison.OrdinalIgnoreCase);
        }

        public bool HasValidUnconsumedOriginExitPermit()
        {
            if (!HasCompletedPrimaryHotelEvidence()) return false;
            if (!string.Equals(GetRemanenciaHotelCallState(), ProgressionIds.HotelCallStateExitReady, StringComparison.Ordinal)) return false;
            if (string.IsNullOrWhiteSpace(GetRemanenciaHotelExitPermitId())) return false;
            if (!string.Equals(GetRemanenciaHotelExitDestination(), ProgressionIds.HotelDestinationOrigin, StringComparison.Ordinal)) return false;
            return !IsRemanenciaHotelExitPermitConsumed();
        }

        public bool TryBeginRemanenciaHotelDepartureRequest(out string departureConversationId, bool autoSave = true)
        {
            departureConversationId = GetRemanenciaHotelDepartureConversationId();
            if (!HasCompletedPrimaryHotelEvidence()) return false;

            string currentState = GetRemanenciaHotelCallState();
            if (string.Equals(currentState, ProgressionIds.HotelCallStateDepartureReady, StringComparison.Ordinal))
            {
                if (string.IsNullOrWhiteSpace(departureConversationId))
                {
                    departureConversationId = "hotel-dep-" + Guid.NewGuid().ToString("N");
                    return TryCommitFlagsTransactionally(
                        autoSave,
                        (ProgressionIds.FlagRemanenciaHotelDepartureConversationId, departureConversationId));
                }
                return true;
            }
            if (!string.Equals(currentState, ProgressionIds.HotelCallStateHeldAtMonitor, StringComparison.Ordinal))
            {
                return false;
            }

            // Always use a distinct conversation ID from the initial 07.54 retention call.
            string initialConvId = GetRemanenciaHotelCallConversationId();
            if (string.IsNullOrWhiteSpace(departureConversationId) ||
                string.Equals(departureConversationId, initialConvId, StringComparison.Ordinal))
            {
                departureConversationId = "hotel-dep-" + Guid.NewGuid().ToString("N");
            }

            return TryCommitFlagsTransactionally(
                autoSave,
                (ProgressionIds.FlagRemanenciaHotelCallState, ProgressionIds.HotelCallStateDepartureReady),
                (ProgressionIds.FlagRemanenciaHotelDepartureConversationId, departureConversationId));
        }

        public bool TryRecordRemanenciaHotelDepartureAcceptedTurn(string conversationId, string turnId, bool autoSave = true)
        {
            if (string.IsNullOrWhiteSpace(conversationId) || string.IsNullOrWhiteSpace(turnId)) return false;
            if (!string.Equals(GetRemanenciaHotelCallState(), ProgressionIds.HotelCallStateDepartureReady, StringComparison.Ordinal)) return false;
            return TryCommitFlagsTransactionally(
                autoSave,
                (ProgressionIds.FlagRemanenciaHotelDepartureConversationId, conversationId.Trim()),
                (ProgressionIds.FlagRemanenciaHotelDepartureLastTurnId, turnId.Trim()));
        }

        public bool TryRecordRemanenciaHotelDepartureRetain(string conversationId, string turnId, bool autoSave = true)
        {
            if (string.IsNullOrWhiteSpace(conversationId) || string.IsNullOrWhiteSpace(turnId)) return false;
            if (!string.Equals(GetRemanenciaHotelCallState(), ProgressionIds.HotelCallStateDepartureReady, StringComparison.Ordinal)) return false;
            // Returns to HELD_AT_MONITOR without replaying the one-shot 07.54 monitor retention sequence.
            return TryCommitFlagsTransactionally(
                autoSave,
                (ProgressionIds.FlagRemanenciaHotelCallState, ProgressionIds.HotelCallStateHeldAtMonitor),
                (ProgressionIds.FlagRemanenciaHotelCallOutcome, "RETAIN"),
                (ProgressionIds.FlagRemanenciaHotelDepartureConversationId, conversationId.Trim()),
                (ProgressionIds.FlagRemanenciaHotelDepartureLastTurnId, turnId.Trim()));
        }

        public bool TryIssueRemanenciaOriginExitPermit(
            string conversationId,
            string turnId,
            out string permitId,
            bool autoSave = true)
        {
            permitId = null;
            if (string.IsNullOrWhiteSpace(conversationId) || string.IsNullOrWhiteSpace(turnId)) return false;
            if (!HasCompletedPrimaryHotelEvidence()) return false;
            if (!string.Equals(GetRemanenciaHotelCallState(), ProgressionIds.HotelCallStateDepartureReady, StringComparison.Ordinal)) return false;

            string newPermitId = "permit-origin-" + Guid.NewGuid().ToString("N");
            bool ok = TryCommitFlagsTransactionally(
                autoSave,
                (ProgressionIds.FlagRemanenciaHotelCallState, ProgressionIds.HotelCallStateExitReady),
                (ProgressionIds.FlagRemanenciaHotelCallOutcome, "GRANT_ORIGIN"),
                (ProgressionIds.FlagRemanenciaHotelExitPermitId, newPermitId),
                (ProgressionIds.FlagRemanenciaHotelExitDestination, ProgressionIds.HotelDestinationOrigin),
                (ProgressionIds.FlagRemanenciaHotelExitPermitConsumed, "false"),
                (ProgressionIds.FlagRemanenciaHotelExitPermitConversationId, conversationId.Trim()),
                (ProgressionIds.FlagRemanenciaHotelExitPermitTurnId, turnId.Trim()),
                (ProgressionIds.FlagRemanenciaHotelDepartureLastTurnId, turnId.Trim()));
            if (ok)
            {
                permitId = newPermitId;
            }
            return ok;
        }

        public bool TryConsumeRemanenciaOriginExitPermit(out string consumedPermitId, bool autoSave = true)
        {
            consumedPermitId = null;
            if (!HasValidUnconsumedOriginExitPermit()) return false;

            string permitId = GetRemanenciaHotelExitPermitId();
            bool ok = TryCommitFlagsTransactionally(
                autoSave,
                (ProgressionIds.FlagRemanenciaHotelCallState, ProgressionIds.HotelCallStateTransitioning),
                (ProgressionIds.FlagRemanenciaHotelExitPermitConsumed, "true"));
            if (ok)
            {
                consumedPermitId = permitId;
            }
            return ok;
        }

        public bool TryCompleteRemanenciaOriginReturn(bool autoSave = true)
        {
            string currentState = GetRemanenciaHotelCallState();
            if (string.Equals(currentState, ProgressionIds.HotelCallStateCompleted, StringComparison.Ordinal)) return true;
            if (!string.Equals(currentState, ProgressionIds.HotelCallStateTransitioning, StringComparison.Ordinal)) return false;
            return TryCommitFlagsTransactionally(
                autoSave,
                (ProgressionIds.FlagRemanenciaHotelCallState, ProgressionIds.HotelCallStateCompleted));
        }

        private bool TryCommitFlagsTransactionally(bool autoSave, params (string key, string value)[] updates)
        {
            if (updates == null || updates.Length == 0) return false;
            EnsureInitialized();

            var prevEntries = new Dictionary<string, NarrativeStateEntry>(StringComparer.Ordinal);
            var existingFlags = currentData.evolving.flags;
            for (int u = 0; u < updates.Length; u++)
            {
                string key = updates[u].key;
                NarrativeStateEntry snapshot = null;
                for (int i = 0; i < existingFlags.Count; i++)
                {
                    if (existingFlags[i].key == key)
                    {
                        snapshot = new NarrativeStateEntry
                        {
                            key = existingFlags[i].key,
                            value = existingFlags[i].value,
                            updatedAtUtc = existingFlags[i].updatedAtUtc
                        };
                        break;
                    }
                }
                prevEntries[key] = snapshot;
            }
            bool prevHasUnsavedChanges = hasUnsavedChanges;
            string prevUpdatedAtUtc = currentData.updatedAtUtc;
            int prevSaveSequence = currentData.saveSequence;

            for (int u = 0; u < updates.Length; u++)
            {
                SetEvolvingFlagInternal(updates[u].key, updates[u].value);
            }
            hasUnsavedChanges = true;

            if (autoSave)
            {
                ProgressionSaveResult saveResult = SaveNow();
                if (!saveResult.Success)
                {
                    // Re-read current list reference because SaveNow() -> Normalize() replaces evolving.flags.
                    var currentFlags = currentData.evolving.flags;
                    foreach (var kv in prevEntries)
                    {
                        if (kv.Value == null)
                        {
                            currentFlags.RemoveAll(f => f.key == kv.Key);
                        }
                        else
                        {
                            bool restored = false;
                            for (int i = 0; i < currentFlags.Count; i++)
                            {
                                if (currentFlags[i].key == kv.Key)
                                {
                                    currentFlags[i].value = kv.Value.value;
                                    currentFlags[i].updatedAtUtc = kv.Value.updatedAtUtc;
                                    restored = true;
                                    break;
                                }
                            }
                            if (!restored)
                            {
                                currentFlags.Add(kv.Value);
                            }
                        }
                    }
                    currentData.updatedAtUtc = prevUpdatedAtUtc;
                    currentData.saveSequence = prevSaveSequence;
                    hasUnsavedChanges = prevHasUnsavedChanges;
                    return false;
                }
            }

            OnProgressionChanged?.Invoke(currentData);
            return true;
        }

        public bool RecordOjoDelUmbralAcquired(bool autoSave = true)
        {
            EnsureInitialized();
            bool addedArtifact = AddUnique(currentData.permanent.acquiredArtifactIds, ProgressionIds.ArtifactOjoDelUmbral);
            bool changed = addedArtifact;
            changed |= AddUnique(currentData.permanent.unlockedMilestoneIds, ProgressionIds.MilestoneOjoDelUmbralAcquired);

            // Idempotent placement transition: only transition None -> Carried so calling this
            // again while already socketed in El Umbral de Lasser never regresses portal state.
            if (currentData.evolving.ojoDelUmbralPlacement == ProgressionIds.PlacementNone)
            {
                currentData.evolving.ojoDelUmbralPlacement = ProgressionIds.PlacementCarried;
                changed = true;
            }

            changed |= TryAdvanceCheckpoint(ProgressionIds.CheckpointOjoDelUmbralAcquired);
            ProgressionDiscoveryNotification notification = addedArtifact
                ? new ProgressionDiscoveryNotification(DiscoveryNotificationKind.Artifact, ProgressionIds.ArtifactOjoDelUmbral)
                : null;
            return FinalizeMutation(changed, autoSave, notification);
        }

        public bool RecordLasserPortalState(bool isPortalActivated, bool autoSave = true)
        {
            EnsureInitialized();
            bool changed = false;
            ProgressionDiscoveryNotification notification = null;

            // Interacting with the portal socket always implies the player acquired El Ojo del Umbral
            changed |= AddUnique(currentData.permanent.acquiredArtifactIds, ProgressionIds.ArtifactOjoDelUmbral);
            changed |= AddUnique(currentData.permanent.unlockedMilestoneIds, ProgressionIds.MilestoneOjoDelUmbralAcquired);

            if (isPortalActivated)
            {
                bool addedPuzzle = AddUnique(currentData.permanent.solvedPuzzleIds, ProgressionIds.PuzzleLasserPortalActivation);
                bool addedMilestone = AddUnique(currentData.permanent.unlockedMilestoneIds, ProgressionIds.MilestoneLasserPortalActivated);
                changed |= addedPuzzle || addedMilestone;
                changed |= TryAdvanceCheckpoint(ProgressionIds.CheckpointLasserPortalActivated);

                if (addedMilestone || addedPuzzle)
                {
                    notification = new ProgressionDiscoveryNotification(DiscoveryNotificationKind.Milestone, ProgressionIds.MilestoneLasserPortalActivated);
                }

                if (currentData.evolving.ojoDelUmbralPlacement != ProgressionIds.PlacementSocketedLasserPortal)
                {
                    currentData.evolving.ojoDelUmbralPlacement = ProgressionIds.PlacementSocketedLasserPortal;
                    changed = true;
                }
                if (!currentData.evolving.lasserPortalCurrentlyActive)
                {
                    currentData.evolving.lasserPortalCurrentlyActive = true;
                    changed = true;
                }
            }
            else
            {
                // Removing the astrolabe updates evolving state without erasing permanent discovery/activation milestone
                if (currentData.evolving.ojoDelUmbralPlacement != ProgressionIds.PlacementCarried)
                {
                    currentData.evolving.ojoDelUmbralPlacement = ProgressionIds.PlacementCarried;
                    changed = true;
                }
                if (currentData.evolving.lasserPortalCurrentlyActive)
                {
                    currentData.evolving.lasserPortalCurrentlyActive = false;
                    changed = true;
                }
            }

            return FinalizeMutation(changed, autoSave, notification);
        }

        public bool SetEvolvingFlag(string key, string value, bool autoSave = true)
        {
            EnsureInitialized();
            if (string.IsNullOrWhiteSpace(key)) return false;

            string trimmedKey = key.Trim();
            string safeVal = value ?? string.Empty;
            string nowIso = ProgressionSaveData.FormatUtc(utcNowProvider());

            List<NarrativeStateEntry> flags = currentData.evolving.flags;
            for (int i = 0; i < flags.Count; i++)
            {
                if (string.Equals(flags[i].key, trimmedKey, StringComparison.Ordinal))
                {
                    if (string.Equals(flags[i].value, safeVal, StringComparison.Ordinal))
                    {
                        return false;
                    }
                    flags[i].value = safeVal;
                    flags[i].updatedAtUtc = nowIso;
                    return FinalizeMutation(true, autoSave);
                }
            }

            flags.Add(new NarrativeStateEntry
            {
                key = trimmedKey,
                value = safeVal,
                updatedAtUtc = nowIso
            });
            return FinalizeMutation(true, autoSave);
        }

        public bool SetTemporalEntry(string id, string state, DateTime? expiresAtUtc = null, bool autoSave = true)
        {
            EnsureInitialized();
            if (string.IsNullOrWhiteSpace(id)) return false;

            string trimmedId = id.Trim();
            string safeState = state ?? string.Empty;
            string nowIso = ProgressionSaveData.FormatUtc(utcNowProvider());
            string expiresIso = expiresAtUtc.HasValue ? ProgressionSaveData.FormatUtc(expiresAtUtc.Value) : string.Empty;

            List<TemporalProgressionEntry> list = currentData.temporal.entries;
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].id, trimmedId, StringComparison.Ordinal))
                {
                    list[i].state = safeState;
                    list[i].recordedAtUtc = nowIso;
                    list[i].expiresAtUtc = expiresIso;
                    return FinalizeMutation(true, autoSave);
                }
            }

            list.Add(new TemporalProgressionEntry
            {
                id = trimmedId,
                state = safeState,
                recordedAtUtc = nowIso,
                expiresAtUtc = expiresIso
            });
            return FinalizeMutation(true, autoSave);
        }

        /// <summary>
        /// Removes expired temporal entries without touching permanent or evolving progression.
        /// Never resets progression simply because a calendar day changes.
        /// </summary>
        public int PruneExpiredTemporalEntries(bool autoSave = false)
        {
            EnsureInitialized();
            DateTime now = utcNowProvider();
            List<TemporalProgressionEntry> list = currentData.temporal.entries;
            int removed = 0;

            for (int i = list.Count - 1; i >= 0; i--)
            {
                TemporalProgressionEntry entry = list[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.expiresAtUtc)) continue;

                if (DateTime.TryParse(
                    entry.expiresAtUtc,
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal,
                    out DateTime expiryUtc))
                {
                    if (now >= expiryUtc)
                    {
                        list.RemoveAt(i);
                        removed++;
                    }
                }
            }

            if (removed > 0)
            {
                FinalizeMutation(true, autoSave);
            }
            return removed;
        }

        /// <summary>
        /// Explicitly clears temporal entries without affecting permanent or evolving progression.
        /// </summary>
        public int ClearTemporalEntries(bool autoSave = true)
        {
            EnsureInitialized();
            int count = currentData.temporal.entries.Count;
            if (count == 0) return 0;

            currentData.temporal.entries.Clear();
            FinalizeMutation(true, autoSave);
            return count;
        }

        public string GetLocalizedCheckpointLabel(bool isEs)
        {
            switch (LatestCheckpointId)
            {
                case ProgressionIds.CheckpointLasserPortalActivated:
                    return isEs ? "El Umbral de Lasser activado" : "The Threshold of Lasser Activated";
                case ProgressionIds.CheckpointOjoDelUmbralAcquired:
                    return isEs ? "El Ojo del Umbral obtenido" : "The Eye of the Threshold Acquired";
                case ProgressionIds.CheckpointOmegaSafeUnlocked:
                    return isEs ? "Caja Fuerte Nivel Ω abierta" : "Level-Ω Vault Safe Unlocked";
                case ProgressionIds.CheckpointEvidenceBoardPdn00Inspected:
                    return isEs ? "Muro de Evidencias PDN-00 inspeccionado" : "Evidence Board PDN-00 Inspected";
                case ProgressionIds.CheckpointBackroomsEntered:
                    return isEs ? "Remanencia — Nivel 0" : "Remanencia — Level 0";
                case ProgressionIds.CheckpointSecretDoorUnlocked:
                    return isEs ? "Puerta secreta desbloqueada" : "Secret Door Unlocked";
                case ProgressionIds.CheckpointUndergroundEntered:
                    return isEs ? "Red subterránea explorada" : "Underground Network Reached";
                default:
                    return isEs ? "Inicio en Av. Benito Juárez" : "Arrival on Av. Benito Juárez";
            }
        }

        private bool TryAdvanceCheckpoint(string candidateCheckpointId)
        {
            if (string.IsNullOrWhiteSpace(candidateCheckpointId)) return false;

            int currentRank = ProgressionIds.GetCheckpointRank(currentData.latestCheckpointId);
            int candidateRank = ProgressionIds.GetCheckpointRank(candidateCheckpointId);

            // Advance if higher rank or unrecognized future checkpoint ID; never regress known checkpoints
            if (candidateRank < 0 || candidateRank > currentRank)
            {
                currentData.latestCheckpointId = candidateCheckpointId;
                currentData.latestCheckpointAtUtc = ProgressionSaveData.FormatUtc(utcNowProvider());
                return true;
            }
            return false;
        }

        private bool FinalizeMutation(bool changed, bool autoSave, ProgressionDiscoveryNotification notification = null)
        {
            if (!changed) return false;
            hasUnsavedChanges = true;
            if (autoSave)
            {
                SaveNow();
            }
            OnProgressionChanged?.Invoke(currentData);
            if (notification != null)
            {
                OnNewDiscoveryRecorded?.Invoke(notification);
            }
            return true;
        }

        private static bool ContainsId(List<string> list, string id)
        {
            if (list == null || string.IsNullOrWhiteSpace(id)) return false;
            string trimmed = id.Trim();
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i], trimmed, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        private static bool AddUnique(List<string> list, string id)
        {
            if (list == null || string.IsNullOrWhiteSpace(id)) return false;
            string trimmed = id.Trim();
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i], trimmed, StringComparison.Ordinal)) return false;
            }
            list.Add(trimmed);
            return true;
        }
    }
}

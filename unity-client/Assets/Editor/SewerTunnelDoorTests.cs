using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using MyVirtualCommunity.Client.Progression;
using MyVirtualCommunity.Client.World;

namespace MyVirtualCommunity.Editor.Tests
{
    /// <summary>
    /// Sewer Tunnel steel door (Phase 2) — logic tests WITHOUT opening
    /// BorderCorridorScene (34.8 MB). The door controller is exercised on a
    /// throwaway GameObject with an isolated temp-directory progression
    /// service injected via SetProgressionServiceForTesting (same pattern as
    /// the outflow gate).
    ///
    /// Coverage:
    ///   1. Locked without the key: ToggleDoor never opens the door.
    ///   2. With the key (RecordTunnelKeyAcquired): ToggleDoor opens and closes.
    ///   3. Prompt text: mentions the key when locked, offers to open with key.
    ///   4. Builder position constants match the verified sewer design
    ///      (door centre X ~21, wall face Z = 29.70 = 28.00 + 1.70).
    ///   5. The HasTunnelKey flag round-trips through the progression service.
    ///
    /// NOT covered here (verified by running the migrate on Lorenzo's
    /// machine): the door placed in BorderCorridorScene under
    /// Tunnel_Gardenias_East, the entry trigger volume, and
    /// EndGrate_Gardenias_East staying intact.
    /// </summary>
    public class SewerTunnelDoorTests
    {
        private GameObject doorGo;
        private SewerTunnelDoorController door;
        private PlayerProgressionService service;
        private string tempSaveDir;

        [SetUp]
        public void SetUp()
        {
            tempSaveDir = Path.Combine(Path.GetTempPath(), "SewerTunnelDoorTests_" + Guid.NewGuid().ToString("N"));
            service = new PlayerProgressionService(new LocalProgressionStorage(tempSaveDir));

            doorGo = new GameObject("SewerTunnel_Door_Test");
            door = doorGo.AddComponent<SewerTunnelDoorController>();
            door.SetProgressionServiceForTesting(service);
        }

        [TearDown]
        public void TearDown()
        {
            if (doorGo != null) UnityEngine.Object.DestroyImmediate(doorGo);
            doorGo = null;
            door = null;
            service = null;
            try
            {
                if (!string.IsNullOrEmpty(tempSaveDir) && Directory.Exists(tempSaveDir))
                {
                    Directory.Delete(tempSaveDir, true);
                }
            }
            catch (IOException) { /* temp-dir cleanup is best effort */ }
        }

        [Test]
        public void SewerTunnelDoor_StaysLockedWithoutKey()
        {
            Assert.IsFalse(service.HasTunnelKey, "Fresh service must not hold the tunnel key.");
            Assert.IsFalse(door.IsOpen, "Door must start closed.");
            Assert.IsTrue(door.IsLocked, "Door must be locked without the key.");

            door.ToggleDoor();

            Assert.IsFalse(door.IsOpen, "ToggleDoor without the key must NOT open the door.");
            Assert.IsFalse(service.IsSewerTunnelDoorOpened, "Locked toggle must not persist an open state.");
        }

        [Test]
        public void SewerTunnelDoor_OpensAndClosesWithKey()
        {
            Assert.IsTrue(service.RecordTunnelKeyAcquired(autoSave: false), "Recording the key must change state.");
            Assert.IsFalse(door.IsLocked, "Door must be unlocked once the key is held.");

            door.ToggleDoor();
            Assert.IsTrue(door.IsOpen, "ToggleDoor with the key must open the door.");
            Assert.IsTrue(service.IsSewerTunnelDoorOpened, "Open state must persist in progression.");

            door.ToggleDoor();
            Assert.IsFalse(door.IsOpen, "Second ToggleDoor must close the door again.");
            Assert.IsFalse(service.IsSewerTunnelDoorOpened, "Closed state must persist in progression.");
        }

        [Test]
        public void SewerTunnelDoor_PromptMentionsKeyWhenLocked()
        {
            string lockedEs = door.GetPromptText(true);
            string lockedEn = door.GetPromptText(false);
            Assert.IsTrue(lockedEs.Contains("llave"), $"Locked ES prompt must mention the key: '{lockedEs}'.");
            Assert.IsTrue(lockedEn.Contains("key"), $"Locked EN prompt must mention the key: '{lockedEn}'.");

            service.RecordTunnelKeyAcquired(autoSave: false);
            string unlockedEs = door.GetPromptText(true);
            Assert.IsTrue(unlockedEs.Contains("Abrir"), $"Unlocked ES prompt must offer opening: '{unlockedEs}'.");
            Assert.IsFalse(unlockedEs.Contains("llave"), "Unlocked prompt must not ask for the key anymore.");

            door.ToggleDoor();
            string openEs = door.GetPromptText(true);
            Assert.IsTrue(openEs.Contains("Cerrar"), $"Open ES prompt must offer closing: '{openEs}'.");
        }

        [Test]
        public void SewerTunnelDoor_BuilderConstantsMatchDesign()
        {
            // Door centre: X = 21, inside the Gardenias East branch (X 10.35-24.00).
            Assert.GreaterOrEqual(SewerTunnelDoorBuilder.DoorCenterX, 20f, "Door centre X must be ~21 (west of the grate at 24).");
            Assert.LessOrEqual(SewerTunnelDoorBuilder.DoorCenterX, 22f, "Door centre X must be ~21 (east of the vault face at 10.35).");
            // Wall face: GardeniasAxisZ (28.00) + TunnelHalfW (1.70) = 29.70.
            Assert.AreEqual(29.70f, SewerTunnelDoorBuilder.DoorWallZ, 0.001f,
                "Door wall Z must be the inner face of Wall_North (28.00 + 1.70).");
            Assert.AreEqual(-3.20f, SewerTunnelDoorBuilder.DoorFloorY, 0.001f, "Door floor must be the walkway Y.");
            Assert.AreEqual(20.5f, SewerTunnelDoorBuilder.DoorHingeX, 0.001f,
                "Hinge must sit on the west jamb (door centre X - half width).");
            Assert.AreEqual(1.0f, SewerTunnelDoorBuilder.DoorWidth, 0.001f, "Leaf width must be 1.0 m.");
            Assert.AreEqual(2.0f, SewerTunnelDoorBuilder.DoorHeight, 0.001f, "Leaf height must be 2.0 m.");
        }

        [Test]
        public void SewerTunnelDoor_HasTunnelKeyFlagRoundTrips()
        {
            Assert.IsFalse(service.HasTunnelKey, "HasTunnelKey must start false.");

            bool changed = service.RecordTunnelKeyAcquired(autoSave: false);
            Assert.IsTrue(changed, "First RecordTunnelKeyAcquired must report a change.");
            Assert.IsTrue(service.HasTunnelKey, "HasTunnelKey must read true after recording.");

            bool changedAgain = service.RecordTunnelKeyAcquired(autoSave: false);
            Assert.IsFalse(changedAgain, "Recording the key twice must be idempotent.");
            Assert.IsTrue(service.HasTunnelKey, "HasTunnelKey must stay true.");
        }
    }
}

using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVirtualCommunity.Editor
{
    /// <summary>EditMode verification of the redesigned Remanencia Nivel 0 A-frame stepladder prop.</summary>
    [TestFixture]
    public class RemanenciaStepLadderTests
    {
        [Test]
        public void StepLadder_IsRecognisableAFrameWithTreadsPlatformAndSingleCollider()
        {
            Scene scene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(RemanenciaStepLadderBuilder.VerifyInOpenScene(scene), "Step-ladder structural verification failed (see console).");
        }

        [Test]
        public void StepLadder_RebuildIsIdempotentAndKeepsPlacement()
        {
            Scene scene = EditorSceneManager.OpenScene(BackroomsLevel1Builder.ScenePath, OpenSceneMode.Single);
            Transform before = RemanenciaStepLadderBuilder.FindLadder(scene);
            Assert.IsNotNull(before);
            Vector3 pos = before.position;
            float yaw = before.eulerAngles.y;
            int children = before.childCount;

            GameObject rebuilt = RemanenciaStepLadderBuilder.RebuildStepLadderInOpenScene(scene);
            Assert.Less(Vector3.Distance(rebuilt.transform.position, pos), 0.001f);
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(rebuilt.transform.eulerAngles.y, yaw)), 0.01f);
            Assert.AreEqual(children, rebuilt.transform.childCount);
            Assert.IsTrue(RemanenciaStepLadderBuilder.VerifyInOpenScene(scene));
        }
    }
}

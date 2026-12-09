using System;
using UnityEditor;
using UnityEngine;

namespace MyVirtualCommunity.Editor
{
    internal struct ExpansionMaterials
    {
        public Material WallConcrete;
        public Material PlasterWall;
        public Material FloorConcrete;
        public Material CeilingSoffit;
        public Material ColumnConcrete;
        public Material BaseboardConcrete;
        public Material IndustrialMetal;
        public Material UtilityWarmOn;
        public Material PipeCopperRust;
        public Material ElevatorDoorMetal;
        public Material AgedCeramicPatch;
        public Material FluorOff;
    }

    internal struct ExpansionEcologyAssets
    {
        public Mesh DecalQuad;
        public Mesh MyceliumWeb;
        public Mesh FungalCluster;
        public Mesh FungalBracket;
        public Mesh VegetalRoot;
        public Mesh VegetalLeaf;
        public Material DampFloorPool;
        public Material DampWallRunoff;
        public Material DampSeepage;
        public Material Mycelium;
        public Material FungalCap;
        public Material VegetalRootMat;
        public Material VegetalLeafMat;
    }

    /// <summary>
    /// Shared deterministic geometry, fixture, pipe-riser, and material helpers reused by
    /// <see cref="WestServiceAnnexBuilder"/> and <see cref="WestUpperGuestWingBuilder"/>.
    /// Guarantees zero duplicate geometry code, zero Unity Light additions, and exact colliders.
    /// </summary>
    internal static class RemanenciaHotelExpansionShared
    {
        public static ExpansionMaterials LoadSharedMaterials()
        {
            return new ExpansionMaterials
            {
                WallConcrete = LoadRequiredMat(BackroomsLevel1Builder.WallConcreteMatPath),
                PlasterWall = LoadRequiredMat(BackroomsLevel1Builder.PlasterWallMatPath),
                FloorConcrete = LoadRequiredMat(BackroomsLevel1Builder.FloorConcreteMatPath),
                CeilingSoffit = LoadRequiredMat(BackroomsLevel1Builder.CeilingSoffitMatPath),
                ColumnConcrete = LoadRequiredMat(BackroomsLevel1Builder.ColumnConcreteMatPath),
                BaseboardConcrete = LoadRequiredMat(BackroomsLevel1Builder.BaseboardMatPath),
                IndustrialMetal = LoadRequiredMat(BackroomsLevel1Builder.IndustrialMetalMatPath),
                UtilityWarmOn = LoadRequiredMat(BackroomsLevel1Builder.UtilityWarmOnMatPath),
                PipeCopperRust = LoadRequiredMat(BackroomsLevel1Builder.PipeCopperRustMatPath),
                ElevatorDoorMetal = LoadRequiredMat(BackroomsLevel1Builder.ElevatorDoorMetalMatPath),
                AgedCeramicPatch = LoadRequiredMat(BackroomsLevel1Builder.AgedCeramicPatchMatPath),
                FluorOff = LoadRequiredMat(BackroomsLevel1Builder.FluorOffMatPath),
            };
        }

        public static Mesh LoadOptionalPipeMesh()
        {
            return AssetDatabase.LoadAssetAtPath<Mesh>(BackroomsLevel1Builder.PipeCylinderMeshPath);
        }

        public static ExpansionEcologyAssets LoadEcologyAssets()
        {
            return new ExpansionEcologyAssets
            {
                DecalQuad = AssetDatabase.LoadAssetAtPath<Mesh>(BackroomsLevel1Builder.DecalQuadMeshPath),
                MyceliumWeb = AssetDatabase.LoadAssetAtPath<Mesh>(BackroomsLevel1Builder.EcologyMyceliumMeshPath),
                FungalCluster = AssetDatabase.LoadAssetAtPath<Mesh>(BackroomsLevel1Builder.EcologyFungalClusterMeshPath),
                FungalBracket = AssetDatabase.LoadAssetAtPath<Mesh>(BackroomsLevel1Builder.EcologyFungalBracketMeshPath),
                VegetalRoot = AssetDatabase.LoadAssetAtPath<Mesh>(BackroomsLevel1Builder.EcologyVegetalRootMeshPath),
                VegetalLeaf = AssetDatabase.LoadAssetAtPath<Mesh>(BackroomsLevel1Builder.EcologyVegetalLeafMeshPath),
                DampFloorPool = AssetDatabase.LoadAssetAtPath<Material>(BackroomsLevel1Builder.DampStainFloorPoolMatPath),
                DampWallRunoff = AssetDatabase.LoadAssetAtPath<Material>(BackroomsLevel1Builder.DampStainWallRunoffMatPath),
                DampSeepage = AssetDatabase.LoadAssetAtPath<Material>(BackroomsLevel1Builder.DampStainSeepageMatPath),
                Mycelium = AssetDatabase.LoadAssetAtPath<Material>(BackroomsLevel1Builder.EcologyMyceliumMatPath),
                FungalCap = AssetDatabase.LoadAssetAtPath<Material>(BackroomsLevel1Builder.EcologyFungalCapMatPath),
                VegetalRootMat = AssetDatabase.LoadAssetAtPath<Material>(BackroomsLevel1Builder.EcologyVegetalRootMatPath),
                VegetalLeafMat = AssetDatabase.LoadAssetAtPath<Material>(BackroomsLevel1Builder.EcologyVegetalLeafMatPath),
            };
        }

        public static void EnsureEcologyMesh(
            Transform parent,
            string name,
            Mesh mesh,
            Material mat,
            Vector3 worldPos,
            Quaternion worldRot,
            Vector3 scale)
        {
            if (mesh == null || mat == null) return;
            EnsurePipeStub(parent, name, mesh, mat, worldPos, scale, worldRot);
        }

        private static Material LoadRequiredMat(string assetPath)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                throw new InvalidOperationException($"Required Remanencia material missing at '{assetPath}'.");
            }
            return mat;
        }

        public static Transform EnsureSubgroup(Transform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null)
            {
                existing.localPosition = Vector3.zero;
                existing.localRotation = Quaternion.identity;
                existing.localScale = Vector3.one;
                return existing;
            }
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        public static GameObject EnsureBox(
            Transform parent,
            string name,
            Vector3 worldPos,
            Quaternion worldRot,
            Vector3 scale,
            Material mat,
            bool keepCollider)
        {
            Transform existing = parent.Find(name);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
                go.transform.position = worldPos;
                go.transform.rotation = worldRot;
                go.transform.localScale = scale;
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.SetParent(parent, false);
                go.transform.position = worldPos;
                go.transform.rotation = worldRot;
                go.transform.localScale = scale;
            }

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null)
            {
                mr.sharedMaterial = mat;
            }

            var col = go.GetComponent<BoxCollider>();
            if (keepCollider)
            {
                if (col == null) col = go.AddComponent<BoxCollider>();
                col.isTrigger = false;
            }
            else if (col != null)
            {
                UnityEngine.Object.DestroyImmediate(col);
            }

            return go;
        }

        public static void EnsureSolidWallRect(
            Transform parent,
            string name,
            float minX,
            float maxX,
            float minZ,
            float maxZ,
            float floorY,
            float botY,
            float topY,
            Material wallMat,
            Material baseMat,
            bool baseboardNorth = false,
            bool baseboardSouth = false,
            bool baseboardWest = false,
            bool baseboardEast = false)
        {
            float sx = maxX - minX;
            float sz = maxZ - minZ;
            float sy = topY - botY;
            if (sx < 0.01f || sz < 0.01f || sy < 0.01f) return;

            EnsureBox(parent, name,
                new Vector3((minX + maxX) * 0.5f, (botY + topY) * 0.5f, (minZ + maxZ) * 0.5f),
                Quaternion.identity,
                new Vector3(sx, sy, sz),
                wallMat, keepCollider: true);

            if (baseMat == null) return;
            float baseY = floorY + 0.060f;
            if (baseboardNorth)
                EnsureBox(parent, name + "_BaseN", new Vector3((minX + maxX) * 0.5f, baseY, maxZ + 0.012f), Quaternion.identity, new Vector3(sx, 0.12f, 0.024f), baseMat, false);
            if (baseboardSouth)
                EnsureBox(parent, name + "_BaseS", new Vector3((minX + maxX) * 0.5f, baseY, minZ - 0.012f), Quaternion.identity, new Vector3(sx, 0.12f, 0.024f), baseMat, false);
            if (baseboardWest)
                EnsureBox(parent, name + "_BaseW", new Vector3(minX - 0.012f, baseY, (minZ + maxZ) * 0.5f), Quaternion.identity, new Vector3(0.024f, 0.12f, sz), baseMat, false);
            if (baseboardEast)
                EnsureBox(parent, name + "_BaseE", new Vector3(maxX + 0.012f, baseY, (minZ + maxZ) * 0.5f), Quaternion.identity, new Vector3(0.024f, 0.12f, sz), baseMat, false);
        }

        public static void EnsureDoorwayWallZ(
            Transform parent,
            string prefix,
            float minX,
            float maxX,
            float minZ,
            float maxZ,
            float doorMinZ,
            float doorMaxZ,
            float floorY,
            float doorClearH,
            float botY,
            float topY,
            Material wallMat,
            Material baseMat,
            Material jambMat,
            bool baseboardWest = false,
            bool baseboardEast = false)
        {
            if (doorMinZ - minZ > 0.02f)
            {
                EnsureSolidWallRect(parent, $"{prefix}_South", minX, maxX, minZ, doorMinZ, floorY, botY, topY, wallMat, baseMat,
                    baseboardWest: baseboardWest, baseboardEast: baseboardEast);
            }
            if (maxZ - doorMaxZ > 0.02f)
            {
                EnsureSolidWallRect(parent, $"{prefix}_North", minX, maxX, doorMaxZ, maxZ, floorY, botY, topY, wallMat, baseMat,
                    baseboardWest: baseboardWest, baseboardEast: baseboardEast);
            }

            float cx = (minX + maxX) * 0.5f;
            float cz = (doorMinZ + doorMaxZ) * 0.5f;
            float thickX = maxX - minX;
            float doorW = doorMaxZ - doorMinZ;
            float headerBottomY = floorY + doorClearH;
            float transomH = topY - headerBottomY;
            if (transomH > 0.02f)
            {
                EnsureBox(parent, $"{prefix}_Transom",
                    new Vector3(cx, headerBottomY + transomH * 0.5f, cz), Quaternion.identity,
                    new Vector3(thickX, transomH, doorW), wallMat, keepCollider: true);
            }
            if (floorY - botY > 0.02f)
            {
                EnsureBox(parent, $"{prefix}_SubfloorKick",
                    new Vector3(cx, (botY + floorY) * 0.5f, cz), Quaternion.identity,
                    new Vector3(thickX, floorY - botY, doorW), wallMat, keepCollider: true);
            }
            else
            {
                Transform staleKick = parent.Find($"{prefix}_SubfloorKick");
                if (staleKick != null) UnityEngine.Object.DestroyImmediate(staleKick.gameObject);
            }

            if (jambMat != null)
            {
                float trimH = doorClearH - 0.004f;
                float trimMidY = floorY + 0.002f + trimH * 0.5f;
                EnsureBox(parent, $"{prefix}_JambS",
                    new Vector3(cx, trimMidY, doorMinZ + 0.020f), Quaternion.identity,
                    new Vector3(thickX + 0.04f, trimH, 0.045f), jambMat, keepCollider: false);
                EnsureBox(parent, $"{prefix}_JambN",
                    new Vector3(cx, trimMidY, doorMaxZ - 0.020f), Quaternion.identity,
                    new Vector3(thickX + 0.04f, trimH, 0.045f), jambMat, keepCollider: false);
                EnsureBox(parent, $"{prefix}_HeaderTrim",
                    new Vector3(cx, headerBottomY + 0.022f, cz), Quaternion.identity,
                    new Vector3(thickX + 0.04f, 0.050f, doorW + 0.07f), jambMat, keepCollider: false);
            }
        }

        public static void EnsureDoorwayWallX(
            Transform parent,
            string prefix,
            float minX,
            float maxX,
            float minZ,
            float maxZ,
            float doorMinX,
            float doorMaxX,
            float floorY,
            float doorClearH,
            float botY,
            float topY,
            Material wallMat,
            Material baseMat,
            Material jambMat,
            bool baseboardNorth = false,
            bool baseboardSouth = false)
        {
            if (doorMinX - minX > 0.02f)
            {
                EnsureSolidWallRect(parent, $"{prefix}_West", minX, doorMinX, minZ, maxZ, floorY, botY, topY, wallMat, baseMat,
                    baseboardNorth: baseboardNorth, baseboardSouth: baseboardSouth);
            }
            if (maxX - doorMaxX > 0.02f)
            {
                EnsureSolidWallRect(parent, $"{prefix}_East", doorMaxX, maxX, minZ, maxZ, floorY, botY, topY, wallMat, baseMat,
                    baseboardNorth: baseboardNorth, baseboardSouth: baseboardSouth);
            }

            float cx = (doorMinX + doorMaxX) * 0.5f;
            float cz = (minZ + maxZ) * 0.5f;
            float thickZ = maxZ - minZ;
            float doorW = doorMaxX - doorMinX;
            float headerBottomY = floorY + doorClearH;
            float transomH = topY - headerBottomY;
            if (transomH > 0.02f)
            {
                EnsureBox(parent, $"{prefix}_Transom",
                    new Vector3(cx, headerBottomY + transomH * 0.5f, cz), Quaternion.identity,
                    new Vector3(doorW, transomH, thickZ), wallMat, keepCollider: true);
            }
            if (floorY - botY > 0.02f)
            {
                EnsureBox(parent, $"{prefix}_SubfloorKick",
                    new Vector3(cx, (botY + floorY) * 0.5f, cz), Quaternion.identity,
                    new Vector3(doorW, floorY - botY, thickZ), wallMat, keepCollider: true);
            }
            else
            {
                Transform staleKick = parent.Find($"{prefix}_SubfloorKick");
                if (staleKick != null) UnityEngine.Object.DestroyImmediate(staleKick.gameObject);
            }

            if (jambMat != null)
            {
                float trimH = doorClearH - 0.004f;
                float trimMidY = floorY + 0.002f + trimH * 0.5f;
                EnsureBox(parent, $"{prefix}_JambW",
                    new Vector3(doorMinX + 0.020f, trimMidY, cz), Quaternion.identity,
                    new Vector3(0.045f, trimH, thickZ + 0.04f), jambMat, keepCollider: false);
                EnsureBox(parent, $"{prefix}_JambE",
                    new Vector3(doorMaxX - 0.020f, trimMidY, cz), Quaternion.identity,
                    new Vector3(0.045f, trimH, thickZ + 0.04f), jambMat, keepCollider: false);
                EnsureBox(parent, $"{prefix}_HeaderTrim",
                    new Vector3(cx, headerBottomY + 0.022f, cz), Quaternion.identity,
                    new Vector3(doorW + 0.07f, 0.050f, thickZ + 0.04f), jambMat, keepCollider: false);
            }
        }

        public static void EnsureSealedContinuationFrame(
            Transform parent,
            string prefix,
            Vector3 centerPos,
            bool alongZ,
            float openingWidth,
            float height,
            Material frameMat)
        {
            float halfW = openingWidth * 0.5f;
            if (alongZ)
            {
                EnsureBox(parent, $"{prefix}_JambS", centerPos + new Vector3(0f, height * 0.5f, -halfW - 0.07f), Quaternion.identity, new Vector3(0.07f, height, 0.14f), frameMat, false);
                EnsureBox(parent, $"{prefix}_JambN", centerPos + new Vector3(0f, height * 0.5f,  halfW + 0.07f), Quaternion.identity, new Vector3(0.07f, height, 0.14f), frameMat, false);
                EnsureBox(parent, $"{prefix}_Header", centerPos + new Vector3(0f, height + 0.07f, 0f), Quaternion.identity, new Vector3(0.07f, 0.14f, openingWidth + 0.28f), frameMat, false);
            }
            else
            {
                EnsureBox(parent, $"{prefix}_JambW", centerPos + new Vector3(-halfW - 0.07f, height * 0.5f, 0f), Quaternion.identity, new Vector3(0.14f, height, 0.07f), frameMat, false);
                EnsureBox(parent, $"{prefix}_JambE", centerPos + new Vector3( halfW + 0.07f, height * 0.5f, 0f), Quaternion.identity, new Vector3(0.14f, height, 0.07f), frameMat, false);
                EnsureBox(parent, $"{prefix}_Header", centerPos + new Vector3(0f, height + 0.07f, 0f), Quaternion.identity, new Vector3(openingWidth + 0.28f, 0.14f, 0.07f), frameMat, false);
            }
        }

        public static void EnsureEmissiveUtilityStrip(
            Transform parent,
            string name,
            Vector3 tubePos,
            bool alignAlongX,
            bool lit,
            ExpansionMaterials mats)
        {
            Quaternion rot = alignAlongX ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);
            EnsureBox(parent, name + "_Housing", tubePos + new Vector3(0f, 0.036f, 0f), rot,
                new Vector3(1.24f, 0.034f, 0.110f), mats.IndustrialMetal, keepCollider: false);
            EnsureBox(parent, name + "_Tube", tubePos, rot,
                new Vector3(1.16f, 0.028f, 0.056f), lit ? mats.UtilityWarmOn : mats.FluorOff, keepCollider: false);
        }

        public static void EnsurePipeStub(
            Transform parent,
            string name,
            Mesh pipeMesh,
            Material mat,
            Vector3 pos,
            Vector3 scale,
            Quaternion rot)
        {
            if (pipeMesh == null)
            {
                EnsureBox(parent, name, pos, rot, scale, mat, keepCollider: false);
                return;
            }

            Transform existing = parent.Find(name);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = new GameObject(name);
                go.transform.SetParent(parent, false);
            }
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = scale;

            Collider col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);

            var mf = go.GetComponent<MeshFilter>();
            if (mf == null) mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = pipeMesh;

            var mr = go.GetComponent<MeshRenderer>();
            if (mr == null) mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
        }

        public static void EnsureRoomPlaque(
            Transform parent,
            string objectName,
            string roomNumber,
            Vector3 worldPos,
            Quaternion worldRot)
        {
            string texPath = $"Assets/Textures/Environment/T_Remanencia_RoomPlaque_{roomNumber}.png";
            string matPath = $"Assets/Settings/Remanencia_Level0_RoomPlaque_{roomNumber}.mat";

            BackroomsLevel1Builder.EnsureRoomNumberPlaqueTexture(texPath, roomNumber);
            AssetDatabase.Refresh();
            BackroomsLevel1Builder.ConfigurePlaqueTextureImporter(texPath);
            Material mat = BackroomsLevel1Builder.CreateTexturedMat(matPath, texPath, Color.white, 0.28f, Vector2.one);
            AssetDatabase.SaveAssetIfDirty(mat);

            EnsureBox(parent, objectName, worldPos, worldRot,
                new Vector3(0.22f, 0.11f, 0.016f), mat, keepCollider: false);
        }

        public static void EnsureBilingualSign(
            Transform parent,
            string objectName,
            string assetKey,
            string lineEs,
            string lineEn,
            bool darkBronzeStyle,
            Vector3 worldPos,
            Quaternion worldRot,
            float widthMeters = 1.44f,
            int texWidth = 512,
            int texHeight = 112)
        {
            string texPath = $"Assets/Textures/Environment/T_Remanencia_Sign_{assetKey}.png";
            string matPath = $"Assets/Settings/Remanencia_Sign_{assetKey}.mat";

            BackroomsLevel1Builder.EnsureArchitecturalSignTexture(
                texPath, texWidth, texHeight, lineEs, lineEn,
                darkBronzeStyle: darkBronzeStyle,
                weatheredIncomplete: true,
                fadeLastChar: false);
            AssetDatabase.Refresh();
            BackroomsLevel1Builder.ConfigureSignTextureImporter(texPath);
            Material mat = BackroomsLevel1Builder.CreateTexturedMat(matPath, texPath, Color.white, 0.24f, Vector2.one);
            AssetDatabase.SaveAssetIfDirty(mat);

            EnsureBox(parent, objectName, worldPos, worldRot,
                new Vector3(widthMeters, 0.24f, 0.020f), mat, keepCollider: false);
        }
    }
}

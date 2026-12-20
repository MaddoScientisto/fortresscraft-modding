using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace MadokaPlayerModel.UnityProject
{
    public static class BuildExedraLocalAvatar
    {
        private const string ModelAssetPath = "Assets/SourceCharacter/chara_100201_model.fbx";
        private const string GeneratedDirectory = "Assets/Generated";
        private const string MaterialDirectory = GeneratedDirectory + "/Materials";
        private const string PrefabAssetPath = GeneratedDirectory + "/Space_01.prefab";
        private const string HdrpBuildAssetPath = GeneratedDirectory + "/PhoenixHdrpBuild.asset";
        private const string BundleName = "exedra_local_avatar";
        private const float ImportScale = 100f;

        private static readonly string[] RequiredPaths =
        {
            "HumanPelvis",
            "HumanPelvis/HumanLThigh",
            "HumanPelvis/HumanLThigh/HumanLCalf",
            "HumanPelvis/HumanLThigh/HumanLCalf/HumanLFoot",
            "HumanPelvis/HumanLThigh/HumanLCalf/HumanLFoot/HumanLDigit11",
            "HumanPelvis/HumanRThigh",
            "HumanPelvis/HumanRThigh/HumanRCalf",
            "HumanPelvis/HumanRThigh/HumanRCalf/HumanRFoot",
            "HumanPelvis/HumanRThigh/HumanRCalf/HumanRFoot/HumanRDigit11",
            "HumanPelvis/HumanSpine1",
            "HumanPelvis/HumanSpine1/HumanSpine2",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanLCollarbone",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanLCollarbone/HumanLUpperarm",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanLCollarbone/HumanLUpperarm/HumanLForearm",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanLCollarbone/HumanLUpperarm/HumanLForearm/HumanLPalm",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanLCollarbone/HumanLUpperarm/HumanLForearm/HumanLPalm/HumanLDigit11 1",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanLCollarbone/HumanLUpperarm/HumanLForearm/HumanLPalm/HumanLDigit11 1/HumanLDigit12",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanLCollarbone/HumanLUpperarm/HumanLForearm/HumanLPalm/HumanLDigit11 1/HumanLDigit12/HumanLDigit13",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanLCollarbone/HumanLUpperarm/HumanLForearm/HumanLPalm/HumanLDigit21",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanLCollarbone/HumanLUpperarm/HumanLForearm/HumanLPalm/HumanLDigit21/HumanLDigit22",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanLCollarbone/HumanLUpperarm/HumanLForearm/HumanLPalm/HumanLDigit21/HumanLDigit22/HumanLDigit23",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanLCollarbone/HumanLUpperarm/HumanLForearm/HumanLPalm/HumanLDigit31",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanLCollarbone/HumanLUpperarm/HumanLForearm/HumanLPalm/HumanLDigit31/HumanLDigit32",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanLCollarbone/HumanLUpperarm/HumanLForearm/HumanLPalm/HumanLDigit31/HumanLDigit32/HumanLDigit33",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanLCollarbone/HumanLUpperarm/HumanLForearm/HumanLPalm/HumanLDigit41",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanLCollarbone/HumanLUpperarm/HumanLForearm/HumanLPalm/HumanLDigit41/HumanLDigit42",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanLCollarbone/HumanLUpperarm/HumanLForearm/HumanLPalm/HumanLDigit41/HumanLDigit42/HumanLDigit43",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanLCollarbone/HumanLUpperarm/HumanLForearm/HumanLPalm/HumanLDigit51",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanLCollarbone/HumanLUpperarm/HumanLForearm/HumanLPalm/HumanLDigit51/HumanLDigit52",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanLCollarbone/HumanLUpperarm/HumanLForearm/HumanLPalm/HumanLDigit51/HumanLDigit52/HumanLDigit53",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanLCollarbone/HumanLUpperarm/HumanRSholder",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanRCollarbone",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanRCollarbone/HumanRUpperarm",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanRCollarbone/HumanRUpperarm/HumanRForearm",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanRCollarbone/HumanRUpperarm/HumanRForearm/HumanRPalm",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanRCollarbone/HumanRUpperarm/HumanRForearm/HumanRPalm/HumanRDigit11 1",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanRCollarbone/HumanRUpperarm/HumanRForearm/HumanRPalm/HumanRDigit11 1/HumanRDigit12",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanRCollarbone/HumanRUpperarm/HumanRForearm/HumanRPalm/HumanRDigit11 1/HumanRDigit12/HumanRDigit13",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanRCollarbone/HumanRUpperarm/HumanRForearm/HumanRPalm/HumanRDigit21",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanRCollarbone/HumanRUpperarm/HumanRForearm/HumanRPalm/HumanRDigit21/HumanRDigit22",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanRCollarbone/HumanRUpperarm/HumanRForearm/HumanRPalm/HumanRDigit21/HumanRDigit22/HumanRDigit23",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanRCollarbone/HumanRUpperarm/HumanRForearm/HumanRPalm/HumanRDigit31",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanRCollarbone/HumanRUpperarm/HumanRForearm/HumanRPalm/HumanRDigit31/HumanRDigit32",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanRCollarbone/HumanRUpperarm/HumanRForearm/HumanRPalm/HumanRDigit31/HumanRDigit32/HumanRDigit33",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanRCollarbone/HumanRUpperarm/HumanRForearm/HumanRPalm/HumanRDigit41",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanRCollarbone/HumanRUpperarm/HumanRForearm/HumanRPalm/HumanRDigit41/HumanRDigit42",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanRCollarbone/HumanRUpperarm/HumanRForearm/HumanRPalm/HumanRDigit41/HumanRDigit42/HumanRDigit43",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanRCollarbone/HumanRUpperarm/HumanRForearm/HumanRPalm/HumanRDigit51",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanRCollarbone/HumanRUpperarm/HumanRForearm/HumanRPalm/HumanRDigit51/HumanRDigit52",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanRCollarbone/HumanRUpperarm/HumanRForearm/HumanRPalm/HumanRDigit51/HumanRDigit52/HumanRDigit53",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanRCollarbone/HumanRUpperarm/HumanRSholder 1",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanNeck1",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanNeck1/HumanNeck2",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanNeck1/HumanNeck2/HumanHead",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanNeck1/HumanNeck2/HumanHead/HumanMouth",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanNeck1/HumanNeck2/HumanHead/HumanEyeR",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanNeck1/HumanNeck2/HumanHead/HumanEyeL",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/HumanNeck1/HumanNeck2/HumanHead/HumanForehead",
            "HumanPelvis/HumanSpine1/HumanSpine2/HumanSpine3/HumanRibcage/Humanhelmet"
        };

        public static void BuildWindowsBundle()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            EnsureHdrpBuildPipeline();
            ConfigureImporter();

            var sourceModel = AssetDatabase.LoadAssetAtPath<GameObject>(ModelAssetPath);
            if (sourceModel == null)
            {
                throw new InvalidOperationException($"Could not load the source model at {ModelAssetPath}.");
            }

            var materials = CreateMaterials();
            GameObject temporaryRoot = null;
            try
            {
                var modelInstance = UnityEngine.Object.Instantiate(sourceModel);
                var sourceRoot = FindUniqueTransform(modelInstance.transform, "Root");
                sourceRoot.SetParent(null, true);
                sourceRoot.name = "Space_01";
                modelInstance.transform.SetParent(sourceRoot, true);
                temporaryRoot = sourceRoot.gameObject;

                AdaptRig(sourceRoot);
                PrepareRenderers(sourceRoot, materials);

                var report = ValidateAndReport(sourceRoot);
                Directory.CreateDirectory(Path.GetFullPath(GeneratedDirectory));
                var prefab = PrefabUtility.SaveAsPrefabAsset(sourceRoot.gameObject, PrefabAssetPath);
                if (prefab == null)
                {
                    throw new InvalidOperationException($"Could not save the adapted prefab at {PrefabAssetPath}.");
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                BuildAndVerifyBundle(report);
            }
            finally
            {
                if (temporaryRoot != null)
                {
                    UnityEngine.Object.DestroyImmediate(temporaryRoot);
                }
            }
        }

        private static void EnsureHdrpBuildPipeline()
        {
            var activePipeline = GraphicsSettings.currentRenderPipeline;
            if (activePipeline is HDRenderPipelineAsset)
            {
                return;
            }

            if (activePipeline != null)
            {
                throw new InvalidOperationException(
                    $"The bundle project is using {activePipeline.GetType().Name}; Phoenix requires HDRP.");
            }

            Directory.CreateDirectory(Path.GetFullPath(GeneratedDirectory));
            var pipelineAsset = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(HdrpBuildAssetPath);
            if (pipelineAsset == null)
            {
                pipelineAsset = ScriptableObject.CreateInstance<HDRenderPipelineAsset>();
                pipelineAsset.name = "PhoenixHdrpBuild";
                AssetDatabase.CreateAsset(pipelineAsset, HdrpBuildAssetPath);
            }

            GraphicsSettings.defaultRenderPipeline = pipelineAsset;
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            if (!(GraphicsSettings.currentRenderPipeline is HDRenderPipelineAsset))
            {
                throw new InvalidOperationException("Could not activate HDRP for the AssetBundle build.");
            }

            Debug.Log($"Using HDRP asset '{pipelineAsset.name}' for the AssetBundle build.");
        }

        private static void ConfigureImporter()
        {
            var importer = AssetImporter.GetAtPath(ModelAssetPath) as ModelImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"Could not load ModelImporter for {ModelAssetPath}.");
            }

            var changed = importer.animationType != ModelImporterAnimationType.Generic
                || importer.avatarSetup != ModelImporterAvatarSetup.NoAvatar
                || importer.importAnimation
                || !Mathf.Approximately(importer.globalScale, ImportScale);
            if (!changed)
            {
                return;
            }

            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.importAnimation = false;
            importer.globalScale = ImportScale;
            importer.SaveAndReimport();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        private static Dictionary<string, Material> CreateMaterials()
        {
            var shader = Shader.Find("HDRP/Lit");
            if (shader == null)
            {
                throw new InvalidOperationException("Unity could not resolve the HDRP/Lit shader.");
            }

            Directory.CreateDirectory(Path.GetFullPath(MaterialDirectory));
            return new Dictionary<string, Material>(StringComparer.Ordinal)
            {
                ["body"] = CreateMaterial("ExedraBody", "chara_100201_body_color.png", shader),
                ["face"] = CreateMaterial("ExedraFace", "chara_100201_face_color.png", shader),
                ["hair"] = CreateMaterial("ExedraHair", "chara_100201_hair_color.png", shader),
                ["accessory"] = CreateMaterial("ExedraAccessory", "chara_100201_acc_color.png", shader)
            };
        }

        private static Material CreateMaterial(string materialName, string textureName, Shader shader)
        {
            var materialPath = $"{MaterialDirectory}/{materialName}.mat";
            var texturePath = $"Assets/SourceCharacter/{textureName}";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture == null)
            {
                throw new InvalidOperationException($"Could not load color texture at {texturePath}.");
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, materialPath);
            }
            else
            {
                material.shader = shader;
            }

            material.name = materialName;
            material.SetTexture("_BaseColorMap", texture);
            material.SetColor("_BaseColor", Color.white);
            if (material.HasProperty("_Metallic"))
            {
                material.SetFloat("_Metallic", 0f);
            }

            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", 0.25f);
            }

            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void AdaptRig(Transform root)
        {
            var pelvis = RenameAndParent(root, "Hip", "HumanPelvis", root);
            var spine1 = RenameAndParent(root, "Spine", "HumanSpine1", pelvis);
            var spine2 = RenameAndParent(root, "Waist", "HumanSpine2", spine1);

            var chest = FindUniqueTransform(root, "Chest");
            InsertParentAtCurrentPose(chest, "HumanSpine3");
            chest.name = "HumanRibcage";
            var ribcage = chest;

            var neck = RenameAndParent(root, "Neck", "HumanNeck1", ribcage);
            var head = FindUniqueTransform(root, "Head");
            InsertParentAtCurrentPose(head, "HumanNeck2");
            head.name = "HumanHead";

            RenameAndParent(root, "Eye_L", "HumanEyeL", head);
            RenameAndParent(root, "Eye_R", "HumanEyeR", head);
            AddChild(head, "HumanMouth");
            AddChild(head, "HumanForehead");
            AddChild(ribcage, "Humanhelmet");

            AdaptArm(root, ribcage, "L");
            AdaptArm(root, ribcage, "R");
            AdaptLeg(root, pelvis, "L");
            AdaptLeg(root, pelvis, "R");

            if (neck.parent != ribcage || head.parent == null || head.parent.name != "HumanNeck2")
            {
                throw new InvalidOperationException("The adapted neck/head chain does not match the Phoenix rig.");
            }
        }

        private static void AdaptArm(Transform root, Transform ribcage, string side)
        {
            var shoulder = RenameAndParent(root, $"Shoulder_{side}", $"Human{side}Collarbone", ribcage);
            var upperArm = RenameAndParent(root, $"Arm_{side}", $"Human{side}Upperarm", shoulder);
            var forearm = RenameAndParent(root, $"Forearm_{side}", $"Human{side}Forearm", upperArm);
            var palm = RenameAndParent(root, $"Hand_{side}", $"Human{side}Palm", forearm);

            AddChild(upperArm, side == "L" ? "HumanRSholder" : "HumanRSholder 1");

            AdaptFinger(root, palm, side, "Thumb1", "Thumb2", "Thumb3",
                $"Human{side}Digit11 1", $"Human{side}Digit12", $"Human{side}Digit13");
            AdaptFinger(root, palm, side, $"MetaIndexfinger_{side}", $"Indexfinger1_{side}", $"Indexfinger2_{side}",
                $"Human{side}Digit21", $"Human{side}Digit22", $"Human{side}Digit23");
            AdaptFinger(root, palm, side, $"MetaMiddlefinger_{side}", $"Middlefinger1_{side}", $"Middlefinger2_{side}",
                $"Human{side}Digit31", $"Human{side}Digit32", $"Human{side}Digit33");
            AdaptFinger(root, palm, side, $"MetaRingfinger_{side}", $"Ringfinger1_{side}", $"Ringfinger2_{side}",
                $"Human{side}Digit41", $"Human{side}Digit42", $"Human{side}Digit43");
            AdaptFinger(root, palm, side, $"MetaPinkyfinger_{side}", $"Pinkyfinger1_{side}", $"Pinkyfinger2_{side}",
                $"Human{side}Digit51", $"Human{side}Digit52", $"Human{side}Digit53");
        }

        private static void AdaptFinger(
            Transform root,
            Transform palm,
            string side,
            string sourceBaseName,
            string sourceSecondName,
            string sourceThirdName,
            string targetBaseName,
            string targetSecondName,
            string targetThirdName)
        {
            var sourceBase = sourceBaseName.EndsWith("_" + side, StringComparison.Ordinal)
                ? sourceBaseName
                : sourceBaseName + "_" + side;
            var sourceSecond = sourceSecondName.EndsWith("_" + side, StringComparison.Ordinal)
                ? sourceSecondName
                : sourceSecondName + "_" + side;
            var sourceThird = sourceThirdName.EndsWith("_" + side, StringComparison.Ordinal)
                ? sourceThirdName
                : sourceThirdName + "_" + side;

            var digitBase = RenameAndParent(root, sourceBase, targetBaseName, palm);
            var digitSecond = RenameAndParent(root, sourceSecond, targetSecondName, digitBase);
            RenameAndParent(root, sourceThird, targetThirdName, digitSecond);
        }

        private static void AdaptLeg(Transform root, Transform pelvis, string side)
        {
            var thigh = RenameAndParent(root, $"UpLeg_{side}", $"Human{side}Thigh", pelvis);
            var calf = RenameAndParent(root, $"Leg_{side}", $"Human{side}Calf", thigh);
            var foot = RenameAndParent(root, $"Foot_{side}", $"Human{side}Foot", calf);
            RenameAndParent(root, $"Toe_{side}", $"Human{side}Digit11", foot);
        }

        private static Transform RenameAndParent(
            Transform scope,
            string sourceName,
            string targetName,
            Transform parent)
        {
            var transform = FindUniqueTransform(scope, sourceName);
            transform.name = targetName;
            if (transform.parent != parent)
            {
                transform.SetParent(parent, true);
            }

            return transform;
        }

        private static Transform InsertParentAtCurrentPose(Transform child, string parentName)
        {
            if (child.parent == null)
            {
                throw new InvalidOperationException($"Cannot insert {parentName} above root transform {child.name}.");
            }

            var oldPosition = child.localPosition;
            var oldRotation = child.localRotation;
            var oldScale = child.localScale;
            var inserted = new GameObject(parentName).transform;
            inserted.SetParent(child.parent, false);
            inserted.localPosition = oldPosition;
            inserted.localRotation = oldRotation;
            inserted.localScale = oldScale;
            child.SetParent(inserted, false);
            child.localPosition = Vector3.zero;
            child.localRotation = Quaternion.identity;
            child.localScale = Vector3.one;
            return inserted;
        }

        private static Transform AddChild(Transform parent, string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = Vector3.zero;
            child.localRotation = Quaternion.identity;
            child.localScale = Vector3.one;
            return child;
        }

        private static Transform FindUniqueTransform(Transform scope, string name)
        {
            var matches = scope.GetComponentsInChildren<Transform>(true)
                .Where(transform => transform.name == name)
                .ToArray();
            if (matches.Length != 1)
            {
                throw new InvalidOperationException(
                    $"Expected one transform named '{name}' under {scope.name}; found {matches.Length}.");
            }

            return matches[0];
        }

        private static void PrepareRenderers(Transform root, Dictionary<string, Material> materials)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!(renderer is SkinnedMeshRenderer))
                {
                    renderer.enabled = false;
                    continue;
                }

                var originalMaterials = renderer.sharedMaterials;
                if (originalMaterials.Length == 0)
                {
                    throw new InvalidOperationException($"Skinned renderer {renderer.name} has no materials.");
                }

                var replacements = new Material[originalMaterials.Length];
                for (var index = 0; index < originalMaterials.Length; index++)
                {
                    var originalName = originalMaterials[index] == null ? string.Empty : originalMaterials[index].name;
                    var materialType = MaterialType(originalName);
                    if (!materials.TryGetValue(materialType, out replacements[index]))
                    {
                        throw new InvalidOperationException(
                            $"No generated material for source material '{originalName}' on {renderer.name}.");
                    }
                }

                renderer.sharedMaterials = replacements;
            }

            foreach (var collider in root.GetComponentsInChildren<Collider>(true))
            {
                collider.enabled = false;
            }

            foreach (var animator in root.GetComponentsInChildren<Animator>(true))
            {
                UnityEngine.Object.DestroyImmediate(animator);
            }

            foreach (var animation in root.GetComponentsInChildren<Animation>(true))
            {
                UnityEngine.Object.DestroyImmediate(animation);
            }

            root.gameObject.AddComponent<Animation>();
        }

        private static string MaterialType(string sourceName)
        {
            var name = sourceName.ToLowerInvariant();
            if (name.Contains("face") || name.Contains("eye") || name.Contains("eyebrow"))
            {
                return "face";
            }

            if (name.Contains("hair"))
            {
                return "hair";
            }

            if (name.Contains("acc"))
            {
                return "accessory";
            }

            if (name.Contains("body"))
            {
                return "body";
            }

            throw new InvalidOperationException($"Unsupported source material '{sourceName}'.");
        }

        private static StringBuilder ValidateAndReport(Transform root)
        {
            var report = new StringBuilder();
            report.AppendLine($"PREFAB|root={root.name}|scale={root.localScale}|animation={root.GetComponent<Animation>() != null}");

            if (root.name != "Space_01")
            {
                throw new InvalidOperationException($"Expected prefab root Space_01, got {root.name}.");
            }

            if (root.GetComponent<Animation>() == null)
            {
                throw new InvalidOperationException("The Space_01 prefab must have an Animation component.");
            }

            var animationComponents = root.GetComponentsInChildren<Animation>(true);
            if (animationComponents.Length != 1 || animationComponents[0].gameObject != root.gameObject)
            {
                throw new InvalidOperationException("Expected exactly one Animation component on Space_01.");
            }

            if (root.GetComponentsInChildren<Animator>(true).Length != 0)
            {
                throw new InvalidOperationException("The prefab must not contain an Animator; Phoenix creates it at runtime.");
            }

            foreach (var path in RequiredPaths)
            {
                if (root.Find(path) == null)
                {
                    throw new InvalidOperationException($"Phoenix animation path is missing: {path}");
                }

                report.AppendLine($"PATH|{path}");
            }

            var renderers = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (renderers.Length != 4)
            {
                throw new InvalidOperationException($"Expected four skinned character renderers; found {renderers.Length}.");
            }

            foreach (var renderer in renderers)
            {
                var mesh = renderer.sharedMesh;
                if (mesh == null || renderer.rootBone == null || renderer.bones.Length == 0)
                {
                    throw new InvalidOperationException($"Skinned renderer {renderer.name} has incomplete skin data.");
                }

                foreach (var bone in renderer.bones)
                {
                    if (bone == null || (bone != root && !bone.IsChildOf(root)))
                    {
                        throw new InvalidOperationException(
                            $"Skinned renderer {renderer.name} has a missing or external bone reference.");
                    }
                }

                if (renderer.sharedMaterials.Any(material => material == null))
                {
                    throw new InvalidOperationException($"Skinned renderer {renderer.name} has a null material.");
                }

                foreach (var material in renderer.sharedMaterials)
                {
                    if (material.shader == null || material.shader.name != "HDRP/Lit")
                    {
                        throw new InvalidOperationException(
                            $"Material {material.name} on {renderer.name} does not use HDRP/Lit.");
                    }

                    var baseColorMap = material.GetTexture("_BaseColorMap");
                    if (baseColorMap == null)
                    {
                        throw new InvalidOperationException(
                            $"Material {material.name} on {renderer.name} has no HDRP base color map.");
                    }

                    report.AppendLine(
                        $"MATERIAL|{renderer.name}|{material.name}|shader={material.shader.name}|baseColorMap={baseColorMap.name}");
                }

                report.AppendLine(
                    $"RENDERER|{renderer.name}|mesh={mesh.name}|vertices={mesh.vertexCount}|bones={renderer.bones.Length}|bindposes={mesh.bindposes.Length}|bounds={mesh.bounds.size}|rootBone={renderer.rootBone.name}");
            }

            var combinedBounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1))
            {
                combinedBounds.Encapsulate(renderer.bounds);
            }

            report.AppendLine($"WORLD_BOUNDS|center={combinedBounds.center}|size={combinedBounds.size}");
            if (combinedBounds.size.y < 0.8f || combinedBounds.size.y > 3.0f)
            {
                throw new InvalidOperationException(
                    $"Unexpected imported character height {combinedBounds.size.y:0.###}; expected a human-scale model.");
            }

            return report;
        }

        private static void BuildAndVerifyBundle(StringBuilder report)
        {
            var prefabImporter = AssetImporter.GetAtPath(PrefabAssetPath);
            if (prefabImporter == null)
            {
                throw new InvalidOperationException($"No AssetImporter was found for {PrefabAssetPath}.");
            }

            prefabImporter.assetBundleName = BundleName;
            var projectRoot = Directory.GetParent(Application.dataPath)?.FullName;
            if (string.IsNullOrEmpty(projectRoot))
            {
                throw new InvalidOperationException("Could not determine the Unity project root.");
            }

            var reportPath = Path.Combine(projectRoot, "Logs", "exedra-bundle-build.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
            File.WriteAllText(reportPath, report.ToString());

            var outputDirectory = Path.GetFullPath(
                Path.Combine(projectRoot, "..", "madoka-player-model", "1", "AssetBundles"));
            Directory.CreateDirectory(outputDirectory);
            var build = new AssetBundleBuild
            {
                assetBundleName = BundleName,
                assetNames = new[] { PrefabAssetPath }
            };
            var buildTarget = BuildTarget.StandaloneWindows64;
            var useDefaultGraphicsApis = PlayerSettings.GetUseDefaultGraphicsAPIs(buildTarget);
            var previousGraphicsApis = PlayerSettings.GetGraphicsAPIs(buildTarget)
                ?? Array.Empty<GraphicsDeviceType>();
            var buildGraphicsApis = previousGraphicsApis
                .Concat(new[] { GraphicsDeviceType.Vulkan })
                .Distinct()
                .ToArray();
            Debug.Log($"Building AssetBundle with {buildTarget} graphics APIs: {string.Join(", ", buildGraphicsApis)}");

            AssetBundleManifest manifest;
            try
            {
                PlayerSettings.SetUseDefaultGraphicsAPIs(buildTarget, false);
                PlayerSettings.SetGraphicsAPIs(buildTarget, buildGraphicsApis);
                manifest = BuildPipeline.BuildAssetBundles(
                    outputDirectory,
                    new[] { build },
                    BuildAssetBundleOptions.ChunkBasedCompression,
                    buildTarget);
            }
            finally
            {
                if (useDefaultGraphicsApis)
                {
                    PlayerSettings.SetUseDefaultGraphicsAPIs(buildTarget, true);
                }
                else
                {
                    PlayerSettings.SetGraphicsAPIs(buildTarget, previousGraphicsApis);
                    PlayerSettings.SetUseDefaultGraphicsAPIs(buildTarget, false);
                }
            }

            if (manifest == null || !manifest.GetAllAssetBundles().Contains(BundleName, StringComparer.Ordinal))
            {
                throw new InvalidOperationException("Unity did not produce the expected Windows AssetBundle.");
            }

            var bundlePath = Path.Combine(outputDirectory, BundleName);
            var bundle = AssetBundle.LoadFromFile(bundlePath);
            if (bundle == null)
            {
                throw new InvalidOperationException($"Unity could not reopen the generated bundle at {bundlePath}.");
            }

            try
            {
                var bundledPrefab = bundle.LoadAsset<GameObject>("Space_01");
                if (bundledPrefab == null
                    || bundledPrefab.GetComponent<Animation>() == null
                    || bundledPrefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length != 4)
                {
                    throw new InvalidOperationException("The built bundle does not contain the validated Space_01 prefab.");
                }
            }
            finally
            {
                bundle.Unload(false);
            }

            report.AppendLine($"BUNDLE|target=StandaloneWindows64|file={bundlePath}|bytes={new FileInfo(bundlePath).Length}");
            File.WriteAllText(reportPath, report.ToString());
            Debug.Log($"Built and verified {bundlePath}");
        }
    }
}

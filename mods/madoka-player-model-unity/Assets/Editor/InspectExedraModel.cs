using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MadokaPlayerModel.UnityProject
{
    public static class InspectExedraModel
    {
        private const string ModelAssetPath = "Assets/SourceCharacter/chara_100201_model.fbx";

        public static void ConfigureHumanoidAndReport()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var importer = AssetImporter.GetAtPath(ModelAssetPath) as ModelImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"Could not load ModelImporter for {ModelAssetPath}.");
            }

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = false;
            importer.SaveAndReimport();

            importer = AssetImporter.GetAtPath(ModelAssetPath) as ModelImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"Could not reload ModelImporter for {ModelAssetPath}.");
            }

            var humanDescription = importer.humanDescription;
            var humanBones = Array.FindAll(humanDescription.human, bone => bone.humanName != "Jaw");
            if (humanBones.Length != humanDescription.human.Length)
            {
                humanDescription.human = humanBones;
                importer.humanDescription = humanDescription;
                importer.SaveAndReimport();
                importer = AssetImporter.GetAtPath(ModelAssetPath) as ModelImporter;
                if (importer == null)
                {
                    throw new InvalidOperationException($"Could not reload ModelImporter for {ModelAssetPath} after removing the invalid jaw mapping.");
                }
            }

            var report = new StringBuilder();
            report.AppendLine($"MODEL|animationType={importer.animationType}|avatarSetup={importer.avatarSetup}|scale={importer.globalScale}");

            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(ModelAssetPath))
            {
                if (asset is Avatar avatar)
                {
                    report.AppendLine($"AVATAR|{avatar.name}|valid={avatar.isValid}|human={avatar.isHuman}");
                }
            }

            foreach (var bone in importer.humanDescription.human)
            {
                report.AppendLine($"HUMAN_BONE|{bone.humanName}|{bone.boneName}");
            }

            var reportPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "humanoid-auto-map.txt"));
            File.WriteAllText(reportPath, report.ToString());
        }

        public static void Dump()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.ImportAsset(ModelAssetPath, ImportAssetOptions.ForceSynchronousImport);

            var importer = AssetImporter.GetAtPath(ModelAssetPath) as ModelImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"Could not load ModelImporter for {ModelAssetPath}.");
            }

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelAssetPath);
            if (model == null)
            {
                throw new InvalidOperationException($"Could not load model at {ModelAssetPath}.");
            }

            Debug.Log($"MODEL|{ModelAssetPath}|animationType={importer.animationType}|avatarSetup={importer.avatarSetup}|scale={importer.globalScale}");

            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(ModelAssetPath))
            {
                if (asset is Avatar avatar)
                {
                    Debug.Log($"AVATAR|{avatar.name}|valid={avatar.isValid}|human={avatar.isHuman}");
                }
                else if (asset is Material material)
                {
                    Debug.Log($"MATERIAL|{material.name}|shader={material.shader?.name}|renderQueue={material.renderQueue}");
                    foreach (var property in material.GetTexturePropertyNames())
                    {
                        var texture = material.GetTexture(property);
                        if (texture != null)
                        {
                            Debug.Log($"MATERIAL_TEXTURE|{material.name}|{property}|{texture.name}");
                        }
                    }
                }
            }

            foreach (var transform in model.GetComponentsInChildren<Transform>(true))
            {
                Debug.Log($"NODE|{HierarchyPath(transform, model.transform)}|localPosition={transform.localPosition}|localRotation={transform.localRotation}|localScale={transform.localScale}");
            }

            foreach (var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = renderer.sharedMesh;
                Debug.Log($"SKINNED|{HierarchyPath(renderer.transform, model.transform)}|mesh={mesh?.name}|vertices={mesh?.vertexCount}|bones={renderer.bones.Length}|materials={renderer.sharedMaterials.Length}");
                for (var index = 0; index < renderer.sharedMaterials.Length; index++)
                {
                    var material = renderer.sharedMaterials[index];
                    Debug.Log($"RENDERER_MATERIAL|{HierarchyPath(renderer.transform, model.transform)}|{index}|{material?.name}|shader={material?.shader?.name}");
                }
            }
        }

        private static string HierarchyPath(Transform transform, Transform root)
        {
            var path = transform.name;
            while (transform.parent != null && transform.parent != root)
            {
                transform = transform.parent;
                path = $"{transform.name}/{path}";
            }

            return path;
        }
    }
}

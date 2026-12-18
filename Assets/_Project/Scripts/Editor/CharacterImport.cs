using UnityEditor;
using UnityEngine;

namespace LastVisitor.EditorTools
{
    /// <summary>
    /// Import settings for the Microsoft Rocketbox characters (MIT) under Art/Characters:
    /// generic rig, blend shapes kept, no auto materials (HotelSceneBuilder builds URP materials), normal maps tagged.
    /// </summary>
    public class CharacterImport : AssetPostprocessor
    {
        bool IsCharacter => assetPath.Replace('\\', '/').Contains("/_Project/Art/Characters/");

        void OnPreprocessModel()
        {
            if (!IsCharacter) return;
            var mi = (ModelImporter)assetImporter;
            mi.animationType = ModelImporterAnimationType.Generic;
            mi.importAnimation = false;
            mi.importBlendShapes = true;
            mi.importBlendShapeNormals = ModelImporterNormals.None;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            mi.isReadable = false;
            mi.optimizeGameObjects = false;
            mi.importCameras = false; mi.importLights = false;
            mi.useFileScale = true;
            mi.bakeAxisConversion = false;
        }

        void OnPreprocessTexture()
        {
            if (!IsCharacter) return;
            var ti = (TextureImporter)assetImporter;
            string n = System.IO.Path.GetFileNameWithoutExtension(assetPath).ToLower();
            if (n.Contains("normal")) { ti.textureType = TextureImporterType.NormalMap; ti.convertToNormalmap = false; }
            else { ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; }
            if (n.Contains("opacity")) ti.alphaIsTransparency = true;
            ti.maxTextureSize = 2048;
            ti.mipmapEnabled = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Compressed;
        }

        void OnPostprocessModel(GameObject g)
        {
            if (!IsCharacter) return;
            // Rocketbox exports several LODs in some files; keep the highest only
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLower();
                if (n.Contains("poly") && !n.Contains("hipoly")) t.gameObject.SetActive(false);
            }
        }
    }
}

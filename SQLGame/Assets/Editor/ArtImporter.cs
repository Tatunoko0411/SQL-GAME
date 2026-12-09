using UnityEditor;
using UnityEngine;

namespace SqlGame.EditorTools
{
    /// <summary>Resources/Art の画像を UI 用スプライト（9スライス枠付き・縮小なし）で取り込む。</summary>
    public class ArtImporter : AssetPostprocessor
    {
        public override uint GetVersion() => 3;

        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/Art/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 2048;
            ti.spritePixelsPerUnit = 100;

            string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            float b = 0;
            if (name == "panel") b = 20;
            else if (name == "code" || name.StartsWith("btn") || name == "block") b = 12;
            else if (name.StartsWith("field")) b = 10;
            else if (name == "cell" || name == "head") b = 6;
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteBorder = new Vector4(b, b, b, b);
            ti.SetTextureSettings(settings);
        }
    }
}

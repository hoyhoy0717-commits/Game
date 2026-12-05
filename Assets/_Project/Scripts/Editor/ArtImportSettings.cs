using UnityEditor;

namespace MagicalGirlDefense.EditorTools
{
    /// <summary>Assets/_Project/Art/ 아래 이미지를 자동으로 Sprite 설정으로 임포트.</summary>
    public class ArtImportSettings : AssetPostprocessor
    {
        const string ArtRoot = "Assets/_Project/Art/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot)) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.maxTextureSize = assetPath.Contains("/Backgrounds/") ? 2048 : 1024;
        }
    }
}

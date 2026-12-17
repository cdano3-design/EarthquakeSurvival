using UnityEngine;

namespace EarthquakeSurvival
{
    /// <summary>
    /// Keeps the depth-tested, back-face-culled 3D World Text material cleanly synced
    /// whenever Unity's dynamic TrueType font atlas expands at runtime.
    /// </summary>
    public static class WorldTextCrispSync
    {
        private static Font cachedBoldFont;
        private static Material cachedWorldTextMat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            cachedBoldFont = Resources.Load<Font>("Fonts/UI_SegoeBold");
            cachedWorldTextMat = Resources.Load<Material>("Fonts/Mat_CrispWorldText");
            SyncTexture();
            Font.textureRebuilt -= OnFontTextureRebuilt;
            Font.textureRebuilt += OnFontTextureRebuilt;
        }

        private static void OnFontTextureRebuilt(Font rebuiltFont)
        {
            if (cachedBoldFont != null && rebuiltFont == cachedBoldFont)
            {
                SyncTexture();
            }
        }

        private static void SyncTexture()
        {
            if (cachedWorldTextMat != null && cachedBoldFont != null && cachedBoldFont.material != null)
            {
                cachedWorldTextMat.mainTexture = cachedBoldFont.material.mainTexture;
            }
        }
    }
}

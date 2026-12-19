using UnityEngine;

namespace HunterNenRPG.Core
{
    /// <summary>
    /// Tạo texture và material tương thích cả URP lẫn Built-in Render Pipeline để tránh lỗi màu hồng (missing shader).
    /// </summary>
    public static class ProceduralVisualUtility
    {
        public static Material CreateSafeLitMaterial(Color color, bool emissive = false, float emissionStrength = 1.2f, float smoothness = 0.45f)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Diffuse");
            if (shader == null) shader = Shader.Find("Unlit/Color");

            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

            if (emissive && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * emissionStrength);
            }

            return mat;
        }

        public static Material CreateSafeUnlitMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Standard");

            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            return mat;
        }

        public static Texture2D CreateArenaGridTexture(Color baseColor, Color lineColor, int size = 256, int gridCells = 8)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;

            int cellSize = size / gridCells;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isLine = (x % cellSize < 2) || (y % cellSize < 2);
                    float centerDist = Vector2.Distance(new Vector2(x, y), new Vector2(size * 0.5f, size * 0.5f)) / (size * 0.7f);
                    Color c = isLine ? lineColor : Color.Lerp(baseColor * 1.15f, baseColor * 0.85f, centerDist);
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return tex;
        }

        public static Font GetBuiltinFont()
        {
            // Unity 2022.3+ và Unity 6 dùng LegacyRuntime.ttf; các bản cũ hơn dùng Arial.ttf
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return f;
        }
    }
}

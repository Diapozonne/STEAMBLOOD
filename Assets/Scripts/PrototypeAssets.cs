using UnityEngine;

namespace Steamblood
{
    public static class PrototypeAssets
    {
        static Sprite white;
        static Sprite circle;
        static Sprite diamond;
        static Font font;

        public static Font Font
        {
            get
            {
                if (font != null)
                    return font;
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (font == null)
                    font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                return font;
            }
        }

        public static Sprite White => white != null ? white : white = MakeSprite(4, (x, y, s) => true);
        public static Sprite Circle => circle != null ? circle : circle = MakeSprite(64, (x, y, s) =>
        {
            float r = s * 0.5f - 1.5f;
            var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(s * 0.5f, s * 0.5f));
            return d <= r;
        });

        public static Sprite Diamond => diamond != null ? diamond : diamond = MakeSprite(64, (x, y, s) =>
        {
            float nx = Mathf.Abs(x + 0.5f - s * 0.5f) / (s * 0.5f);
            float ny = Mathf.Abs(y + 0.5f - s * 0.5f) / (s * 0.5f);
            return nx + ny <= 0.82f;
        });

        public static Material Particles(Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Universal Render Pipeline/Unlit");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", color);
            else
                mat.color = color;
            return mat;
        }

        public static Material Unlit(Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Sprites/Default");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", color);
            else
                mat.color = color;
            return mat;
        }

        static Sprite MakeSprite(int size, System.Func<int, int, int, bool> inside)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = inside(x, y, size) ? Color.white : Color.clear;
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}

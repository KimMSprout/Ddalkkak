using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Game.Presentation
{
    /// <summary>Resources에서 그림과 폰트를 읽어 재사용한다.</summary>
    public static class Art
    {
        private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        private static TMP_FontAsset _regular;
        private static TMP_FontAsset _bold;

        public static TMP_FontAsset Regular => _regular != null ? _regular : _regular = CreateFont("Fonts/Galmuri11", 0.25f);
        public static TMP_FontAsset Bold => _bold != null ? _bold : _bold = CreateFont("Fonts/Galmuri11-Bold", 0);

        public static Sprite Get(string name)
        {
            if (Sprites.TryGetValue(name, out var sprite) && sprite != null) return sprite;

            sprite = Resources.Load<Sprite>("Art/" + name);
            if (sprite == null) Debug.LogError($"그림이 없습니다: Resources/Art/{name}");
            Sprites[name] = sprite;
            return sprite;
        }

        // 에셋으로 저장하면 플레이할 때마다 글리프가 쌓여 파일이 바뀌므로 실행 중에 만든다
        // dilate는 획을 굵게 한다. 얇은 획은 작은 크기에서 흐려 보인다
        private static TMP_FontAsset CreateFont(string path, float dilate)
        {
            var font = TMP_FontAsset.CreateFontAsset(Resources.Load<Font>(path), 48, 5, GlyphRenderMode.SDFAA, 2048, 2048);
            font.material.SetFloat(ShaderUtilities.ID_FaceDilate, dilate);
            return font;
        }
    }
}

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
        private static Material _boldOutline;
        private static Material _silhouette;

        public static TMP_FontAsset Regular => _regular != null ? _regular : _regular = CreateFont("Fonts/Galmuri11", 0.25f);
        public static TMP_FontAsset Bold => _bold != null ? _bold : _bold = CreateFont("Fonts/Galmuri11-Bold", 0);

        /// <summary>Bold에 검은 외곽선을 두른 재질. 그림 위에 뜨는 글자에 쓴다.</summary>
        public static Material BoldOutline => _boldOutline != null ? _boldOutline : _boldOutline = CreateOutline(Bold.material);

        /// <summary>그림의 모양만 단색으로 채우는 재질. 색과 투명도는 Image.color로 정한다.</summary>
        public static Material Silhouette =>
            _silhouette != null ? _silhouette : _silhouette = new Material(Resources.Load<Shader>("Shaders/UiSilhouette"));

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

        private static Material CreateOutline(Material source)
        {
            var material = new Material(source);
            material.EnableKeyword(ShaderUtilities.Keyword_Outline);
            material.SetColor(ShaderUtilities.ID_OutlineColor, Color.black);
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.3f);
            material.SetFloat(ShaderUtilities.ID_FaceDilate, 0.3f); // 외곽선이 획을 파먹지 않게 바깥으로 민다
            return material;
        }
    }
}

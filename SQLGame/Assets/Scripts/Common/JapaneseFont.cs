using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Common
{
    /// <summary>
    /// メインのフォント（Chalk-S-JP、静的アトラス）に入っていない文字を表示できるよう、
    /// OS に入っている日本語フォントから動的フォントアセットを作り、フォールバックに登録する。
    /// </summary>
    public static class JapaneseFont
    {
        static readonly string[] Candidates =
        {
            "Yu Gothic UI", "Yu Gothic", "Meiryo", "MS Gothic",          // Windows
            "Hiragino Sans", "Hiragino Kaku Gothic ProN",                // macOS / iOS
            "Noto Sans CJK JP", "Noto Sans JP", "Droid Sans Fallback",  // Android / Linux
        };

        static TMP_FontAsset asset;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init() => EnsureFallback(Resources.Load<TMP_FontAsset>("Fonts/Chalk-S-JP SDF"));

        public static TMP_FontAsset EnsureFallback(TMP_FontAsset primary = null)
        {
            if (asset == null)
            {
                foreach (var name in Candidates)
                {
                    asset = TMP_FontAsset.CreateFontAsset(name, "Regular");
                    if (asset == null) asset = TMP_FontAsset.CreateFontAsset(name, "");
                    if (asset != null) { asset.name = name + " (Dynamic)"; asset.hideFlags = HideFlags.DontSave; break; }
                }
                if (asset == null) { Debug.LogWarning("日本語フォントが見つかりませんでした。"); return null; }
            }
            var def = primary != null ? primary : TMP_Settings.defaultFontAsset;
            if (def != null)
            {
                def.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
                def.fallbackFontAssetTable.RemoveAll(f => f == null);
                if (!def.fallbackFontAssetTable.Contains(asset)) def.fallbackFontAssetTable.Add(asset);
            }
            return asset;
        }
    }
}

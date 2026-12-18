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
        static void Init()
        {
            Application.quitting -= Unregister;
            Application.quitting += Unregister;
            EnsureFallback(Primary);
        }

        static TMP_FontAsset Primary => Resources.Load<TMP_FontAsset>("Fonts/Chalk-S-JP SDF");

        /// <summary>
        /// 終了（エディタでは Play の停止）時にフォールバックから外す。
        /// フォントアセットに実行中だけのフォントが残ったままにしない。
        /// </summary>
        static void Unregister()
        {
            Application.quitting -= Unregister;
            var p = Primary;
            if (p != null) p.fallbackFontAssetTable?.Remove(asset);
            TMP_Settings.defaultFontAsset?.fallbackFontAssetTable?.Remove(asset);
        }

        /// <summary>シーンの切り替えなどで、文字の画像（アトラス）だけ破棄されたものは使えない。</summary>
        static bool Broken(TMP_FontAsset f) =>
            f == null || f.atlasTextures == null || f.atlasTextures.Length == 0 || f.atlasTextures[0] == null;

        public static TMP_FontAsset EnsureFallback(TMP_FontAsset primary = null)
        {
            if (Broken(asset))
            {
                asset = null;
                foreach (var name in Candidates)
                {
                    asset = TMP_FontAsset.CreateFontAsset(name, "Regular");
                    if (asset == null) asset = TMP_FontAsset.CreateFontAsset(name, "");
                    if (asset != null) { Keep(asset, name); break; }
                }
                if (asset == null) { Debug.LogWarning("日本語フォントが見つかりませんでした。"); return null; }
            }
            var def = primary != null ? primary : TMP_Settings.defaultFontAsset;
            if (def != null)
            {
                def.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
                def.fallbackFontAssetTable.RemoveAll(Broken);
                if (!def.fallbackFontAssetTable.Contains(asset)) def.fallbackFontAssetTable.Add(asset);
            }
            return asset;
        }

        /// <summary>本体だけでなくアトラスとマテリアルも、シーンの切り替えで破棄されないようにする。</summary>
        static void Keep(TMP_FontAsset f, string name)
        {
            f.name = name + " (Dynamic)";
            f.hideFlags = HideFlags.DontSave;
            if (f.material != null) f.material.hideFlags = HideFlags.DontSave;
            foreach (var t in f.atlasTextures)
                if (t != null) t.hideFlags = HideFlags.DontSave;
        }
    }
}

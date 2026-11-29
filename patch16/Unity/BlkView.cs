// 第十六版：方块匠的画面（纯画面层，只读 Player / Proj）。
//   TNT：ProjKind.Bomb 且 Color = 0xe04a3a → 红色木箱 + 黑箍 + 冒火星的引信，边飞边慢慢翻滚
//   材料数：脚下技能条左边一个小方块图标 + 数字（BlkMat 0~40，满了变金色）
// 造型（安全帽 / 皮围裙 / 木箱背包 / 分档镐子和胸甲）在 CharRigCore 里。光效 alpha ≤ .5，不闪。
using System;
using UnityEngine;
using Brawl.Core;

namespace Brawl.View
{
    public static class BlkView
    {
        public static bool Enabled = true;
        const uint TntC = 0xe04a3a;
        static Sprite tnt;
        static Sprite Tnt() { if (tnt == null) tnt = CharRig.MakeSprite(RigArt.Tnt(20)); return tnt; }

        /// <summary>WorldView.DrawProj 开头调用，返回 true 表示已经画了。</summary>
        public static bool Proj(SpritePool sp, Proj b, float t)
        {
            if (!Enabled || b.Kind != ProjKind.Bomb) return false;
            if (!b.BlkTnt && b.Color != TntC) return false; // 方块匠的 TNT（BlkTnt，或颜色 0xe04a3a）
            var s = Tnt(); if (s == null) return false;
            float sz = Mathf.Max(20, b.R * 2.2f), k = sz / 20f, rot = -(b.Born + t) * 160 % 360;
            var bs = s.bounds.size; float w = bs.x * k, h = bs.y * k;
            sp.Put(Art.Soft, b.X, b.Y, sz * 2.4f, sz * 2.4f, new Color(1, .35f, .2f, .22f), 14, 0, true);
            sp.Put(s, b.X, b.Y, w, h, Color.white, 15, rot);
            // 引信头：贴图里在 (1.2, 6.8)·(尺寸/10)，跟着箱子转
            float a = rot * Mathf.Deg2Rad, lx = 2.4f * k, ly = 13.6f * k;
            float fx = b.X + lx * Mathf.Cos(a) - ly * Mathf.Sin(a), fy = b.Y - (lx * Mathf.Sin(a) + ly * Mathf.Cos(a));
            float fl = .8f + .2f * Mathf.Sin(t * 12);
            sp.Put(Art.Soft, fx, fy, 16 * fl, 16 * fl, new Color(1, .7f, .25f, .45f), 16, 0, true);
            sp.Put(Art.Star4, fx, fy, 9 * fl, 9 * fl, new Color(1, .95f, .7f, .95f), 16, t * 300, true);
            return true;
        }

        /// <summary>屏幕层：材料数。GodView.Gui 末尾调用（脚下血条 / 技能条左边）。</summary>
        public static void Gui(Sim S, Func<float, float, Vector2> toDesign)
        {
            if (!Enabled || S == null || toDesign == null) return;
            foreach (var p in S.Players)
            {
                if (!p.Alive || p.Hidden || p.Ch != CharId.BLK) continue;
                var f = toDesign(p.Cx, p.Y + p.H + 6); float x = f.x - 29 - 34, y = f.y - 4; // 技能条宽 58，图标放在它左边
                bool full = p.BlkMat >= 40; var cc = full ? new Color(1, .84f, .3f) : new Color(.55f, .82f, .38f);
                Ui.Rect(new Rect(x - 1, y - 1, 13, 13), new Color(.05f, .04f, .03f, .9f));
                Ui.Rect(new Rect(x, y, 11, 11), cc);
                Ui.Rect(new Rect(x, y, 11, 3), Color.Lerp(cc, Color.white, .45f));
                Ui.Rect(new Rect(x + 8, y + 3, 3, 8), cc * .7f);
                Ui.Text(new Rect(x + 13, y - 7, 30, 24), p.BlkMat.ToString(), Ui.Small, full ? cc : Color.white, 1.5f, new Color(.05f, .04f, .03f, .95f));
            }
        }
    }
}

// 第十六版：傀儡师的画面（纯画面层，只读 Player / Proj，不写 Sim）。
//   叠层标记：被丝线弹打中的人头顶挂一个小木偶 + 10 颗层数珠（数字在 Gui 里画）
//   被附身：傀儡师双手 → 被控者头和双肩三根下垂的发光丝线，被控者紫红描边（WorldView 里换 rim），头顶「被操控 x.x」
//   附身中的傀儡师：半透明 + 粉色残影
//   丝线弹：ProjKind.Wave + Remix（0xff8ad8 普通 / 0xffd0f0 满蓄）画成一根发光的针拖着波动的线
// 光效：alpha 都 ≤ .5，脉动 0.8Hz 正弦，不闪。
using System;
using System.Collections.Generic;
using UnityEngine;
using Brawl.Core;

namespace Brawl.View
{
    public static class PupView
    {
        public static bool Enabled = true;
        static readonly Color Pink = new Color(1, .45f, .82f), PinkL = new Color(1, .88f, .97f);
        const uint ShotC = 0xff8ad8, BigC = 0xffd0f0;

        /// <summary>一条直线（游戏坐标，y 向下），用 Art.Pixel 拉长，叠加混合。</summary>
        public static void Line(SpritePool sp, Vector2 a, Vector2 b, float w, Color c, int order)
        {
            var d = b - a; float len = d.magnitude; if (len < .3f) return;
            sp.Put(Art.Pixel, (a.x + b.x) / 2, (a.y + b.y) / 2, len + w * .5f, w, c, order, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, true);
        }
        /// <summary>下垂的丝线（二次曲线，sag 向下为正）。</summary>
        static void Curve(SpritePool sp, Vector2 a, Vector2 b, float sag, float w, Color c, int order, int n = 8)
        {
            Vector2 m = (a + b) / 2 + new Vector2(0, sag), prev = a;
            for (int i = 1; i <= n; i++) { float u = i / (float)n; var q = (1 - u) * (1 - u) * a + 2 * u * (1 - u) * m + u * u * b; Line(sp, prev, q, w, c, order); prev = q; }
        }
        static Color A(Color c, float a) { c.a = a; return c; }
        static float Pulse(float t) => .5f + .5f * Mathf.Sin(t * Mathf.PI * 2 * .8f); // 0.8Hz

        static Vector2 HeadOf(Player p, out float r)
        {
            Vector2 h, hf, hb; if (CharRig.Anchor(p.Slot, out h, out r, out hf, out hb)) return h;
            r = 10; return new Vector2(p.Cx, p.Y + 8);
        }
        static void HandsOf(Player p, out Vector2 hf, out Vector2 hb)
        {
            Vector2 h; float r; if (CharRig.Anchor(p.Slot, out h, out r, out hf, out hb)) return;
            hf = new Vector2(p.Cx + p.Face * p.W * .6f, p.Y + p.H * .4f); hb = hf - new Vector2(p.Face * 6, -4);
        }

        // 附身残影：记最近的位置
        sealed class Trail { public readonly Vector2[] P = new Vector2[4]; public int N; public float NextT; }
        static readonly Dictionary<int, Trail> trails = new Dictionary<int, Trail>();

        /// <summary>WorldView.DrawPlayer 里、CharRig.Draw 之后调用（分身不调）。</summary>
        public static void Player(SpritePool sp, Sim S, Player p, float cx, float footY, float t, int o)
        {
            if (!Enabled || p == null || !p.Alive) return;
            float hr; var head = HeadOf(p, out hr);
            // ---- 附身中的傀儡师：粉色残影 + 淡光 ----
            if (p.Ch == CharId.PUP && p.PupCtrlT > 0)
            {
                Trail tr; if (!trails.TryGetValue(p.Slot, out tr)) trails[p.Slot] = tr = new Trail();
                if (t >= tr.NextT) { for (int i = tr.P.Length - 1; i > 0; i--) tr.P[i] = tr.P[i - 1]; tr.P[0] = new Vector2(cx, footY); tr.N = Mathf.Min(tr.N + 1, tr.P.Length); tr.NextT = t + .06f; }
                for (int i = 1; i < tr.N; i++) CharRig.Echo(sp, p.Slot, tr.P[i].x - cx, tr.P[i].y - footY + Mathf.Sin(t * 2 + i) * 1.5f, A(Pink, .22f - i * .05f), o - 1);
                sp.Put(Art.Soft, cx, footY - p.H * .55f, p.W * 3.2f, p.H * 2.6f, A(Pink, .12f + .08f * Pulse(t)), o - 1, 0, true);
            }
            else if (trails.ContainsKey(p.Slot)) trails.Remove(p.Slot);

            // ---- 被附身：三根下垂的丝线连到傀儡师手上 ----
            var pb = p.PuppetBy;
            if (pb != null)
            {
                Vector2 hf, hb; HandsOf(pb, out hf, out hb);
                float a = .3f + .15f * Pulse(t), sag = 14 + 6 * Mathf.Sin(t * 1.7f);
                Vector2 sh = new Vector2(p.Cx, p.Y + p.H * .35f), off = new Vector2(p.W * .42f, 0);
                Vector2[] ends = { head + new Vector2(0, -hr * .9f), sh + off, sh - off }; Vector2[] from = { hf, hf, hb };
                for (int i = 0; i < 3; i++)
                {
                    Curve(sp, from[i], ends[i], sag + i * 4, 5, A(Pink, a * .55f), 36);
                    Curve(sp, from[i], ends[i], sag + i * 4, 1.6f, A(PinkL, a + .2f), 36);
                }
                // 被控者头顶一个小十字架虚影（像被人从上面提着）
                float bob = Mathf.Sin(t * 2.2f) * 2, cy = head.y - hr * 2.1f + bob;
                sp.Put(Art.Soft, head.x, cy, 40, 26, A(Pink, .25f), 36, 0, true);
                Line(sp, new Vector2(head.x - 12, cy), new Vector2(head.x + 12, cy), 3, A(PinkL, .5f), 37);
                Line(sp, new Vector2(head.x + 6, cy - 5), new Vector2(head.x + 6, cy + 5), 3, A(PinkL, .5f), 37);
                return;
            }
            // ---- 叠层标记：头顶挂一个小木偶 + 层数珠 ----
            int stk = Mathf.Clamp(p.PupStk, 0, 10);
            if (stk > 0)
            {
                float k = stk / 10f, bob = Mathf.Sin(t * 2.4f + p.Slot) * 1.5f, sway = Mathf.Sin(t * 1.8f + p.Slot) * 10;
                float iy = head.y - hr * 2.0f - 10 + bob;
                sp.Put(Art.Soft, head.x, iy, 26 + 14 * k, 30 + 14 * k, A(Pink, .12f + .3f * k), 36, 0, true);
                Line(sp, new Vector2(head.x - 3, iy - 14), new Vector2(head.x - 3, iy - 4), 1.2f, A(PinkL, .45f), 37); // 吊着木偶的线
                Line(sp, new Vector2(head.x + 3, iy - 14), new Vector2(head.x + 3, iy - 4), 1.2f, A(PinkL, .45f), 37);
                if (CharRig.DollSprite != null) sp.Put(CharRig.DollSprite, head.x, iy, 12, 18, Color.white, 37, sway);
                // 10 颗珠：已经叠上的亮粉，没叠的暗；叠满一半以上整排慢慢呼吸
                float py = iy + 14, glow = stk >= 5 ? .15f * Pulse(t) : 0;
                for (int i = 0; i < 10; i++)
                {
                    float x = head.x + (i - 4.5f) * 5;
                    bool on = i < stk; sp.Put(Art.Dot, x, py, on ? 4.2f : 3, on ? 4.2f : 3, on ? A(Color.Lerp(Pink, PinkL, glow), .95f) : new Color(1, 1, 1, .22f), 37);
                }
            }
        }

        /// <summary>丝线弹：WorldView.DrawProj 开头调用，返回 true 表示已经画了。</summary>
        public static bool Proj(SpritePool sp, Proj b, float t)
        {
            if (!Enabled || b.Kind != ProjKind.Wave || !b.Remix) return false;
            bool mine = b.Owner != null && b.Owner.Ch == CharId.PUP;
            if (!mine && b.Color != ShotC && b.Color != BigC) return false;
            bool big = b.Color == BigC;
            float spd = Mathf.Sqrt(b.Vx * b.Vx + b.Vy * b.Vy); Vector2 d = spd > 1 ? new Vector2(b.Vx / spd, b.Vy / spd) : new Vector2(Mathf.Cos(b.Ang), Mathf.Sin(b.Ang)), n = new Vector2(-d.y, d.x);
            Vector2 tip = new Vector2(b.X, b.Y); float rr = Mathf.Max(4, b.R), nl = big ? 26 : 16, tl = big ? 90 : 55;
            // 光晕
            sp.Put(Art.Soft, tip.x, tip.y, rr * (big ? 6 : 4.5f), rr * (big ? 6 : 4.5f), A(Pink, big ? .45f : .35f), 14, 0, true);
            // 拖在后面的线：往后越来越淡，带一点波动
            int seg = 10; Vector2 prev = tip - d * nl * .5f;
            for (int i = 1; i <= seg; i++)
            {
                float u = i / (float)seg; var q = tip - d * (nl * .5f + tl * u) + n * Mathf.Sin(u * 7 - t * 16) * (big ? 5 : 3) * u;
                Line(sp, prev, q, big ? 2.6f : 1.8f, A(PinkL, .85f * (1 - u)), 15); Line(sp, prev, q, big ? 7 : 5, A(Pink, .3f * (1 - u)), 14); prev = q;
            }
            // 针：亮白针身 + 针尖一点
            Line(sp, tip - d * nl * .5f, tip + d * nl * .5f, big ? 4.5f : 3, A(PinkL, 1), 16);
            Line(sp, tip - d * nl * .5f, tip + d * nl * .5f, big ? 10 : 7, A(Pink, .4f), 15);
            sp.Put(Art.Dot, tip.x + d.x * nl * .5f, tip.y + d.y * nl * .5f, big ? 6 : 4, big ? 6 : 4, Color.white, 16, 0, true);
            if (big) sp.Put(Art.RingThin, tip.x, tip.y, rr * 3.2f, rr * 3.2f, A(PinkL, .4f), 15, t * 200, true); // 满蓄：一圈转动的线环
            return true;
        }

        /// <summary>屏幕层：层数数字、「被操控」倒计时。GodView.Gui 末尾调用。</summary>
        public static void Gui(Sim S, Func<float, float, Vector2> toDesign)
        {
            if (!Enabled || S == null || toDesign == null) return;
            foreach (var p in S.Players)
            {
                if (!p.Alive || p.Hidden) continue;
                float hr; var head = HeadOf(p, out hr);
                if (p.PuppetBy != null)
                {
                    var g = toDesign(head.x, head.y - hr * 2.1f - 14);
                    string txt = "被操控 " + Mathf.Max(0, p.PuppetBy.PupCtrlT).ToString("0.0");
                    Ui.Text(new Rect(g.x - 80, g.y - 14, 160, 26), txt, Ui.SmallC, new Color(1, .7f, .92f), 2, new Color(.25f, .02f, .18f, .95f));
                }
                else if (p.PupStk > 0)
                {
                    var g = toDesign(head.x + 30, head.y - hr * 2.0f - 10);
                    Ui.Text(new Rect(g.x - 4, g.y - 13, 60, 26), "×" + p.PupStk, Ui.Small, p.PupStk >= 10 ? Color.white : new Color(1, .7f, .92f), 2, new Color(.25f, .02f, .18f, .95f));
                }
            }
        }
    }
}

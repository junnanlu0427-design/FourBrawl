// 第十七版：luo 的画面（纯画面层，只读 Player，不写 Sim）。全部原创：不用任何现成作品的瞳纹、家纹或招式外观。
//   瞳术发光：瞳力满 100，或刚用过冥焰 / 幻瞳（LuoAltCd 刚被设上）时，近处那只眼睛亮起红色外环 + 菱形四芒瞳
//   雷闪 / 第 3 下突刺：一帧里横移很远 → 沿路留下 4 个靛蓝残影 + 一道折线雷光，0.4 秒淡出
//   冥焰：LuoFlameT > 0 的人身上一圈黑紫火舌（暗芯 + 紫边），一直往上窜
//   天雷坠：瞳力从满掉到 0 → 从 luo 身边游出一条雷龙（蜿蜒的电光 + 龙头 + 双角）扑向最近的敌人
//   瞳力条：脚下技能条下面一条细条 + 左边一只小眼睛，满了慢慢呼吸
// 光效 alpha ≤ .5，脉动 0.8Hz 正弦，没有频闪。
using System;
using System.Collections.Generic;
using UnityEngine;
using Brawl.Core;

namespace Brawl.View
{
    public static class LuoView
    {
        public static bool Enabled = true;
        static readonly Color Bolt = new Color(.56f, .85f, 1), BoltL = new Color(.85f, .95f, 1), Indigo = new Color(.35f, .42f, .85f), Red = new Color(1, .24f, .35f);
        static readonly Color FlameDark = new Color(.165f, .04f, .29f), FlameViolet = new Color(.48f, .235f, 1);
        static Sprite flame;
        static Sprite Flame() { if (flame == null) flame = CharRig.MakeSprite(RigArt.Flame(20)); return flame; }
        static Color A(Color c, float a) { c.a = a; return c; }
        static float Pulse(float t) => .5f + .5f * Mathf.Sin(t * Mathf.PI * 2 * .8f);

        sealed class St { public float X = float.NaN, Y, AltCd, Energy, EyeT; }
        sealed class Streak { public Vector2 A, B; public float Born; public int Slot; public float[] Jit; }
        sealed class Dragon { public Vector2 A, B; public float Born, Phase; }
        static readonly Dictionary<int, St> st = new Dictionary<int, St>();
        static readonly List<Streak> streaks = new List<Streak>();
        static readonly List<Dragon> dragons = new List<Dragon>();
        static readonly System.Random rng = new System.Random(17);

        /// <summary>WorldView.DrawPlayer 里、CharRig.Draw 之后调用（分身不调）。</summary>
        public static void Player(SpritePool sp, Sim S, Player p, float cx, float footY, float t, int o)
        {
            if (!Enabled || p == null || !p.Alive) return;
            if (p.LuoFlameT > 0) DrawFlames(sp, p, cx, footY, t, o);
            if (p.Ch != CharId.LUO) return;
            St s; if (!st.TryGetValue(p.Slot, out s)) st[p.Slot] = s = new St();
            // ---- 事件：雷闪 / 突刺、冥焰 / 幻瞳、天雷坠 ----
            if (!float.IsNaN(s.X) && Mathf.Abs(cx - s.X) > 90 && Mathf.Abs(footY - s.Y) < 80)
            {
                var j = new float[9]; for (int i = 0; i < j.Length; i++) j[i] = (float)rng.NextDouble() * 2 - 1;
                streaks.Add(new Streak { A = new Vector2(s.X, s.Y), B = new Vector2(cx, footY), Born = t, Slot = p.Slot, Jit = j });
            }
            if (p.LuoAltCd > s.AltCd + 3) s.EyeT = .9f;
            if (s.Energy >= 99 && p.Energy < 10 && S != null)
            {
                Player best = null; float bd = 760;
                foreach (var e in S.Players) if (e != p && e.Alive && !S.Ally(p, e)) { float d = Mathf.Abs(e.Cx - p.Cx) + Mathf.Abs(e.Cy - p.Cy); if (d < bd) { bd = d; best = e; } }
                if (best != null) dragons.Add(new Dragon { A = new Vector2(p.Cx, p.Cy), B = new Vector2(best.Cx, best.Cy), Born = t, Phase = (float)rng.NextDouble() * 6 });
                s.EyeT = .9f;
            }
            float dt = float.IsNaN(s.X) ? 0 : Mathf.Clamp(Time.deltaTime, 0, .1f);
            s.X = cx; s.Y = footY; s.AltCd = p.LuoAltCd; s.Energy = p.Energy; if (s.EyeT > 0) s.EyeT -= dt;
            // ---- 残影 + 雷光 ----
            for (int i = streaks.Count - 1; i >= 0; i--)
            {
                var k = streaks[i]; float u = (t - k.Born) / .4f; if (u >= 1 || u < 0) { streaks.RemoveAt(i); continue; }
                if (k.Slot != p.Slot) continue;
                float fade = 1 - u;
                for (int e = 1; e <= 4; e++) { var q = Vector2.Lerp(k.A, k.B, e / 5f); CharRig.Echo(sp, p.Slot, q.x - cx, q.y - footY, A(Indigo, .3f * fade * (.5f + e * .12f)), o - 1); }
                float hy = -p.H * .5f; Vector2 prev = k.A + new Vector2(0, hy);
                for (int n = 1; n <= k.Jit.Length; n++)
                {
                    float v = n / (float)k.Jit.Length; var q = Vector2.Lerp(k.A, k.B, v) + new Vector2(0, hy + (n < k.Jit.Length ? k.Jit[n - 1] * 10 : 0));
                    PupView.Line(sp, prev, q, 7, A(Bolt, .3f * fade), 36); PupView.Line(sp, prev, q, 2.2f, A(BoltL, .9f * fade), 36); prev = q;
                }
            }
            // ---- 雷龙 ----
            for (int i = dragons.Count - 1; i >= 0; i--) if (!DrawDragon(sp, dragons[i], t)) dragons.RemoveAt(i);
            // ---- 瞳术发光 ----
            float glow = Mathf.Max(p.Energy >= 100 ? .65f + .35f * Pulse(t) : 0, Mathf.Clamp01(s.EyeT / .3f));
            if (glow > .01f)
            {
                Vector2 eye; float r; if (!CharRig.EyeOf(p.Slot, out eye, out r)) { eye = new Vector2(p.Cx + p.Face * p.W * .3f, p.Y + p.H * .2f); r = 2.2f; }
                r = Mathf.Max(r, 2f);
                sp.Put(Art.Soft, eye.x, eye.y, r * 7, r * 7, A(Red, .35f * glow), o + 3, 0, true);
                sp.Put(Art.RingThin, eye.x, eye.y, r * 2.4f, r * 2.4f, A(Red, .95f * glow), o + 3, 0);
                sp.Put(Art.Star4, eye.x, eye.y, r * 1.6f, r * 1.6f, A(new Color(1, .88f, .92f), glow), o + 3, 45, true); // 菱形四芒瞳（不转）
                if (p.Energy >= 100) PupView.Line(sp, eye + new Vector2(p.Face * r, 0), eye + new Vector2(p.Face * r * 5, r * .6f), 1.4f, A(Red, .35f * glow), o + 3); // 眼角一缕红光
            }
        }

        static void DrawFlames(SpritePool sp, Player p, float cx, float footY, float t, int o)
        {
            var fs = Flame(); float k = Mathf.Clamp01(p.LuoFlameT / .5f), w = p.W, h = p.H;
            sp.Put(Art.Soft, cx, footY - h * .45f, w * 2.6f, h * 2.2f, A(FlameViolet, .18f * k), o - 1, 0, true);
            for (int i = 0; i < 7; i++)
            {
                float u = Mathf.Repeat(t * 1.3f + i / 7f, 1), x = cx + (i - 3) * w * .16f + Mathf.Sin(t * 3 + i * 1.7f) * 3;
                float y = footY - h * (.1f + .95f * u), sz = (16 + (i % 3) * 3) * (1 - .55f * u) * Mathf.Max(.5f, w / 28f);
                float wob = Mathf.Sin(t * 5 + i) * 10;
                sp.Put(fs, x, y, sz * .8f, sz * 1.2f, A(FlameViolet, .45f * (1 - u) * k), o + 2, wob, true);   // 紫边
                sp.Put(fs, x, y + sz * .08f, sz * .5f, sz * .8f, A(FlameDark, .8f * (1 - u) * k), o + 2, wob);    // 暗芯
            }
        }

        /// <summary>雷龙：0.45 秒从 A 游到 B（身子是一串越往后越细的电光），之后 0.35 秒淡出。返回 false 表示结束。</summary>
        static bool DrawDragon(SpritePool sp, Dragon d, float t)
        {
            float age = t - d.Born; if (age > .8f || age < 0) return false;
            float head = Mathf.Clamp01(age / .45f), fade = age < .45f ? 1 : 1 - (age - .45f) / .35f; head = 1 - (1 - head) * (1 - head);
            Vector2 dir = d.B - d.A; float len = Mathf.Max(1, dir.magnitude); Vector2 n = new Vector2(-dir.y, dir.x) / len;
            Func<float, Vector2> P = u => d.A + dir * u + n * (Mathf.Sin(u * Mathf.PI * 3 + d.Phase) * 30 * Mathf.Sin(u * Mathf.PI)) + new Vector2(0, -Mathf.Sin(u * Mathf.PI) * 60);
            int seg = 22; float tail = Mathf.Max(0, head - .75f); Vector2 prev = P(tail);
            for (int i = 1; i <= seg; i++)
            {
                float u = Mathf.Lerp(tail, head, i / (float)seg), th = Mathf.Lerp(2, 11, i / (float)seg); var q = P(u);
                PupView.Line(sp, prev, q, th * 2.2f, new Color(.42f, .55f, 1, .32f * fade), 37);
                PupView.Line(sp, prev, q, th * .55f, A(BoltL, .95f * fade), 37); prev = q;
            }
            Vector2 hp = P(head), hd = (hp - P(Mathf.Max(0, head - .03f))).normalized; if (hd.sqrMagnitude < .01f) hd = dir / len;
            Vector2 hn = new Vector2(-hd.y, hd.x);
            sp.Put(Art.Soft, hp.x, hp.y, 60, 60, new Color(.5f, .7f, 1, .45f * fade), 37, 0, true);
            PupView.Line(sp, hp - hd * 6 + hn * 4, hp - hd * 20 + hn * 13, 2.4f, A(BoltL, .9f * fade), 37); // 双角
            PupView.Line(sp, hp - hd * 6 - hn * 4, hp - hd * 20 - hn * 13, 2.4f, A(BoltL, .9f * fade), 37);
            PupView.Line(sp, hp + hd * 2 - hn * 5, hp + hd * 14 - hn * 9, 1.6f, A(Bolt, .7f * fade), 37); // 龙须
            sp.Put(Art.Dot, hp.x + hn.x * 3, hp.y + hn.y * 3, 4, 4, A(Color.white, fade), 37, 0, true);
            return true;
        }

        /// <summary>屏幕层：瞳力条。GodView.Gui 末尾调用。</summary>
        public static void Gui(Sim S, Func<float, float, Vector2> toDesign)
        {
            if (!Enabled || S == null || toDesign == null) return;
            float T = Time.unscaledTime;
            foreach (var p in S.Players)
            {
                if (!p.Alive || p.Hidden || p.Ch != CharId.LUO) continue;
                var f = toDesign(p.Cx, p.Y + p.H + 6); float k = Mathf.Clamp01(p.Energy / 100f); bool full = k >= 1;
                float x = f.x - 29, y = f.y + 13; // 技能条（宽 58）正下方
                Ui.Rect(new Rect(x - 1, y - 1, 60, 5), new Color(0, 0, 0, .75f));
                var bc = full ? Color.Lerp(new Color(1, .3f, .4f), new Color(1, .75f, .8f), Pulse(T) * .6f) : new Color(.75f, .3f, .55f);
                Ui.Rect(new Rect(x, y, 58 * k, 3), bc);
                // 左边一只小眼睛：眼白 + 瞳孔，满了变红并带一圈淡光
                float ex = x - 12, ey = y + 1;
                if (full) Ui.Sprite(new Rect(ex - 9, ey - 9, 18, 18), Art.Soft, new Color(1, .25f, .35f, .25f + .2f * Pulse(T)));
                Ui.Rect(new Rect(ex - 5, ey - 2, 10, 4), new Color(.05f, .05f, .1f, .9f));
                Ui.Rect(new Rect(ex - 4, ey - 1, 8, 2), full ? new Color(1, .85f, .88f) : new Color(.85f, .87f, .95f));
                Ui.Rect(new Rect(ex - 1.5f, ey - 2, 3, 4), full ? new Color(1, .2f, .3f) : new Color(.3f, .35f, .7f));
            }
        }
    }
}

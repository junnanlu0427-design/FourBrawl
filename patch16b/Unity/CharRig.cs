// 第十四版：角色造型（Unity 侧）。把 CharRigCore 画好的部件做成 Sprite，在 WorldView.DrawPlayer 里按骨骼姿势画出来。
// 接入（见 handoff/接入说明.md）：
//   Art.Init 末尾        → CharRig.Init()（生成部件，并把 Art.Body / BodyWhite / GodBody / GodWhite 换成新造型的静态图，旧的描边 / 残影 / 幽灵 / 泥人都会跟着变）
//   WorldView.DrawPlayer → 画身体那几行换成 CharRig.Draw(...)
//   WorldView 透视层      → CharRig.Overlays(sp)
//   ViewPolish.CharIcon  → CharRig.Portrait(c)（选人卡、图鉴、详情页、HUD 头像都走这里）
// 纯画面层：只读 Player，不写任何 Sim 字段。
using System;
using System.Collections.Generic;
using UnityEngine;
using Brawl.Core;

namespace Brawl.View
{
    public static class CharRig
    {
        /// <summary>总开关：关掉就回到第十三版的圆形身体。</summary>
        public static bool Enabled = true;
        static bool ready;
        static readonly RigParts[] parts = new RigParts[RigLooks.COUNT];
        static readonly Sprite[][] fill = new Sprite[RigLooks.COUNT][], sil = new Sprite[RigLooks.COUNT][];
        static readonly Sprite[] portraits = new Sprite[RigLooks.COUNT];
        static readonly List<RigDraw> list = new List<RigDraw>();

        // ================= 初始化 =================
        public static void Init()
        {
            if (ready) return; ready = true;
            for (int i = 0; i < RigLooks.COUNT; i++) Ensure(i);
            // 静态图：脚底对齐碰撞盒底边、图中心 = 碰撞盒中心（和旧贴图一样的摆法，旧代码里所有用 Body/BodyWhite 的地方不用改）
            for (int i = 0; i < Defs.Chars.Length && i < Art.Body.Length; i++) { Sprite b, w; BakeBody(LookOf((CharId)i, false), (CharId)i, out b, out w); if (b != null) { Art.Body[i] = b; Art.BodyWhite[i] = w; } } // 第十六版：含傀儡师
            if (parts[RigLooks.PUP] != null && parts[RigLooks.PUP].Doll != null) { DollSprite = ToSprite(parts[RigLooks.PUP].Doll); DollSil = ToSprite(parts[RigLooks.PUP].DollSil); }
            { Sprite b, w; BakeBody(RigLooks.GOD, CharId.CCLD, out b, out w); if (b != null) { Art.GodBody = b; Art.GodWhite = w; } }
        }
        static int LookOf(CharId c, bool god) => god && c == CharId.CCLD ? RigLooks.GOD : c == CharId.PUP ? RigLooks.PUP : c == CharId.BLK ? RigLooks.BLK : c == CharId.LUO ? RigLooks.LUO : Mathf.Clamp((int)c, 0, 14);
        static CharId CharOf(int look) => look == RigLooks.GOD ? CharId.CCLD : look == RigLooks.PUP ? CharId.PUP : look == RigLooks.BLK ? CharId.BLK : look == RigLooks.LUO ? CharId.LUO : (CharId)look;
        /// <summary>傀儡师的小木偶（叠层标记也用它）。</summary>
        public static Sprite DollSprite, DollSil;
        static RigParts Ensure(int look)
        {
            if (parts[look] != null) return parts[look];
            var def = Defs.Char(CharOf(look));
            var P = RigArt.Build(RigLooks.Get(look), def.W, def.H); parts[look] = P;
            fill[look] = new Sprite[RP.Count]; sil[look] = new Sprite[RP.Count];
            for (int k = 0; k < RP.Count; k++) { fill[look][k] = ToSprite(P.Fill[k]); sil[look][k] = ToSprite(P.Sil[k]); }
            if (P.Tools != null) // 方块匠：5 档镐 / 胸甲
            {
                blkTool = new Sprite[5]; blkToolSil = new Sprite[5]; blkArmor = new Sprite[5]; blkArmorSil = new Sprite[5];
                for (int t = 1; t < 5; t++) { blkTool[t] = ToSprite(P.Tools[t]); blkToolSil[t] = ToSprite(P.ToolSil[t]); blkArmor[t] = ToSprite(P.Armor[t]); blkArmorSil[t] = ToSprite(P.ArmorSil[t]); }
            }
            return P;
        }
        static Sprite[] blkTool, blkToolSil, blkArmor, blkArmorSil;
        static Sprite Var(int part, int v, bool silh, Sprite[] F, Sprite[] W)
        {
            if (v > 0 && part == RP.Weapon && blkTool != null) return (silh ? blkToolSil : blkTool)[Mathf.Clamp(v, 1, 4)];
            if (v > 0 && part == RP.Extra && blkArmor != null) return (silh ? blkArmorSil : blkArmor)[Mathf.Clamp(v, 1, 4)];
            return silh ? W[part] : F[part];
        }
        /// <summary>把代码画的图做成 Sprite（BlkView 的 TNT 也用）。</summary>
        public static Sprite MakeSprite(RBitmap b) => ToSprite(b);
        static Sprite ToSprite(RBitmap b)
        {
            if (b == null) return null;
            var t = new Texture2D(b.W, b.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[b.W * b.H];
            for (int k = 0; k < px.Length; k++) px[k] = new Color32((byte)(255 * Mathf.Clamp01(b.P[k * 4])), (byte)(255 * Mathf.Clamp01(b.P[k * 4 + 1])), (byte)(255 * Mathf.Clamp01(b.P[k * 4 + 2])), (byte)(255 * Mathf.Clamp01(b.P[k * 4 + 3])));
            t.SetPixels32(px); t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, b.W, b.H), new Vector2(.5f, .5f), b.Ppu, 0, SpriteMeshType.FullRect);
        }
        static RigIn Idle() => new RigIn { T = .3f, Swing = -1, Cast = -1, Ground = true };
        static void BakeBody(int look, CharId def, out Sprite body, out Sprite white)
        {
            var P = Ensure(look); var d = Defs.Char(def);
            RigPose.Build(P, Idle(), list); float x0, y0, x1, y1; RigPose.Bounds(P, list, out x0, out y0, out x1, out y1);
            float hw = Mathf.Max(-x0, x1) + 1, top = y1 + 1, cy = d.H / 2f, hh = Mathf.Max(top - cy, cy + 1);
            var b = RigPose.Bake(P, list, 0, cy, hw * 2, hh * 2, 4); var w = RigPose.Bake(P, list, 0, cy, hw * 2, hh * 2, 4, true);
            body = ToSprite(b); white = ToSprite(w);
        }

        /// <summary>选人卡 / 图鉴 / 详情页 / HUD 用的半身像（头 + 上半身 + 武器）。</summary>
        public static Sprite Portrait(CharId c)
        {
            Init(); int look = LookOf(c, false); if (portraits[look] != null) return portraits[look];
            var P = Ensure(look); var s = Idle(); s.T = 0; RigPose.Build(P, s, list);
            float x0, y0, x1, y1; RigPose.Bounds(P, list, out x0, out y0, out x1, out y1);
            float hipY = P.FootH * .55f + (P.LegU + P.LegF) * .9f, bottom = hipY + P.TorsoH * .05f, size = (y1 - bottom) * 1.04f;
            float cx = Mathf.Clamp(0, x0 + size / 2, x1 - size / 2) + P.HeadR * .1f;
            portraits[look] = ToSprite(RigPose.Bake(P, list, cx, bottom + size / 2, size, size, Mathf.Max(6, 160f / size)));
            return portraits[look];
        }

        // ================= 每个人的动画状态 =================
        sealed class St { public float LastT = -1, Run, LastSwing, SwingMax = .16f, CastT, LastSkCd, HurtT; public bool LastFlash; public int Step, LastCombo = -1; }
        static readonly Dictionary<int, St> states = new Dictionary<int, St>();
        static St Get(Player p) { St s; if (!states.TryGetValue(p.Slot, out s)) states[p.Slot] = s = new St { LastSkCd = p.SkCd }; return s; }

        static RigIn Input(Player p, int f, float t, bool isClone)
        {
            var st = Get(p);
            if (!isClone)
            {
                float dt = st.LastT < 0 ? 0 : Mathf.Clamp(t - st.LastT, 0, .1f); st.LastT = t;
                st.Run += dt * Mathf.Abs(p.Vx) * .045f;
                if (p.Swing > st.LastSwing + .005f) { st.SwingMax = Mathf.Max(.05f, p.Swing); st.Step++; }
                st.LastSwing = p.Swing;
                if (p.SkCd > st.LastSkCd + .25f) st.CastT = .45f;
                st.LastSkCd = p.SkCd; if (st.CastT > 0) st.CastT -= dt;
                bool fl = p.Flash > 0; if (fl && !st.LastFlash) st.HurtT = .32f; st.LastFlash = fl; if (st.HurtT > 0) st.HurtT -= dt;
            }
            var s = new RigIn { T = t + p.Slot * 1.7f, Vx = p.Vx * f, Vy = -p.Vy, Ground = p.OnGround, Run = st.Run, Swing = -1, Cast = -1, Hue = p.Hue };
            if (p.Swing > 0) { s.Swing = Mathf.Clamp01(1 - p.Swing / st.SwingMax); s.Step = p.Ch == CharId.KAI || p.Ch == CharId.KAI2 ? p.ComboN : st.Step; }
            if (p.Ch == CharId.CCLD2 && p.Divine && p.Swing > 0) s.Combo = Mathf.Clamp(p.Combo3, 1, 5);
            if (st.CastT > 0) s.Cast = 1 - st.CastT / .45f;
            if (st.HurtT > 0) s.Hurt = st.HurtT / .32f;
            s.Stun = p.Stun > 0 || p.Daze > 0;
            if (p.WallDir != 0 && !p.OnGround && p.Vy > 0) s.Wall = p.WallDir * f;
            s.Float = p.Ch == CharId.CCLD2 && p.Divine && !p.OnGround;
            if ((p.Ch == CharId.DVD || p.Ch == CharId.DVD2 || p.Ch == CharId.DZY2) && s.Swing > .45f) s.HideWeapon = true; // 扔出去了
            if (p.Ch == CharId.DVD2 && p.Ammo <= 0) s.HideWeapon = true;
            if (p.Ch == CharId.LUO && p.Swing > 0) s.Step = Mathf.Max(1, p.Combo3); // 第十七版：luo 三连读 Combo3
            if (p.Ch == CharId.BLK) { s.Gear = true; s.Tool = p.BlkTool; s.Armor = p.BlkArmor; } // 第十六版：方块匠的镐 / 甲档位
            if (p.Ch == CharId.PUP) { s.Charge = Mathf.Clamp01(p.PupChg); s.HideDoll = p.PupCtrlT > 0; } // 第十六版：傀儡师蓄力 / 附身
            return s;
        }

        // ================= 画 =================
        struct Drawn { public Sprite S, W; public float X, Y, Wd, Ht, Rot; public bool Flip, Back; public Color C; }
        sealed class Cache { public readonly List<Drawn> L = new List<Drawn>(); public int Frame = -1; public Vector2 Head, HandF, HandB, Eye; public float HeadR, EyeR; }
        /// <summary>这一帧近处那只眼睛画在哪（luo 瞳术发光用）。</summary>
        public static bool EyeOf(int slot, out Vector2 eye, out float r)
        {
            Cache c; eye = default; r = 0;
            if (!Enabled || !caches.TryGetValue(slot, out c) || c.Frame != Time.frameCount) return false;
            eye = c.Eye; r = c.EyeR; return true;
        }
        /// <summary>这一帧这个人画在哪：头中心、头半径、前手、后手（游戏坐标）。PupView 拉丝线用。</summary>
        public static bool Anchor(int slot, out Vector2 head, out float headR, out Vector2 handF, out Vector2 handB)
        {
            Cache c; head = handF = handB = default; headR = 0;
            if (!Enabled || !caches.TryGetValue(slot, out c) || c.Frame != Time.frameCount) return false;
            head = c.Head; headR = c.HeadR; handF = c.HandF; handB = c.HandB; return true;
        }
        /// <summary>残影：把这一帧的造型用剪影在 (dx,dy) 偏移处再画一遍（傀儡师附身虚化时用）。</summary>
        public static void Echo(SpritePool sp, int slot, float dx, float dy, Color c, int order)
        {
            Cache cc; if (!Enabled || !caches.TryGetValue(slot, out cc) || cc.Frame != Time.frameCount) return;
            foreach (var d in cc.L) if (d.W != null) { var r = sp.Put(d.W, d.X + dx, d.Y + dy, d.Wd, d.Ht, c, order, d.Rot, true); r.flipX = d.Flip; }
        }
        static readonly Dictionary<int, Cache> caches = new Dictionary<int, Cache>();

        /// <summary>
        /// 画一个人（代替旧的「描边 + 身体贴图」）。cx/footY：脚底中心（游戏坐标），f：朝向，sx/sy：挤压拉伸，rot：整体旋转（Unity 角度，和旧代码同一个值），
        /// o：这个人的排序基准（描边画在 o，身体画在 o+1，挨打白闪在 o+2），tint：整体乘色（冰冻 / 闪烁透明），rim：外圈描边色。
        /// </summary>
        public static void Draw(SpritePool sp, Player p, bool isClone, float cx, float footY, int f, float sx, float sy, float rot, float t, int o, Color tint, Color rim, float rimPx, bool flash, bool boss)
        {
            Init();
            bool god = p.God && p.Ch == CharId.CCLD; int look = LookOf(p.Ch, god); var P = Ensure(look);
            var s = Input(p, f, t, isClone);
            RigPose.Build(P, s, list);
            var def = Defs.Char(god ? CharId.CCLD : p.Ch);
            float k = Mathf.Sqrt(Mathf.Max(1, p.W * p.H) / Mathf.Max(1, def.W * def.H)); // 巨大化、Boss 都按碰撞盒整体放大
            if (p.Ch == CharId.CCLD2 && p.Divine) k *= 1.35f;
            float rr = rot * f, ca = Mathf.Cos(rr * Mathf.Deg2Rad), sa = Mathf.Sin(rr * Mathf.Deg2Rad), pivY = def.H * .5f;
            bool deity = p.Ch == CharId.CCLD2 && p.Divine;
            Color warm = deity ? new Color(1, .97f, .88f, 1) : Color.white;
            Cache cache = null;
            if (!isClone) { if (!caches.TryGetValue(p.Slot, out cache)) caches[p.Slot] = cache = new Cache(); cache.L.Clear(); cache.Frame = Time.frameCount; }
            var F = fill[look]; var W = sil[look];
            float z = 0; Vector2 head = new Vector2(cx, footY - P.HeadR * 3); float headR = P.HeadR * k;
            foreach (var d in list)
            {
                var spr = Var(d.Part, d.Var, false, F, W); if (spr == null) continue; var sl = Var(d.Part, d.Var, true, F, W);
                float rx = d.X, ry = d.Y - pivY; float qx = rx * ca - ry * sa, qy = rx * sa + ry * ca + pivY; // 整体旋转（绕身体中心）
                float gx = cx + f * qx * k * sx, gy = footY - qy * k * sy, w = d.W * k * sx, h = d.H * k * sy;
                float ur = f > 0 ? d.Rot + rot : -d.Rot + rot; bool flip = f < 0;
                Color c = (d.Back ? new Color(.8f, .8f, .86f, 1) : Color.white) * tint * warm;
                if (look == 0 && d.Part == RP.Weapon) c *= RigPose.HueTint(p.Hue);
                // 外圈描边（玩家颜色）
                if (rim.a > 0 && sl != null) { var e = sp.Put(sl, gx, gy, w + rimPx * 2, h + rimPx * 2, rim, o, ur); e.flipX = flip; }
                var r = sp.Put(spr, gx, gy, w, h, c, o + 1, ur); r.flipX = flip;
                z -= .01f; var lp = r.transform.localPosition; lp.z = z; r.transform.localPosition = lp; // 同一排序层里按 z 分前后
                if (flash && sl != null) { var wr = sp.Put(sl, gx, gy, w, h, new Color(1, 1, 1, boss ? .28f : .7f), o + 2, ur); wr.flipX = flip; }
                if (cache != null) cache.L.Add(new Drawn { S = spr, W = sl, X = gx, Y = gy, Wd = w, Ht = h, Rot = ur, Flip = flip, Back = d.Back, C = c });
                if (d.Part == RP.Head || d.Part == RP.HeadHurt) head = new Vector2(gx, gy);
            }
            Func<Vector2, Vector2> Map = q => { float rx = q.x, ry = q.y - pivY; float qx = rx * ca - ry * sa, qy = rx * sa + ry * ca + pivY; return new Vector2(cx + f * qx * k * sx, footY - qy * k * sy); };
            if (cache != null) { cache.Head = head; cache.HeadR = headR; cache.HandF = Map(RigPose.OutHandF); cache.HandB = Map(RigPose.OutHandB); cache.Eye = Map(RigPose.OutEye); cache.EyeR = RigPose.OutEyeR * k; }
            if (look == RigLooks.PUP) DrawPup(sp, P, s, Map, f, rot, k, o, z, tint, rim, rimPx, flash);
            if (boss)
            {   // Boss：头顶一顶暗红金边小皇冠（慢慢起伏）
                float bob = Mathf.Sin(t * 1.8f) * 1.5f * k;
                sp.Put(Art.Soft, head.x, head.y - headR * 1.25f + bob, headR * 2.2f, headR * 1.4f, new Color(.9f, .15f, .1f, .3f), o + 3, 0, true);
                sp.Put(Art.Crown, head.x + f * headR * .1f, head.y - headR * 1.2f + bob, headR * 1.3f, headR * .95f, new Color(1, .55f, .45f, 1), o + 3, -f * 8);
            }
        }

        // ================= 傀儡师：小木偶 + 三根发光丝线 + 蓄力时手上的光 =================
        static readonly Vector2[] pupLines = new Vector2[6];
        static void DrawPup(SpritePool sp, RigParts P, RigIn s, Func<Vector2, Vector2> Map, int f, float rot, float k, int o, float z, Color tint, Color rim, float rimPx, bool flash)
        {
            Vector2 dp; float dr; float chg = Mathf.Clamp01(s.Charge);
            Vector2 hand = Map(RigPose.OutHandF);
            if (chg > 0) // 蓄力：手上一团粉光，越蓄越大越亮（平滑变化，不闪）
            {
                float g = 8 + 16 * chg;
                sp.Put(Art.Soft, hand.x, hand.y, g * 2.2f * k, g * 2.2f * k, new Color(1, .45f, .82f, .18f + .27f * chg), o + 2, 0, true);
                sp.Put(Art.Star4, hand.x, hand.y, g * k, g * k, new Color(1, .85f, .96f, .25f + .25f * chg), o + 2, s.T * 40, true);
            }
            if (!RigPose.Pup(P, pupLines, out dp, out dr) || DollSprite == null) return;
            float glow = .3f + .2f * chg;
            for (int i = 0; i < 6; i += 2)
            {
                Vector2 a = Map(pupLines[i]), b = Map(pupLines[i + 1]);
                PupView.Line(sp, a, b, (2.6f + 2.4f * chg) * k, new Color(1, .45f, .82f, glow * .6f), o + 2);
                PupView.Line(sp, a, b, (.9f + .5f * chg) * k, new Color(1, .88f, .97f, .5f + .4f * chg), o + 2);
            }
            var c = Map(dp); float w = P.Doll.WW * k, h = P.Doll.WH * k, ur = f > 0 ? dr + rot : -dr + rot;
            if (rim.a > 0 && DollSil != null) { var e = sp.Put(DollSil, c.x, c.y, w + rimPx * 2, h + rimPx * 2, rim, o, ur); e.flipX = f < 0; }
            var r = sp.Put(DollSprite, c.x, c.y, w, h, tint, o + 1, ur); r.flipX = f < 0; var lp = r.transform.localPosition; lp.z = z - .01f; r.transform.localPosition = lp;
            if (flash && DollSil != null) { var wr = sp.Put(DollSil, c.x, c.y, w, h, new Color(1, 1, 1, .7f), o + 2, ur); wr.flipX = f < 0; }
        }

        /// <summary>透视层（排序 38）：把这一帧画过的人用半透明再盖一层，被特效挡住时也看得见人。</summary>
        public static void Overlays(SpritePool sp, float alpha = .38f)
        {
            if (!Enabled) return;
            foreach (var kv in caches)
            {
                var c = kv.Value; if (c.Frame != Time.frameCount) continue; float z = 0;
                foreach (var d in c.L) { if (d.Back) continue; var col = d.C; col.a *= alpha; var r = sp.Put(d.S, d.X, d.Y, d.Wd, d.Ht, col, 38, d.Rot); r.flipX = d.Flip; z -= .01f; var lp = r.transform.localPosition; lp.z = z; r.transform.localPosition = lp; }
            }
        }

        /// <summary>把某个人这一帧的造型在更高的排序上原样再画一遍（GodView 神化时用：本体压在光效上面，外面一圈深色边）。</summary>
        public static bool Redraw(SpritePool sp, int slot, int edgeOrder, Color edge, float edgePx, int bodyOrder, Color mul)
        {
            Cache c; if (!Enabled || !caches.TryGetValue(slot, out c) || c.Frame != Time.frameCount || c.L.Count == 0) return false;
            if (edge.a > 0) foreach (var d in c.L) if (d.W != null) { var e = sp.Put(d.W, d.X, d.Y, d.Wd + edgePx * 2, d.Ht + edgePx * 2, edge, edgeOrder, d.Rot); e.flipX = d.Flip; }
            float z = 0;
            foreach (var d in c.L) { var r = sp.Put(d.S, d.X, d.Y, d.Wd, d.Ht, d.C * mul, bodyOrder, d.Rot); r.flipX = d.Flip; z -= .01f; var lp = r.transform.localPosition; lp.z = z; r.transform.localPosition = lp; }
            return true;
        }
    }
}

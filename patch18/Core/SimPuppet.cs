// 第十六版：新原版角色「傀儡师」（evan 设计）。
// 普攻丝线弹伤害低，命中叠层；长按蓄力射大的（更快、层数更多）。技能：附身层数最多的敌人，自己虚化，
// 按键改为操控对方，时间随层数延长；结束时按层数结算伤害，场上只剩他一个敌人时伤害更高。
using System;
using System.Collections.Generic;
using static Brawl.Core.Defs;

namespace Brawl.Core
{
    public partial class Sim
    {
        public const int PUP_NEED = 3, PUP_MAX = 10;
        public const float PUP_CHARGE = 1f, PUP_DECAY = 6f;

        /// <summary>输入改写：傀儡师附身时自己站着不动、按键交给被控者；被控者的按键来自傀儡师。</summary>
        PInput PupInput(Player p, PInput inp, float dt)
        {
            if (p.Ch == CharId.PUP && p.PupCtrlT > 0) { p.PupInp = inp; return default; }
            var c = p.PuppetBy;
            if (c != null)
            {
                if (c.Kind == SlotMode.Cpu)
                {   // 电脑傀儡师：有别的敌人就让被控者去打别人（不会打傀儡师）；没有就把他往远离自己的方向带、乱跳乱放技能浪费冷却
                    foreach (var e in Enemies(c)) if (e != p) return Think(p, dt);
                    var q = default(PInput); float dir = p.Cx >= c.Cx ? 1 : -1; if (p.Cx < 80 || p.Cx > W - 80) dir = -dir;
                    if (dir > 0) q.R = true; else q.L = true; q.S = p.SkCd <= 0; return q;
                }
                return c.PupInp;
            }
            return inp;
        }
        /// <summary>傀儡师的普攻：按住蓄力，松开发射。返回 true 表示这一帧已经处理（不走普通攻击）。</summary>
        bool PupAttack(Player p, PInput inp, float dt)
        {
            if (p.Ch != CharId.PUP) return false;
            if (p.PupCtrlT > 0) return true;
            if (inp.A && p.AtkCd <= 0) { p.PupChg = Math.Min(PUP_CHARGE, p.PupChg + dt); return true; }
            if (!inp.A && p.PupChg > 0)
            {
                float k = Clamp((p.PupChg - .25f) / (PUP_CHARGE - .25f), 0, 1); p.PupChg = 0;
                AimVec(p, inp, out float ax, out float ay);
                var b = Shoot(p, ax, ay, 820 + 760 * k, 7 + 7 * k, (float)Math.Round(7 + 10 * k), ProjKind.Wave);
                b.Life = .9f; b.Hh = 10 + 12 * k; b.Ang = (float)Math.Atan2(ay, ax); b.Remix = true; b.Color = k > .95f ? 0xffd0f0u : 0xff8ad8u;
                b.PupStk = 1 + (int)Math.Round(3 * k); b.Dig = 4;
                if (k > .95f) { b.Pierce = true; b.HitSet = new HashSet<Player>(); Text(p.Cx, p.Y - 26, "满蓄!", 0xffd0f0u, false); }
                p.AtkCd = .36f; p.Swing = .14f; Sound(k > .5f ? Sfx.Wave : Sfx.Shoot, 6);
                return true;
            }
            return true;
        }
        /// <summary>丝线弹命中：给目标叠层。</summary>
        void PupOnHit(Proj b, Player t)
        {
            if (b.PupStk <= 0 || b.Owner == null || b.Owner.Ch != CharId.PUP || !t.Alive) return;
            if (t.PupOwner != b.Owner) { t.PupOwner = b.Owner; t.PupStk = 0; }
            t.PupStk = Math.Min(PUP_MAX, t.PupStk + b.PupStk); t.PupStkT = PUP_DECAY;
            Text(t.Cx, t.Y - 30, "丝线 ×" + t.PupStk, 0xff8ad8u, false);
            if (t.PupStk >= PUP_NEED) Ring(t.Cx, t.Cy, 6, 40, 0xff8ad8u, .25f, 4);
        }
        /// <summary>技能：附身。</summary>
        void PupSkill(Player p)
        {
            if (p.PupCtrlT > 0) { p.SkCd = 0; return; }
            Player best = null;
            foreach (var e in Enemies(p))
                if (e.PupOwner == p && e.PupStk >= PUP_NEED && e.PuppetBy == null && Hypot(e.Cx - p.Cx, e.Cy - p.Cy) < 1000 && (best == null || e.PupStk > best.PupStk)) best = e;
            if (best == null) { p.SkCd = .4f; Text(p.Cx, p.Y - 30, "层数不足（要 " + PUP_NEED + " 层）", 0xffb0d0u, false); return; }
            float T = (.8f + .35f * best.PupStk) * (IsBoss(best) ? .5f : 1);
            p.PupCtrlT = T; p.PupVictim = best; p.Inv = Math.Max(p.Inv, T + .1f); p.PupInp = default;
            best.PuppetBy = p; p.SkCd = p.C.SkCd + T;
            Zap(p.Cx, p.Cy, best.Cx, best.Cy, 0xff8ad8u, 2); Ring(best.Cx, best.Cy, 10, 90, 0xff8ad8u, .4f, 8); Sound(Sfx.Clone, 1);
            Text(best.Cx, best.Y - 50, "被 附 身 !", 0xff8ad8u, true); Text(p.Cx, p.Y - 40, "虚化", 0xffd0f0u, false);
        }
        void PupRelease(Player p, bool settle)
        {
            var v = p.PupVictim; p.PupVictim = null; p.PupCtrlT = 0; p.Inv = Math.Min(p.Inv, .4f);
            if (v == null) return; v.PuppetBy = null;
            if (!settle || !v.Alive) { v.PupStk = 0; return; }
            int others = 0; foreach (var e in Enemies(p)) if (e != v) others++;
            float dmg = 5 * v.PupStk * (others == 0 ? 1.8f : 1); v.PupStk = 0; v.Stun = Math.Max(v.Stun, .3f);
            Zap(p.Cx, p.Cy, v.Cx, v.Cy, 0xffd0f0u, 2); Ring(v.Cx, v.Cy, 10, 120, 0xff8ad8u, .45f, 10); Shake(8);
            Text(v.Cx, v.Y - 56, others == 0 ? "断 线 · 终 演 !" : "断 线 !", 0xff8ad8u, true);
            Damage(v, (float)Math.Round(dmg), p, Sign(v.Cx - p.Cx == 0 ? 1 : v.Cx - p.Cx) * 300, -380);
        }
        void UpdatePuppet(float dt)
        {
            foreach (var p in new List<Player>(Players))
            {
                UpdateLuo(p, dt); // 第十七版：luo 的冷却 / 瞳力 / 冥焰也在这里走
                if (p.PupStk > 0 && p.PuppetBy == null) { p.PupStkT -= dt; if (p.PupStkT <= 0) { p.PupStk--; p.PupStkT = 1; if (p.PupStk == 0) p.PupOwner = null; } }
                if (p.Ch != CharId.PUP || p.PupVictim == null) continue;
                var v = p.PupVictim;
                if (!p.Alive || !v.Alive) { PupRelease(p, false); continue; }
                p.PupCtrlT -= dt; p.Vx *= .8f;
                if (Rng.NextDouble() < .3) Zap(p.Cx, p.Cy - 10, v.Cx, v.Y, 0xff8ad8u, 1);
                if (p.PupCtrlT <= 0) PupRelease(p, true);
            }
        }
        /// <summary>电脑傀儡师：蓄力看距离，层数够了就附身。</summary>
        void ThinkPup(Player p, Player t, float ad, float dy, ref bool a, ref bool s)
        {
            if (p.Ch != CharId.PUP) return;
            if (p.PupChg > 0) { float want = ad > 420 ? .95f : ad > 250 ? .45f : .02f; a = p.PupChg < want; }
            else a = ad < 750 && Math.Abs(dy) < 220;
            s = false;
            foreach (var e in Enemies(p)) if (e.PupOwner == p && e.PupStk >= 4 && Hypot(e.Cx - p.Cx, e.Cy - p.Cy) < 900) s = true;
        }
    }
}

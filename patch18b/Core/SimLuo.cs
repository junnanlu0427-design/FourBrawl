// 第十七版：新原版角色「luo」（evan：照那种忍者剑士的感觉做；名字、造型、招式名都是原创）。
// 快剑三连（第 3 下带雷光突进）；技能 = 雷闪突刺（穿过一排人并麻痹）；↓+技能 = 冥焰（给最近的敌人点上灭不掉的黑紫火）；
// ↑+技能 = 幻瞳（面前的人陷入幻觉定身）；攻击和技能攒「瞳力」，满 100 时技能变成终极「天雷坠」。
using System;
using System.Collections.Generic;
using static Brawl.Core.Defs;

namespace Brawl.Core
{
    public partial class Sim
    {
        public const float LUO_ALT_CD = 7f;
        void LuoGain(Player p, float n) { if (p.Ch == CharId.LUO) p.Energy = Math.Min(100, p.Energy + n); }

        bool LuoAttack(Player p, PInput inp)
        {
            if (p.ComboT3 <= 0 || p.Combo3 >= 3) p.Combo3 = 0;
            int st = ++p.Combo3; p.ComboT3 = .8f; p.Swing = .14f;
            if (st < 3)
            {
                MeleeBoxHit(p, 84, 52, (float)Math.Round(10 * p.Mult), 240, 160, 0, .0f, 0x9fb4ffu);
                p.AtkCd = .24f; Sound(Sfx.Swing, 4); return true;
            }
            // 第 3 下：雷光突进斩
            LuoDash(p, 150, (float)Math.Round(15 * p.Mult), .25f, 0x8fd8ffu, 6, true);
            p.AtkCd = .5f; Sound(Sfx.Wave, 3); return true;
        }
        /// <summary>近身一刀：返回打中几个人，每中一人 +瞳力。</summary>
        int MeleeBoxHit(Player p, float w, float h, float dmg, float kb, float up, float stun, float daze, uint col)
        {
            float bx = p.Face > 0 ? p.X + p.W - 4 : p.X - w + 4, by = p.Cy - h / 2; int n = 0;
            foreach (var e in new List<Player>(Enemies(p)))
                if (!e.Hidden && Overlap(bx, by, w, h, e.X, e.Y, e.W, e.H)) { Damage(e, dmg, p, p.Face * kb, -up); if (stun > 0) e.Stun = Math.Max(e.Stun, stun); n++; }
            HitClonesBox(p, bx, by, w, h, dmg); Burst(bx + w / 2, p.Cy, col, 4, 140, 3);
            LuoGain(p, 6 * n); return n;
        }
        /// <summary>沿面朝方向瞬间突进（撞墙停下），路上的敌人每人一刀。返回实际距离。</summary>
        float LuoDash(Player p, float len, float dmg, float stun, uint col, float gain, bool stopAtEnemy = false)
        {
            float x0 = p.X, y0 = p.Y, step = 10 * p.Face, moved = 0; int ups = 0;
            if (BoxHit(p.X, p.Y, p.W, p.H - 4)) Unstick(p);
            while (moved < len && p.X + step > 0 && p.X + step + p.W < W)
            {
                if (BoxHit(p.X + step, p.Y, p.W, p.H - 4))
                {   // 一格台阶 / 缓坡：抬高一格继续冲。第十八版修：整段最多抬 3 格、比起点最多高 60（以前会一路往上爬，像飞上天）
                    if (ups >= 3 || y0 - p.Y >= 60 || BoxHit(p.X + step, p.Y - T, p.W, p.H - 4)) break;
                    p.Y -= T; ups++;
                }
                if (stopAtEnemy) { bool hitE = false; foreach (var e in Enemies(p)) if (!e.Hidden && Overlap(p.X + step, p.Y, p.W, p.H, e.X, e.Y, e.W, e.H)) hitE = true; if (hitE) break; }
                p.X += step; moved += 10;
            }
            float ext = stopAtEnemy ? 44 : 0, lx = Math.Min(x0, p.X) - (p.Face < 0 ? ext : 0), rx = Math.Max(x0, p.X) + p.W + (p.Face > 0 ? ext : 0);
            foreach (var e in new List<Player>(Enemies(p)))
                if (!e.Hidden && Overlap(lx, p.Y - 6, rx - lx, p.H + 12, e.X, e.Y, e.W, e.H))
                { Damage(e, dmg, p, p.Face * 260, -220); e.Stun = Math.Max(e.Stun, stun); Burst(e.Cx, e.Cy, col, 10, 260, 4); LuoGain(p, gain); }
            HitClonesBox(p, lx, p.Y - 6, rx - lx, p.H + 12, dmg);
            Zap(x0 + p.W / 2, p.Cy, p.Cx, p.Cy, col, 2); p.Vx = p.Face * 200; p.Inv = Math.Max(p.Inv, len > 200 ? .35f : .12f);
            return moved;
        }
        bool LuoSkill(Player p, PInput inp)
        {
            if (p.Energy >= 100 && !inp.D && !inp.U) { LuoUlt(p); return true; }
            if (inp.D || inp.U)
            {
                if (p.LuoAltCd > 0) { Text(p.Cx, p.Y - 30, "冷却中 " + p.LuoAltCd.ToString("0.0"), 0xb0b8ffu, false); p.SkCd = .2f; return true; }
                if (inp.D)
                {   // 冥焰：点燃 700 内最近的敌人，5 秒每 0.5 秒 3 伤害，被点燃的人受伤 +10%
                    Player best = null; float bd = 700;
                    foreach (var e in Enemies(p)) { float d = Hypot(e.Cx - p.Cx, e.Cy - p.Cy); if (d < bd && !e.Hidden) { bd = d; best = e; } }
                    if (best == null) { Text(p.Cx, p.Y - 30, "附近没有目标", 0xb0b8ffu, false); p.SkCd = .3f; p.LuoAltCd = .5f; return true; }
                    best.LuoFlameT = 5; best.LuoFlameBy = p; best.LuoFlameTick = 0;
                    Zap(p.Cx, p.Y + 8, best.Cx, best.Cy, 0x7a3cffu, 2); Ring(best.Cx, best.Cy, 8, 60, 0x4a1a8au, .4f, 6);
                    Text(best.Cx, best.Y - 44, "冥 焰", 0xb06cffu, true); Sound(Sfx.Hole, 2);
                }
                else
                {   // 幻瞳：面前 380×220 内的敌人定身 1 秒
                    float w = 380, h = 220, bx = p.Face > 0 ? p.Cx : p.Cx - w, by = p.Cy - h / 2; int n = 0;
                    foreach (var e in Enemies(p))
                        if (!e.Hidden && Overlap(bx, by, w, h, e.X, e.Y, e.W, e.H)) { e.Stun = Math.Max(e.Stun, IsBoss(e) ? .4f : 1f); e.Vx *= .2f; n++; Ring(e.Cx, e.Cy, 6, 46, 0xff3c5au, .5f, 5); }
                    Ring(p.Cx, p.Y + 10, 6, 30, 0xff3c5au, .3f, 4); Flash(.08f);
                    Text(p.Cx, p.Y - 44, n > 0 ? "幻 瞳 · 定" : "幻瞳", 0xff6c7au, n > 0); LuoGain(p, 10 * n); Sound(Sfx.TimeStop, 2);
                }
                p.LuoAltCd = LUO_ALT_CD; p.SkCd = .4f; return true;
            }
            // 雷闪突刺：向前 380 瞬间穿过，路上每人 15 + 麻痹 0.6 秒
            LuoDash(p, 380, (float)Math.Round(19 * p.Mult), .6f, 0x8fd8ffu, 12);
            Text(p.Cx, p.Y - 40, "雷 闪", 0x8fd8ffu, false); Sound(Sfx.Wave, 1); p.SkCd = p.C.SkCd; return true;
        }
        /// <summary>终极「天雷坠」：700 内所有敌人头顶各劈一道雷（22 + 眩晕 1 秒），最近的那个额外被雷龙贯穿（再 14）。</summary>
        void LuoUlt(Player p)
        {
            p.Energy = 0; Player near = null; float nd = 1e9f; int n = 0;
            foreach (var e in new List<Player>(Enemies(p)))
            {
                float d = Hypot(e.Cx - p.Cx, e.Cy - p.Cy); if (d > 700 || e.Hidden) continue;
                Zap(e.Cx, 0, e.Cx, e.Cy, 0xbfe8ffu, 3); Ring(e.Cx, e.Cy, 10, 90, 0x8fd8ffu, .4f, 8);
                Damage(e, (float)Math.Round(26 * p.Mult), p, Sign(e.Cx - p.Cx == 0 ? 1 : e.Cx - p.Cx) * 300, -500); e.Stun = Math.Max(e.Stun, IsBoss(e) ? .4f : 1f); n++;
                if (d < nd) { nd = d; near = e; }
            }
            if (near != null) { Zap(p.Cx, p.Cy, near.Cx, near.Cy, 0x6a8cffu, 4); Damage(near, (float)Math.Round(14 * p.Mult), p, p.Face * 400, -300); }
            Shake(14); Flash(.15f); Sound(Sfx.God, 1); Text(p.Cx, p.Y - 60, "天 雷 坠", 0xbfe8ffu, true);
            p.SkCd = 1.2f; p.Inv = Math.Max(p.Inv, .5f);
        }
        void UpdateLuo(Player p, float dt)
        {
            if (p.LuoAltCd > 0) p.LuoAltCd -= dt;
            if (p.Ch == CharId.LUO && p.Alive && State == GameState.Play) p.Energy = Math.Min(100, p.Energy + 2f * dt);
            if (p.LuoFlameT > 0 && p.Alive)
            {
                p.LuoFlameT -= dt; p.LuoFlameTick -= dt;
                if (p.LuoFlameTick <= 0) { p.LuoFlameTick = .5f; Hurt(p, 3, p.LuoFlameBy); if (p.LuoFlameBy != null) LuoGain(p.LuoFlameBy, 2); if (Rng.NextDouble() < .6) Burst(p.Cx, p.Y + 6, 0x7a3cffu, 3, 90, 3); }
            }
        }
        float LuoTakenMul(Player t) => t.LuoFlameT > 0 ? 1.1f : 1;
        void ThinkLuo(Player p, Player t, float ad, float dy, bool ok, ref bool a, ref bool s, ref bool dd, ref bool up)
        {
            if (ad < 110 && Math.Abs(dy) < 70) a = true;
            if (!ok) return;
            if (p.Energy >= 100 && ad < 600) { s = true; return; }
            if (p.LuoAltCd <= 0 && ad < 650 && t.LuoFlameT <= 0) { s = true; dd = true; return; }
            if (p.LuoAltCd <= 0 && ad < 300 && Math.Abs(dy) < 90 && p.Face == Sign(t.Cx - p.Cx)) { s = true; up = true; return; }
            if (ad > 120 && ad < 380 && Math.Abs(dy) < 40 && p.Face == Sign(t.Cx - p.Cx)) s = true;
        }
    }
}

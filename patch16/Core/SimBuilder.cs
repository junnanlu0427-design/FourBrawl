// 第十六版：新原版角色「方块匠」（evan：能创造和摧毁地形、还能造装备的建造者；原创造型，不是任何现成游戏的角色）。
// 普攻 = 挥工具：打人 + 挖掉面前的地形，挖到的方块和打中的人都变成材料。
// 技能 = 筑墙（默认）/ 搭柱（按住上，往脚下垫方块把自己顶上去）/ 合成（按住下，花材料升级工具和护甲；都满了就扔炸药）。
using System;
using System.Collections.Generic;
using static Brawl.Core.Defs;

namespace Brawl.Core
{
    public partial class Sim
    {
        public const int BLK_MAT_MAX = 40, BLK_TIER_MAX = 4;
        public static readonly string[] BlkTierName = { "空手", "木", "石", "铁", "晶" };
        static readonly float[] BlkDmg = { 11, 14, 17, 20, 24 };
        static readonly uint[] BlkTierCol = { 0xd8b48au, 0xa0703cu, 0x9aa0a8u, 0xe8e8f0u, 0x5ff0e0u };
        public static int BlkCost(int tier) => 1 + tier; // 升到第 tier 级要的材料：2 / 3 / 4 / 5

        void BlkGain(Player p, int n, float x, float y)
        {
            if (n <= 0) return; int old = p.BlkMat; p.BlkMat = Math.Min(BLK_MAT_MAX, p.BlkMat + n);
            if (p.BlkMat > old) Text(x, y - 10, "+" + (p.BlkMat - old) + " 材料", 0xd8b48au, false);
        }
        static void BlkDir(Player p, PInput inp, out float dx, out float dy)
        {
            if (inp.U && !inp.D) { dx = 0; dy = -1; } else if (inp.D && !p.OnGround) { dx = 0; dy = 1; } else if (inp.D) { dx = p.Face * .6f; dy = .8f; } else { dx = p.Face; dy = 0; }
        }
        bool BlkAttack(Player p, PInput inp)
        {
            int t = p.BlkTool; float reach = 64 + 8 * t, size = 58 + 6 * t, dmg = (float)Math.Round(BlkDmg[t] * p.Mult);
            BlkDir(p, inp, out float dx, out float dy);
            float hx = p.Cx + dx * (p.W / 2 + reach / 2), hy = p.Cy + dy * (p.H / 2 + reach / 2);
            bool hit = false;
            foreach (var e in new List<Player>(Enemies(p)))
                if (Overlap(hx - size / 2, hy - size / 2, size, size, e.X, e.Y, e.W, e.H)) { Damage(e, dmg, p, (dx == 0 ? p.Face : dx) * (180 + 25 * t), dy > 0 ? 120 : -200); hit = true; }
            HitClonesBox(p, hx - size / 2, hy - size / 2, size, size, dmg);
            if (hit) BlkGain(p, 2, hx, hy);
            int n = DestroyAt(hx, hy, 16 + 4 * t);
            if (n > 0) { BlkGain(p, Math.Min(3, n), hx, hy); Burst(hx, hy, 0xa0703cu, 6, 160, 3); }
            if (t >= 4) { var b = Shoot(p, dx == 0 && dy == 0 ? p.Face : dx, dy, 900, 9, (float)Math.Round(7 * p.Mult), ProjKind.Wave); b.Life = .28f; b.Color = 0x5ff0e0u; b.Hh = 16; b.Ang = (float)Math.Atan2(dy, dx); b.Remix = true; b.Dig = 10; }
            Burst(hx, hy, BlkTierCol[t], 4, 140, 3);
            p.AtkCd = .36f; p.Swing = .16f; Sound(n > 0 ? Sfx.Hit : Sfx.Swing, 4);
            return true;
        }
        bool BlkSkill(Player p, PInput inp)
        {
            int col = (int)Math.Floor(p.Cx / T), feet = (int)Math.Floor((p.Y + p.H + 1) / T);
            if (inp.D)
            {   // 合成
                bool tool = p.BlkTool <= p.BlkArmor && p.BlkTool < BLK_TIER_MAX, armor = !tool && p.BlkArmor < BLK_TIER_MAX;
                if (tool || armor)
                {
                    int next = (tool ? p.BlkTool : p.BlkArmor) + 1, cost = BlkCost(next);
                    if (p.BlkMat < cost) { Text(p.Cx, p.Y - 30, "材料不够（" + p.BlkMat + "/" + cost + "）", 0xffb08au, false); p.SkCd = .3f; return true; }
                    p.BlkMat -= cost; if (tool) p.BlkTool = next; else p.BlkArmor = next;
                    Text(p.Cx, p.Y - 44, (tool ? BlkTierName[next] + "镐" : BlkTierName[next] + "甲") + "!", BlkTierCol[next], true);
                    Ring(p.Cx, p.Cy, 10, 70, BlkTierCol[next], .35f, 6); Burst(p.Cx, p.Cy, BlkTierCol[next], 14, 220, 4); Sound(Sfx.Pickup, 1);
                    if (armor) { p.MaxHp += 10; p.Hp = Math.Min(p.MaxHp, p.Hp + 20); }
                    p.SkCd = .25f; return true;
                }
                // 装备全满：扔炸药
                if (p.BlkMat < 3) { Text(p.Cx, p.Y - 30, "炸药要 3 材料", 0xffb08au, false); p.SkCd = .3f; return true; }
                p.BlkMat -= 3; var b = Shoot(p, p.Face * .75f, -.66f, 620, 12, 0, ProjKind.Bomb); b.Life = 1.1f; b.Color = 0xe04a3au; b.Dig = 0; b.BlkTnt = true;
                Text(p.Cx, p.Y - 30, "炸药!", 0xe04a3au, false); p.SkCd = 1.2f; Sound(Sfx.Swing, 1); return true;
            }
            bool wantUp = inp.U || p.BlkWantUp; p.BlkWantUp = false;
            if (wantUp)
            {   // 搭柱：脚下垫两格，把自己顶上去
                if (p.BlkMat < 1) { Text(p.Cx, p.Y - 30, "没材料了", 0xffb08au, false); p.SkCd = .3f; return true; }
                int c0 = (int)Math.Floor(p.X / T), c1 = (int)Math.Floor((p.X + p.W - 1) / T);
                for (int r = feet - 2; r < feet; r++) for (int c = c0; c <= c1; c++) if (Solid(c, r - (int)Math.Ceiling((float)p.H / T))) { p.SkCd = .2f; return true; } // 头顶有东西
                p.Y -= 2 * T; p.Vy = Math.Min(p.Vy, 0);
                int n = RaiseRaw(Tiles, COLS, ROWS, c0, feet - 2, c1 - c0 + 1, 2, 3);
                if (n > 0) { TileVersion++; Emit(new Fx { Type = FxType.Raise, X = c0, Y = feet - 2, A = c1 - c0 + 1, B = 2, C = RoundNo, Color = 3 }); p.BlkMat--; }
                Burst(p.Cx, p.Y + p.H, 0xa0703cu, 5, 120, 3); Sound(Sfx.Pickup, 3); p.SkCd = .16f; return true;
            }
            // 筑墙：面前竖一道 2×4 的墙
            if (p.BlkMat < 2) { Text(p.Cx, p.Y - 30, "材料不够（挖地形或打人）", 0xffb08au, false); p.SkCd = .3f; return true; }
            int wc = p.Face > 0 ? (int)Math.Floor((p.X + p.W) / T) + 1 : (int)Math.Floor(p.X / T) - 2;
            if (RaiseAt(wc, feet - 4, 2, 4, 3)) { p.BlkMat -= 2; Burst(wc * T + T, (feet - 2) * T, 0xa0703cu, 10, 180, 4); Sound(Sfx.Pickup, 2); p.SkCd = .55f; }
            else { Text(p.Cx, p.Y - 30, "这里放不下", 0xffb08au, false); p.SkCd = .2f; }
            return true;
        }
        void BlkTntBoom(Proj b)
        {
            float x = b.X, y = b.Y; var o = b.Owner;
            DestroyAt(x, y, 70); Ring(x, y, 10, 130, 0xe04a3au, .4f, 10); Burst(x, y, 0xffa040u, 24, 380, 5); Shake(10); Sound(Sfx.Boom);
            foreach (var e in new List<Player>(Enemies(o))) { float d = Hypot(e.Cx - x, e.Cy - y); if (d < 120) Damage(e, (float)Math.Round(20 * o.Mult), o, Sign(e.Cx - x == 0 ? 1 : e.Cx - x) * 420, -460); }
        }
        float BlkArmorMul(Player t) => t.Ch == CharId.BLK ? 1 - .08f * t.BlkArmor : 1;
        void ThinkBlk(Player p, Player t, float ad, float dy, bool ok, ref bool a, ref bool s, ref bool dd, ref bool up)
        {
            if (ad < 100 && Math.Abs(dy) < 80) a = true;
            if (!ok) return;
            bool canCraft = (p.BlkTool < BLK_TIER_MAX || p.BlkArmor < BLK_TIER_MAX) ? p.BlkMat >= BlkCost(Math.Min(p.BlkTool, p.BlkArmor) + 1) : p.BlkMat >= 3 && ad < 360;
            if (canCraft) { s = true; dd = true; a = false; return; }
            if (dy < -120 && ad < 200 && p.BlkMat >= 1 && p.OnGround) { s = true; up = true; return; }
            if (ad > 250 && ad < 500 && p.BlkMat >= 6 && Math.Abs(dy) < 60 && Rng.NextDouble() < .02) s = true;
        }
    }
}

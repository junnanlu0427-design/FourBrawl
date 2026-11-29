// 第二十版：管理员控制台（战斗中按 ` 键打开）。只在本机跑模拟时可用（本地 / 联机房主），客户端不能用。
// 所有操作都直接改主机上的模拟，联机时靠快照同步给其他人。
using System;
using static Brawl.Core.Defs;

namespace Brawl.Core
{
    public partial class Sim
    {
        public readonly bool[] AdGod = new bool[Defs.MAX_P];   // 无敌：不掉血、不会被击倒
        public readonly bool[] AdNoCd = new bool[Defs.MAX_P];  // 无冷却
        public bool AdUsed;                                     // 本场用过控制台（结算里标一下）

        Player AdFind(int slot) { foreach (var p in Players) if (p.Slot == slot) return p; return null; }
        void AdNote(string s) { AdUsed = true; Text(W / 2, 170, "[管理员] " + s, 0xffd54au, false); }

        /// <summary>每帧：无敌的满血、无冷却的清冷却。</summary>
        void UpdateAdmin()
        {
            foreach (var p in Players)
            {
                if (!p.Alive || p.Slot < 0 || p.Slot >= Defs.MAX_P) continue;
                if (AdGod[p.Slot]) p.Hp = p.MaxHp;
                if (AdNoCd[p.Slot]) { p.AtkCd = Math.Min(p.AtkCd, .12f); p.SkCd = 0; p.V9Cd = 0; p.V9SkCd = 0; p.LuoAltCd = 0; }
            }
        }
        /// <summary>无敌的人被击倒（掉出地图、岩浆等）：拉回出生点、满血。</summary>
        bool AdSaveFromKo(Player t)
        {
            if (t.Slot < 0 || t.Slot >= Defs.MAX_P || !AdGod[t.Slot]) return false;
            t.Hp = t.MaxHp; t.Inv = Math.Max(t.Inv, .6f);
            if (t.Y > LavaY - t.H - 10 || t.Y > H + 20 || t.X < -60 || t.X > W + 60) AdToSpawn(t);
            return true;
        }
        void AdToSpawn(Player p)
        {
            var sps = Maps.All[CurMap].Spawn; var sp = sps[p.Slot % sps.Length];
            p.X = sp[0] - p.W / 2f; p.Y = sp[1] - p.H; p.Vx = 0; p.Vy = 0; Unstick(p);
        }

        // ---------- 对某个玩家 ----------
        public void AdHeal(int slot) { var p = AdFind(slot); if (p == null || !p.Alive) return; p.Hp = p.MaxHp; Ring(p.Cx, p.Cy, 10, 80, 0x7dffb0u, .4f, 5); AdNote(p.Label + " 满血"); }
        public void AdToggleGod(int slot) { if (slot < 0 || slot >= Defs.MAX_P) return; AdGod[slot] = !AdGod[slot]; var p = AdFind(slot); AdNote((p != null ? p.Label : "P" + (slot + 1)) + (AdGod[slot] ? " 无敌 开" : " 无敌 关")); }
        public void AdToggleNoCd(int slot) { if (slot < 0 || slot >= Defs.MAX_P) return; AdNoCd[slot] = !AdNoCd[slot]; var p = AdFind(slot); AdNote((p != null ? p.Label : "P" + (slot + 1)) + (AdNoCd[slot] ? " 无冷却 开" : " 无冷却 关")); }
        public void AdKill(int slot)
        {
            var p = AdFind(slot); if (p == null || !p.Alive) return;
            bool g = AdGod[slot]; AdGod[slot] = false; Ko(p, "管理员击倒"); AdGod[slot] = g; AdUsed = true;
        }
        public void AdEnergy(int slot)
        {
            var p = AdFind(slot); if (p == null || !p.Alive) return;
            if (!p.God && !p.Divine) p.Energy = 100;
            if (p.Ch == CharId.BLK) p.BlkMat = Math.Max(p.BlkMat, BLK_MAT_MAX);
            AdNote(p.Label + " 能量 / 材料加满");
        }
        public void AdGiveUlt(int slot) { var p = AdFind(slot); if (p == null || !p.Alive) return; p.Ult = true; AdNote(p.Label + " 拿到终极球"); }
        /// <summary>复活（已被击倒的人回到出生点，满血）。</summary>
        public void AdRevive(int slot)
        {
            var old = AdFind(slot); if (old != null && old.Alive) return;
            if (slot < 0 || slot >= Defs.MAX_P || Slots[slot] == null || Slots[slot].Mode == SlotMode.Off) return;
            if (State != GameState.Play && State != GameState.Countdown) return;
            var np = MakePlayer(slot); if (IsBoss(np)) MakeBoss(np);
            if (old != null) { np.DamageDealt = old.DamageDealt; np.DamageTaken = old.DamageTaken; np.Kills = old.Kills; Players[Players.IndexOf(old)] = np; } else Players.Add(np);
            np.Inv = 1.2f; Ring(np.Cx, np.Cy, 10, 100, 0x7dffb0u, .5f, 6); AdNote(np.Label + " 复活");
        }
        /// <summary>换角色：原地换，满血；下一回合也保持这个角色。</summary>
        public void AdSetChar(int slot, CharId ch)
        {
            var old = AdFind(slot); if (old == null || slot < 0 || slot >= Defs.MAX_P) return;
            if (old.Ch == ch) return;
            Slots[slot].Ch = ch;
            if (!old.Alive) return; // 倒下的人下次复活 / 下一回合生效
            var np = MakePlayer(slot); if (IsBoss(np)) MakeBoss(np);
            np.X = old.X + old.W / 2f - np.W / 2f; np.Y = old.Y + old.H - np.H; np.Face = old.Face; Unstick(np);
            np.DamageDealt = old.DamageDealt; np.DamageTaken = old.DamageTaken; np.Kills = old.Kills;
            if (TimeStopper == old) { TimeStopT = 0; TimeStopper = null; }
            foreach (var q in Players) if (q.PuppetBy == old) q.PuppetBy = null;
            Players[Players.IndexOf(old)] = np;
            Burst(np.Cx, np.Cy, np.C.Color, 24, 300, 5); AdNote(old.Label + " 换成 " + np.C.Name);
        }
        public void AdTeleport(int slot, float x, float y)
        {
            var p = AdFind(slot); if (p == null || !p.Alive) return;
            p.X = Clamp(x - p.W / 2f, 0, W - p.W); p.Y = Clamp(y - p.H / 2f, 0, H - p.H); p.Vx = 0; p.Vy = 0; Unstick(p); AdUsed = true;
        }

        // ---------- 全局 ----------
        /// <summary>加一个电脑（随机角色），返回它的座位号；没有空位返回 -1。</summary>
        public int AdAddCpu()
        {
            if (State != GameState.Play && State != GameState.Countdown) return -1;
            for (int i = 0; i < Defs.MAX_P; i++)
            {
                if (Mode == GameMode.Boss && i == BossSlot) continue;
                if (Slots[i] != null && Slots[i].Mode != SlotMode.Off) continue;
                var ord = Defs.Order; Slots[i] = new SlotConfig { Mode = SlotMode.Cpu, Ch = ord[Rng.Next(ord.Length)], Label = "电脑" };
                var p = MakePlayer(i); p.Inv = 1; Players.Add(p);
                Ring(p.Cx, p.Cy, 10, 90, p.C.Color, .4f, 5); AdNote("加入电脑 P" + (i + 1) + " " + p.C.Name);
                return i;
            }
            AdNote("座位满了"); return -1;
        }
        /// <summary>击倒所有电脑。</summary>
        public void AdKillCpus() { foreach (var p in Players.ToArray()) if (p.Alive && p.Kind == SlotMode.Cpu) { bool g = AdGod[p.Slot]; AdGod[p.Slot] = false; Ko(p, "管理员击倒"); AdGod[p.Slot] = g; } AdNote("电脑全部击倒"); }
        public void AdHealAll() { foreach (var p in Players) if (p.Alive) p.Hp = p.MaxHp; AdNote("全员满血"); }
        public void AdSpawnItems(int n) { for (int i = 0; i < n; i++) SpawnItem(); AdNote("掉落 " + n + " 个道具"); }
        public void AdResetMap() { Array.Copy(Base, Tiles, Tiles.Length); TileVersion++; LavaY = H + 40; foreach (var p in Players) if (p.Alive) Unstick(p); AdNote("地形复原"); }
        public void AdNextRound() { if (State == GameState.MatchEnd) return; AdUsed = true; StartRound(); }
    }
}

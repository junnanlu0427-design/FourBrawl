// 第十六版地形工具：用“地表高度线”造图，主路是连续地面，不用跳。
// 规则（evan：不要那么多跳跃，好玩一些，丰富的地形）：
//  1. 每张图先给一条地表高度线 h[列] = 这一列站人那格的行号。相邻两列最多差 1 格（自动迈上去），所以从任何地方走到任何地方都不用跳。
//  2. 所有东西左右镜像（团队公平），镜像时传送带方向对调。
//  3. 在高度线上加：1 格高掩体（会自动迈过去，但挡子弹、挡风）、木箱堆（一格一阶，可打碎）、头顶的岩檐 / 隧道顶（离地至少 5 格）、
//     冰面、传送带、可以挖开的土。悬空小平台只当“好位置”，要跳上去，数量很少。
//  4. 岩浆最后涨到地图高度的 46%：高度线在岩浆线以上的部分必须连成一段（都在中间），这样最后的决战区走着就能到。
using System;
using System.Collections.Generic;

namespace Brawl.Core
{
    public static class Terra
    {
        // [ThreadStatic]：建图工具的状态每个线程一份，后台线程同时建图也不会互相踩
        [ThreadStatic] static byte[] B; [ThreadStatic] static int C, R; [ThreadStatic] static string Cur;
        [ThreadStatic] public static int[] H; // 当前地表高度线（-1 = 这一列没有地，掉下去）

        public static void Begin(byte[] b, int cols, int rows) { B = b; C = cols; R = rows; H = null; }
        public static byte At(int c, int r) => c < 0 || c >= C || r < 0 || r >= R ? (byte)0 : B[r * C + c];
        public static void Set(int c, int r, byte v) { if (c >= 0 && c < C && r >= 0 && r < R) B[r * C + c] = v; }
        static byte Flip(byte v) => v == 5 ? (byte)6 : v == 6 ? (byte)5 : v;
        static int Mc(int c) => C - 1 - c;

        public static void Rect(int c0, int c1, int r0, int r1, byte v)
        {
            for (int r = Math.Max(0, r0); r <= Math.Min(R - 1, r1); r++) for (int c = Math.Max(0, c0); c <= Math.Min(C - 1, c1); c++) B[r * C + c] = v;
        }
        /// <summary>左右对称的方块。</summary>
        public static void MRect(int c0, int c1, int r0, int r1, byte v) { Rect(c0, c1, r0, r1, v); Rect(Mc(c1), Mc(c0), r0, r1, Flip(v)); }
        public static void MSet(int c, int r, byte v) { Set(c, r, v); Set(Mc(c), r, Flip(v)); }

        /// <summary>地表高度线。关键点只给左半边：列, 行, 列, 行…（列从小到大），线性插值，右半边镜像。
        /// 最后削一遍，保证相邻两列最多差 1 格（山头太尖会被削平）。</summary>
        public static int[] Prof(params int[] kp) { H = Line(kp); return H; }
        /// <summary>和 Prof 一样算一条高度线，但不改当前地表（用来画地下矿道的地板）。</summary>
        public static int[] Line(params int[] kp)
        {
            var h = new int[C]; int half = (C + 1) / 2;
            for (int c = 0; c < half; c++) h[c] = kp[1];
            for (int i = 0; i + 3 < kp.Length; i += 2)
            {
                int c0 = kp[i], r0 = kp[i + 1], c1 = kp[i + 2], r1 = kp[i + 3];
                for (int c = c0; c <= c1 && c < half; c++) h[c] = c1 == c0 ? r1 : (int)Math.Round(r0 + (r1 - r0) * (c - c0) / (double)(c1 - c0));
            }
            for (int c = kp[kp.Length - 2]; c < half; c++) h[c] = kp[kp.Length - 1];
            for (int c = 0; c < half; c++) h[Mc(c)] = h[c];
            for (int c = 1; c < C; c++) h[c] = Math.Max(h[c], h[c - 1] - 1);
            for (int c = C - 2; c >= 0; c--) h[c] = Math.Max(h[c], h[c + 1] - 1);
            return h;
        }
        /// <summary>把左边 c0~c1 列（和镜像）设成没有地（悬崖外面 / 深谷）。</summary>
        public static void Void(int c0, int c1) { for (int c = c0; c <= c1; c++) { H[c] = -1; H[Mc(c)] = -1; } }
        /// <summary>把左边 c0~c1 列（和镜像）的地表直接设成 row（平地）。</summary>
        public static void Flat(int c0, int c1, int row) { for (int c = c0; c <= c1; c++) { H[c] = row; H[Mc(c)] = row; } }

        /// <summary>按高度线铺地：最上面 skin 层用 top 材质，往下 dirt 层是土（能挖），再往下是石头，一直到 bottom（每列的底，null = 地图底）。</summary>
        public static void Ground(byte top, int skin, int dirt, int[] bottom = null, byte deep = 2)
        {
            for (int c = 0; c < C; c++)
            {
                int h = H[c]; if (h < 0) continue; int bot = bottom == null ? R - 1 : bottom[c];
                for (int r = h; r <= bot && r < R; r++) Set(c, r, r < h + skin ? top : r < h + dirt ? (byte)1 : deep);
            }
        }
        /// <summary>悬浮岛的底：中间深、两头浅，像一块倒挂的石头。</summary>
        public static int[] Under(int c0, int depth0, int depth1)
        {
            var bot = new int[C];
            for (int c = 0; c < C; c++)
            {
                if (H[c] < 0) { bot[c] = -1; continue; }
                int d = Math.Min(c, Mc(c)) - c0; double k = Math.Max(0, Math.Min(1, d / (double)Math.Max(1, C / 2 - c0)));
                bot[c] = H[c] + (int)(depth0 + (depth1 - depth0) * Math.Sqrt(k)) + ((c * 7) % 3 == 0 ? 1 : 0);
            }
            return bot;
        }
        /// <summary>换地表材质（冰、传送带、石头…）。左边 c0~c1，右边镜像（传送带方向对调）。</summary>
        public static void Skin(int c0, int c1, byte v) { for (int c = c0; c <= c1; c++) { if (H[c] >= 0) Set(c, H[c], v); if (H[Mc(c)] >= 0) Set(Mc(c), H[Mc(c)], Flip(v)); } }

        /// <summary>在 c 附近找一段平地：c0-1 ~ c0+w 这些列一样高（放掩体、木箱、出生点，不然会变成 2 格高的台阶要跳）。</summary>
        public static int FlatAt(int c, int w, int maxD = 3)
        {
            for (int d = 0; d <= maxD; d++) foreach (int s in new[] { c + d, c - d })
                {
                    if (s - 1 < 0 || s + w >= C || H[s] < 0) continue; bool ok = true;
                    for (int q = s - 1; q <= s + w; q++) if (H[q] != H[s]) { ok = false; break; }
                    if (ok) return s;
                }
            Console.Error.WriteLine($"[Terra] {Cur} 第 {c} 列附近找不到 {w} 格宽的平地");
            return -1;
        }
        /// <summary>1 格高的矮墙（掩体）：会自动迈过去，但挡子弹、挡风。</summary>
        public static void Cover(int c, byte v = 2) { c = FlatAt(c, 1); if (c < 0) return; foreach (int q in new[] { c, Mc(c) }) { if (H[q] < 1) continue; H[q]--; Set(q, H[q], v); } }
        /// <summary>木箱堆（土，可打碎）：一格一阶的小金字塔，宽 w，最高 tall 格。</summary>
        public static void Crates(int c0, int w, int tall)
        {
            c0 = FlatAt(c0, w); if (c0 < 0) return;
            for (int i = 0; i < w; i++)
            {
                int k = Math.Min(tall, Math.Min(i + 1, w - i));
                foreach (int q in new[] { c0 + i, Mc(c0 + i) }) { if (H[q] < 0) continue; for (int j = 0; j < k; j++) Set(q, H[q] - 1 - j, 1); H[q] -= k; }
            }
        }
        /// <summary>头顶的岩檐 / 隧道顶：跟着地面走，离地 gap 格（至少 5 格才能在底下正常跳），厚 thick 格。顶上是“好位置”，要跳上去。</summary>
        public static void Roof(int c0, int c1, int gap, int thick, byte v)
        {
            for (int c = c0; c <= c1; c++) foreach (int q in new[] { c, Mc(c) })
                {
                    int lo = int.MaxValue; for (int k = -1; k <= 1; k++) if (q + k >= 0 && q + k < C && H[q + k] >= 0) lo = Math.Min(lo, H[q + k]);
                    if (lo == int.MaxValue) continue; int r1 = lo - gap - 1; for (int r = r1 - thick + 1; r <= r1; r++) Set(q, r, v);
                }
        }
        /// <summary>穿山隧道：地面上方压一整座山（山顶线 top），山底离路面 gap 格。路从隧道里过，山顶要跳上去。</summary>
        public static void Mountain(int c0, int c1, int gap, int[] top, byte v, byte core = 2)
        {
            for (int c = c0; c <= c1; c++) foreach (int q in new[] { c, Mc(c) })
                {
                    int lo = int.MaxValue; for (int k = -1; k <= 1; k++) if (q + k >= 0 && q + k < C && H[q + k] >= 0) lo = Math.Min(lo, H[q + k]);
                    int r1 = lo - gap - 1; for (int r = top[q]; r <= r1; r++) Set(q, r, r < top[q] + 2 ? v : r > r1 - 1 ? (byte)2 : core);
                }
        }
        /// <summary>地下通道：沿着另一条高度线 floor 挖出 gap 格高的通道，地板用 v。左边 c0~c1 和镜像。</summary>
        public static void Tunnel(int[] floor, int c0, int c1, int gap, byte v)
        {
            for (int c = c0; c <= c1; c++) foreach (int q in new[] { c, Mc(c) })
                {
                    int hi = floor[q]; for (int k = -1; k <= 1; k++) if (q + k >= 0 && q + k < C) hi = Math.Min(hi, floor[q + k]);
                    for (int r = hi - gap; r < floor[q]; r++) Set(q, r, 0); Set(q, floor[q], q == c ? v : Flip(v));
                }
        }
        /// <summary>悬空小平台（好位置）。</summary>
        public static void Ledge(int c0, int c1, int r, byte v) => MRect(c0, c1, r, r, v);
        /// <summary>地下挖一个洞（矿道、地窖）。</summary>
        public static void Carve(int c0, int c1, int r0, int r1) => MRect(c0, c1, r0, r1, 0);

        /// <summary>定义一张“高度线”地图：body 负责造地形（Begin 已经调好），造完以后按 spawnCols 在高度线上放出生点。</summary>
        public static MapDef Def(MapDef m, Action body, params int[] spawnCols)
        {
            m.Native = true; int cols = m.Cols, rows = m.Rows; Cur = m.Name;
            m.Build = b => { Begin(b, cols, rows); body(); };
            m.Build(new byte[cols * rows]); m.Spawn = Spawns(spawnCols);
            if (Environment.GetEnvironmentVariable("TERRA_PROF") == "1") { var sb = new System.Text.StringBuilder(m.Name + ": "); int s0 = 0; for (int c = 1; c <= cols; c++) if (c == cols || H[c] != H[s0]) { sb.Append(s0 + (c - 1 > s0 ? "-" + (c - 1) : "") + "@" + H[s0] + " "); s0 = c; } Console.Error.WriteLine(sb); }
            return m;
        }
        /// <summary>出生点：给左边的列，站在高度线上，右边镜像。偶数号在左、奇数号在右。</summary>
        public static int[][] Spawns(params int[] cols)
        {
            var l = new List<int[]>();
            foreach (int c0 in cols)
            {
                int c = FlatAt(c0, 1, 6); if (c < 0) c = c0;
                l.Add(new[] { c * 20 + 10, H[c] * 20 - 2 });
                l.Add(new[] { Mc(c) * 20 + 10, H[Mc(c)] * 20 - 2 });
            }
            return l.ToArray();
        }
    }
}

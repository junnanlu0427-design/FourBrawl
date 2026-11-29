// 第十六版标准地图（6 张，96×54 原生格子，每张 10 个出生点）。
// evan：不要那么多跳跃，好玩一些，丰富的地形。所以主路全是连续地面（相邻两列最多差 1 格，自动迈上去），
// 高处的“好位置”才需要跳。岩浆最后涨到第 25 行下面，所以中间那一段地面都在第 25 行以上，最后的决战区走着就能到。
// 工具见 Terrain.cs。名字和机关不变（ViewPolish.ThemeOf 按名字配主题）。
using static Brawl.Core.Terra;

namespace Brawl.Core
{
    public static class StdMaps
    {
        public static MapDef[] Make() => new[]
        {
            // 浮空岛：一整块浮在天上的岛，两头是悬崖（打飞出去就掉下去）。中间小山顶有石亭（亭顶要跳），两边有小坑、树桩、木箱。
            Def(new MapDef{ Name="浮空岛",
                SkyTop=0x0b1030, SkyBottom=0x2a1a55, Dirt=0x4a3a6e, DirtDark=0x34284f, Grass=0x8f7cff, GrassLight=0xc9bfff, Stone=0x343a66, StoneLight=0x4a5290, Hill=0x161a3e }, () => {
                Prof(6,40, 9,37, 15,37, 21,31, 25,31, 27,33, 29,33, 32,30, 35,27, 39,24, 42,24, 45,21, 47,21);
                Void(0, 5);
                Ground(1, 1, 4, Under(6, 3, 20));
                Cover(24); Crates(28, 1, 1);
                Roof(45, 47, 5, 1, 2);                 // 山顶石亭（亭顶要跳）
                Ledge(26, 30, 27, 1);                   // 小坑上空的浮石（好位置，跳一下）
            }, 10, 14, 22, 40, 46),

            // 双塔对峙：两边是高塔（塔顶有垛口、塔里有挖得开的密室），一格一阶的长楼梯下到中间的谷地，谷地正中一座小土丘。
            Def(new MapDef{ Name="双塔对峙",
                SkyTop=0x1a0f24, SkyBottom=0x5a2a3a, Dirt=0x6a4038, DirtDark=0x4a2c28, Grass=0xffa05a, GrassLight=0xffd3a0, Stone=0x3c2f40, StoneLight=0x5a4660, Hill=0x2a1626 }, () => {
                Prof(3,11, 12,11, 18,17, 21,17, 28,24, 33,24, 35,22, 39,22, 41,20, 47,20);
                Void(0, 2);
                Ground(2, 2, 7);
                Skin(13, 24, 2);                        // 石头楼梯
                Cover(4); Cover(11);                    // 塔顶垛口
                Roof(4, 9, 5, 2, 2);                    // 塔顶的尖顶（顶上是狙击位，要跳）
                MRect(5, 10, 15, 18, 0); MRect(5, 10, 14, 14, 1); // 塔里的密室，外面一层土，挖开就进去
                Crates(42, 4, 2);                       // 中间土丘上的木箱
                Cover(31);
            }, 6, 9, 20, 29, 37),

            // 金字塔：中间一座一格一阶的大金字塔（塔尖是好位置，两角有石柱掩体），里面有挖得开的墓室；两边是沙丘，最外面是悬崖。
            Def(new MapDef{ Name="金字塔",
                SkyTop=0x08182a, SkyBottom=0x1f4a5a, Dirt=0x8a6a3a, DirtDark=0x62492a, Grass=0xffd86a, GrassLight=0xfff0b0, Stone=0x3a4a58, StoneLight=0x56707e, Hill=0x0e2a36 }, () => {
                Prof(3,42, 7,38, 12,38, 14,36, 18,36, 30,24, 34,24, 42,16, 44,16, 46,14, 47,14);
                Void(0, 2);
                Ground(1, 2, 9);
                Skin(19, 47, 2);                        // 金字塔外壳是石头台阶
                Cover(47);                              // 塔尖的石柱
                MRect(38, 47, 24, 28, 0);               // 墓室（在塔身里，挖进去）
                Ledge(8, 12, 32, 1);                    // 沙丘上空的岩架
            }, 8, 11, 16, 32, 43),

            // 冰川裂谷：两边高高的冰原（冰坡往下滑），中间是无底的裂谷，一座石头拱桥（桥面是冰）连起来。
            // 冰原坡上有冰檐，能躲头顶掉下来的冰锥；外侧是悬崖，滑出去就掉下去。
            Def(new MapDef{ Name="冰川裂谷", Hazard=MapHazard.Ice,
                SkyTop=0x061428, SkyBottom=0x1d4a6a, Dirt=0x5a7fa8, DirtDark=0x3c5a80, Grass=0xd8f4ff, GrassLight=0xffffff, Stone=0x2c3e5a, StoneLight=0x45618a, Hill=0x0f2840 }, () => {
                Prof(2,38, 8,38, 14,32, 17,32, 24,24, 30,24, 33,23, 38,23, 40,22, 45,20, 47,20);
                Void(0, 1);
                var bot = new int[96]; for (int c = 0; c < 96; c++) bot[c] = 53;
                for (int c = 40; c <= 55; c++) bot[c] = H[c] + (c < 42 || c > 53 ? 3 : 1); // 裂谷：桥下是空的
                Ground(3, 1, 5, bot);
                Skin(25, 29, 2); Skin(33, 37, 2);       // 几块不滑的石头地
                Cover(28); Cover(36);
                Roof(14, 17, 5, 2, 3);                  // 冰檐（挡冰锥）
            }, 5, 15, 26, 32, 45),

            // 风暴之巅：中间一座山，一层层台地往上到山顶。每层台地都有 1 格高的石墙挡风，半山腰有小屋顶；两边是悬崖，风大时会被吹下去。
            Def(new MapDef{ Name="风暴之巅", Hazard=MapHazard.Wind,
                SkyTop=0x101626, SkyBottom=0x3a4a6a, Dirt=0x5a5a70, DirtDark=0x3e3e52, Grass=0x9ae0b0, GrassLight=0xd0ffe0, Stone=0x30344a, StoneLight=0x4a5070, Hill=0x1a2034 }, () => {
                Prof(3,40, 8,38, 13,38, 18,33, 22,33, 27,28, 31,28, 36,23, 40,23, 45,18, 47,18);
                Void(0, 2);
                Ground(1, 1, 5);
                Cover(14); Cover(21); Cover(28); Cover(39);
                Roof(18, 22, 5, 1, 2);                  // 半山腰的小屋顶
                Roof(46, 47, 6, 1, 2);                  // 山顶的经幡架
            }, 10, 19, 30, 37, 46),

            // 传送门工厂：两边是高墙，墙角的传送门通到对面高处的操作台（从操作台走下来就回到地面）。
            // 地面上有往中间送的传送带、机器木箱、中间压机下的通道（压机顶要跳）。
            Def(new MapDef{ Name="传送门工厂", Hazard=MapHazard.Portal,
                Portals=new[]{ new[]{ 4*20+10, 38*20-20, 91*20+10, 20*20-20, 0xff9a3c }, new[]{ 91*20+10, 38*20-20, 4*20+10, 20*20-20, 0x5ab4ff } },
                SkyTop=0x140c1e, SkyBottom=0x3a2440, Dirt=0x5a4a5a, DirtDark=0x3e3040, Grass=0xffb04a, GrassLight=0xffe0a0, Stone=0x2e2a3a, StoneLight=0x4a4458, Hill=0x221a2c }, () => {
                Prof(2,38, 9,38, 15,32, 25,32, 29,28, 34,28, 38,24, 47,24);
                Ground(2, 1, 4);
                MRect(0, 1, 0, 53, 2);                  // 两边的高墙
                Skin(16, 25, 5);                        // 传送带（往中间送）
                Crates(30, 4, 2);
                Cover(41);
                Roof(40, 47, 6, 2, 2);                  // 压机（底下是通道）
                Ledge(2, 9, 20, 2);                     // 墙上的操作台（传送门出口）
                Ledge(17, 22, 25, 1);                   // 传送带上空的吊架
            }, 7, 18, 23, 39, 44),
        };
    }
}

# v16 patch (BUILD 16, protocol 14)
Copy patch16/Core/*.cs -> Assets/Brawl/Scripts/Core/, patch16/Unity/*.cs -> Assets/Brawl/Scripts/Unity/ (overwrite). New files: Core/SimPuppet.cs, Core/SimBuilder.cs, Core/StdMaps.cs, Core/Terrain.cs, Unity/PupView.cs, Unity/BlkView.cs.
- New characters: Puppeteer (CharId.PUP=15), Block builder (CharId.BLK=16)
- All 13 maps rebuilt (less jumping, continuous walkable ground)
- Boss mode: any seat can be the boss ("当Boss" button)
- Updater: 20 s stall timeout, retries, mirror fallback with SHA-256 check, manual download button
- ccld-改 slight trim (Hp 142, divine damage taken x.8, less god gain per hit, 3-slash 11/11/16)

using System;
using UnityEngine;

namespace SweetOnline {
    /// <summary> 地图库：目前只有「糖果仓库」（躲猫猫第一张图）。 </summary>
    public static class MapCatalog {
        static MapData candyWarehouse;

        /// <summary> 糖果仓库：场地 14.8 × 12.8m（halfX 7.4, halfZ 6.4），9 个可藏身道具点位与服务端 HIDE.props 完全一致。 </summary>
        public static MapData CandyWarehouse() {
            if (candyWarehouse != null) return candyWarehouse;
            var m = new MapData {
                id = "hide_candy_warehouse",
                name = "糖果仓库",
                seed = 20261225,
                halfX = 7.4f, halfZ = 6.4f,
                wallHeight = 3.2f, wallThickness = 0.3f, floorThickness = 0.15f,
                floorColor = "#ffe7c4", wallColor = "#ffb8d0", accentColor = "#9b7bff",
                seekerSpawn = new Vector2(0f, 0f),
                hiderSpawnRadius = 1.15f, hiderSpawnAngle = 0.6f,
            };

            // 9 个可藏身道具：坐标/类型/下标与 /tmp/pending-hide hide.js 的 HIDE.props 逐一对应
            // HIDE.props（type: 0 木桶 1 灌木 2 木箱）：
            // 0(-3.6,1.6,桶) 1(3.4,1.2,灌) 2(-1.2,-3.2,箱) 3(5.2,-2.6,桶) 4(-5.6,-1.6,灌)
            // 5(1.6,3.8,箱) 6(0.2,-5.2,桶) 7(6.2,2.2,灌) 8(-6.4,1.8,箱)
            float[,] props = {
                { -3.6f, 1.6f, 0 }, { 3.4f, 1.2f, 1 }, { -1.2f, -3.2f, 2 },
                { 5.2f, -2.6f, 0 }, { -5.6f, -1.6f, 1 }, { 1.6f, 3.8f, 2 },
                { 0.2f, -5.2f, 0 }, { 6.2f, 2.2f, 1 }, { -6.4f, 1.8f, 2 },
            };
            string[] propNames = { "木桶", "灌木", "木箱" };
            float[] propW = { 0.95f, 1.0f, 0.9f };
            float[] propH = { 1.15f, 1.05f, 0.9f };
            string[] propColors = { "#c9834b", "#4ec97a", "#d9a35b" };

            m.hideSpots = new MapHideSpot[props.GetLength(0)];
            for (int i = 0; i < props.GetLength(0); i++) {
                int t = (int)props[i, 2];
                float rot = (i % 2 == 0) ? 0f : 35f;
                m.hideSpots[i] = new MapHideSpot { propIdx = i, propType = t, propName = propNames[t], x = props[i, 0], z = props[i, 1], rotY = rot };
            }

            // 掩体：9 个可藏身道具 + 4 个纯掩体（货架/桌子）
            const int extra = 4;
            m.obstacles = new MapObstacle[props.GetLength(0) + extra];
            for (int i = 0; i < props.GetLength(0); i++) {
                int t = (int)props[i, 2];
                m.obstacles[i] = new MapObstacle {
                    id = "prop" + i, type = (ObstacleType)t, x = props[i, 0], z = props[i, 1],
                    w = propW[t], d = propW[t], h = propH[t], rotY = m.hideSpots[i].rotY,
                    hideIdx = i, propType = t, color = propColors[t],
                };
            }
            m.obstacles[9] = new MapObstacle { id = "shelfA", type = ObstacleType.Shelf, x = -2.6f, z = -5.6f, w = 3.0f, d = 0.6f, h = 2.4f, rotY = 0f, color = "#b58bff" };
            m.obstacles[10] = new MapObstacle { id = "shelfB", type = ObstacleType.Shelf, x = 2.6f, z = 5.6f, w = 3.0f, d = 0.6f, h = 2.4f, rotY = 0f, color = "#b58bff" };
            m.obstacles[11] = new MapObstacle { id = "shelfC", type = ObstacleType.Shelf, x = -6.9f, z = -4.4f, w = 0.6f, d = 2.4f, h = 2.4f, rotY = 0f, color = "#ff9ec4" };
            m.obstacles[12] = new MapObstacle { id = "tableA", type = ObstacleType.Table, x = 5.4f, z = 5.6f, w = 2.2f, d = 0.9f, h = 0.8f, rotY = 0f, color = "#ffd98a" };

            // 躲藏者出生点：服务端 ang = i/n*2π + 0.6，r = 1.15（n 为实际人数；这里预置 n=8 的参考点位，客户端联机以服务端快照为准）
            int spawnCount = 8;
            m.hiderSpawns = new Vector2[spawnCount];
            for (int i = 0; i < spawnCount; i++) {
                float ang = (i / (float)spawnCount) * Mathf.PI * 2f + 0.6f;
                m.hiderSpawns[i] = new Vector2(Mathf.Cos(ang) * m.hiderSpawnRadius, Mathf.Sin(ang) * m.hiderSpawnRadius);
            }
            candyWarehouse = m;
            return m;
        }

        /// <summary> 按 id 取图；不认识返回 null。 </summary>
        public static MapData ById(string id) {
            if (id == "hide_candy_warehouse") return CandyWarehouse();
            return null;
        }
    }
}

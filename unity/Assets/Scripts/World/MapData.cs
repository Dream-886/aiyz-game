using System;
using UnityEngine;

namespace SweetOnline {
    /// <summary>
    /// 3D 躲猫猫地图数据（纯数据，可序列化，可经 JSON 在服务端/客户端间共享）。
    /// 坐标系：X 右、Z 前（Unity 世界坐标的 XZ 平面），Y 向上；单位米；原点为场地中心。
    /// </summary>
    [Serializable]
    public class MapData {
        public string id = "hide_candy_warehouse";   // 地图唯一 id
        public string name = "糖果仓库";              // 显示名
        public int seed = 20261225;                  // 随机种子（装饰物散布用，保证多端一致）
        public float halfX = 7.4f;                   // 场地半宽（X），与服务端 HIDE.halfX 一致
        public float halfZ = 6.4f;                   // 场地半深（Z），与服务端 HIDE.halfZ 一致
        public float wallHeight = 3.2f;
        public float wallThickness = 0.3f;
        public float floorThickness = 0.15f;
        public string floorColor = "#ffe7c4";
        public string wallColor = "#ffb8d0";
        public string accentColor = "#9b7bff";
        public MapObstacle[] obstacles;              // 障碍/掩体（含可藏身道具）
        public MapHideSpot[] hideSpots;              // 藏身点（与 obstacles 中的 hideSpot 一一对应）
        public Vector2[] hiderSpawns;                // 躲藏者出生点（服务端环绕圆：r=1.15）
        public Vector2 seekerSpawn;                  // 抓捕者出生点（服务端为 0,0）
        public float hiderSpawnRadius = 1.15f;
        public float hiderSpawnAngle = 0.6f;
    }

    /// <summary> 掩体/道具类型。与 /tmp/pending-hide hide.js 的 prop.type 对齐：0 木桶 1 灌木 2 木箱。 </summary>
    public enum ObstacleType {
        Barrel = 0,   // 木桶
        Bush = 1,     // 灌木
        Crate = 2,    // 木箱
        Shelf = 3,    // 货架（纯掩体，不可藏身）
        Table = 4,    // 桌子（纯掩体）
    }

    [Serializable]
    public class MapObstacle {
        public string id;                 // 对象 id（调试/同步用）
        public ObstacleType type;         // 类型
        public float x;                   // 中心 X
        public float z;                   // 中心 Z
        public float w = 1f;              // 宽（X 方向）
        public float d = 1f;              // 深（Z 方向）
        public float h = 1f;              // 高
        public float rotY;                // 绕 Y 旋转（度，仅视觉/纯掩体）
        public int hideIdx = -1;          // 可藏身道具索引：与服务端 HIDE.props 下标一致；-1 表示不可藏身
        public int propType = -1;         // 服务端 prop.type（0/1/2），不可藏身时为 -1
        public string color;              // 覆盖色（空则按类型默认色）
    }

    [Serializable]
    public class MapHideSpot {
        public int propIdx;               // 服务端 HIDE.props 下标
        public int propType;              // 0 木桶 1 灌木 2 木箱
        public string propName;           // 木桶/灌木/木箱
        public float x;
        public float z;
        public float rotY;
    }
}

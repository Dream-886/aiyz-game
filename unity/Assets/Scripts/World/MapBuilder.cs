using System.Collections.Generic;
using UnityEngine;

namespace SweetOnline {
    /// <summary>
    /// 按 MapData 用 Unity 基础体生成 3D 场景（不依赖外部资源）：
    /// 地板、四面外墙、掩体（木桶/灌木/木箱/货架/桌子）、藏身点标记（透明光环）。
    /// 所有对象挂在返回的根节点下，坐标与 MapData 的 XZ 平面一致。
    /// </summary>
    public static class MapBuilder {
        static Material floorMat, wallMat, accentMat, trimMat;
        static readonly Dictionary<string, Material> matCache = new Dictionary<string, Material>();

        /// <summary> 生成地图根节点。parent 为 null 时挂到场景根。 </summary>
        public static GameObject Build(MapData map, Transform parent = null) {
            if (map == null) map = MapCatalog.CandyWarehouse();
            var root = new GameObject("Map_" + map.id);
            if (parent != null) root.transform.SetParent(parent, false);

            BuildFloor(root.transform, map);
            BuildWalls(root.transform, map);
            BuildObstacles(root.transform, map);
            BuildHideMarkers(root.transform, map);
            return root;
        }

        static Material Mat(Color c, float smoothness = 0.15f) {
            string key = ColorUtility.ToHtmlStringRGB(c) + "|" + smoothness;
            Material m;
            if (matCache.TryGetValue(key, out m) && m != null) return m;
            m = SweetMat.New(c, smoothness, 0f);
            if (m == null) return null;
            matCache[key] = m;
            return m;
        }

        static Color Parse(string hex, Color fallback) {
            Color c;
            if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out c)) return c;
            return fallback;
        }

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat) {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        static void BuildFloor(Transform root, MapData map) {
            float w = map.halfX * 2f, d = map.halfZ * 2f;
            var floor = Prim(PrimitiveType.Cube, "Floor", root, new Vector3(0f, -map.floorThickness * 0.5f, 0f),
                new Vector3(w, map.floorThickness, d), Mat(Parse(map.floorColor, new Color(1f, 0.9f, 0.77f)), 0.05f));
            floor.GetComponent<Collider>().enabled = true;

            // 地面装饰：中心圆形舞台 + 四角糖果色块（纯视觉，无碰撞）
            Prim(PrimitiveType.Cylinder, "Stage", root, new Vector3(0f, 0.02f, 0f), new Vector3(4.2f, 0.02f, 4.2f), Mat(new Color(1f, 0.92f, 0.72f), 0.1f)).GetComponent<Collider>().enabled = false;
            Prim(PrimitiveType.Cylinder, "StageRim", root, new Vector3(0f, 0.03f, 0f), new Vector3(4.5f, 0.01f, 4.5f), Mat(new Color(1f, 0.78f, 0.35f), 0.2f)).GetComponent<Collider>().enabled = false;

            // 地面棋盘格：浅色小方块铺在舞台外（装饰）
            Material tileA = Mat(new Color(1f, 0.93f, 0.82f), 0.02f);
            Material tileB = Mat(new Color(1f, 0.86f, 0.72f), 0.02f);
            int nx = 14, nz = 12;
            float tw = w / nx, td = d / nz;
            for (int ix = 0; ix < nx; ix++) {
                for (int iz = 0; iz < nz; iz++) {
                    if ((ix + iz) % 2 == 1) continue;
                    float cx = -map.halfX + (ix + 0.5f) * tw, cz = -map.halfZ + (iz + 0.5f) * td;
                    if (Mathf.Abs(cx) < 2.4f && Mathf.Abs(cz) < 2.4f) continue; // 舞台下不铺
                    var tile = Prim(PrimitiveType.Quad, "Tile", root, new Vector3(cx, 0.005f, cz), new Vector3(tw * 0.92f, 1f, td * 0.92f), tileA);
                    tile.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    tile.GetComponent<Collider>().enabled = false;
                }
            }
        }

        static void BuildWalls(Transform root, MapData map) {
            Color wc = Parse(map.wallColor, new Color(1f, 0.72f, 0.82f));
            Color ac = Parse(map.accentColor, new Color(0.61f, 0.48f, 1f));
            Material wall = Mat(wc, 0.05f), accent = Mat(ac, 0.1f);
            float h = map.wallHeight, t = map.wallThickness;
            float w = map.halfX * 2f + t * 2f, d = map.halfZ * 2f + t * 2f;
            // 四面墙（碰撞体保留，玩家不能穿出去；服务端也会 clamp 到 halfX/halfZ）
            Prim(PrimitiveType.Cube, "Wall_N", root, new Vector3(0f, h * 0.5f, map.halfZ + t * 0.5f), new Vector3(w, h, t), wall);
            Prim(PrimitiveType.Cube, "Wall_S", root, new Vector3(0f, h * 0.5f, -map.halfZ - t * 0.5f), new Vector3(w, h, t), wall);
            Prim(PrimitiveType.Cube, "Wall_E", root, new Vector3(map.halfX + t * 0.5f, h * 0.5f, 0f), new Vector3(t, h, d), wall);
            Prim(PrimitiveType.Cube, "Wall_W", root, new Vector3(-map.halfX - t * 0.5f, h * 0.5f, 0f), new Vector3(t, h, d), wall);
            // 墙顶糖果色装饰压条
            float band = 0.18f;
            Prim(PrimitiveType.Cube, "Trim_N", root, new Vector3(0f, h + band * 0.5f, map.halfZ + t * 0.5f), new Vector3(w + 0.2f, band, t + 0.2f), accent).GetComponent<Collider>().enabled = false;
            Prim(PrimitiveType.Cube, "Trim_S", root, new Vector3(0f, h + band * 0.5f, -map.halfZ - t * 0.5f), new Vector3(w + 0.2f, band, t + 0.2f), accent).GetComponent<Collider>().enabled = false;
            Prim(PrimitiveType.Cube, "Trim_E", root, new Vector3(map.halfX + t * 0.5f, h + band * 0.5f, 0f), new Vector3(t + 0.2f, band, d + 0.2f), accent).GetComponent<Collider>().enabled = false;
            Prim(PrimitiveType.Cube, "Trim_W", root, new Vector3(-map.halfX - t * 0.5f, h + band * 0.5f, 0f), new Vector3(t + 0.2f, band, d + 0.2f), accent).GetComponent<Collider>().enabled = false;
        }

        static void BuildObstacles(Transform root, MapData map) {
            var parent = new GameObject("Obstacles").transform;
            parent.SetParent(root, false);
            if (map.obstacles == null) return;
            foreach (var o in map.obstacles) {
                GameObject go = null;
                switch (o.type) {
                    case ObstacleType.Barrel: go = BuildBarrel(parent, o); break;
                    case ObstacleType.Bush: go = BuildBush(parent, o); break;
                    case ObstacleType.Crate: go = BuildCrate(parent, o); break;
                    case ObstacleType.Shelf: go = BuildShelf(parent, o); break;
                    case ObstacleType.Table: go = BuildTable(parent, o); break;
                }
                if (go != null) {
                    go.name = "Obstacle_" + (string.IsNullOrEmpty(o.id) ? o.type.ToString() : o.id);
                    go.transform.localPosition = new Vector3(o.x, 0f, o.z);
                    go.transform.localRotation = Quaternion.Euler(0f, o.rotY, 0f);
                }
            }
        }

        static GameObject BuildBarrel(Transform parent, MapObstacle o) {
            Color c = Parse(o.color, new Color(0.79f, 0.51f, 0.29f));
            var go = new GameObject("Barrel");
            go.transform.SetParent(parent, false);
            float r = o.w * 0.5f, h = o.h;
            Prim(PrimitiveType.Cylinder, "Body", go.transform, new Vector3(0f, h * 0.5f, 0f), new Vector3(r * 2f, h * 0.5f, r * 2f), Mat(c, 0.1f));
            // 金属箍
            Material band = Mat(new Color(0.45f, 0.45f, 0.5f), 0.5f);
            Prim(PrimitiveType.Cylinder, "Hoop1", go.transform, new Vector3(0f, h * 0.25f, 0f), new Vector3(r * 2.08f, 0.04f, r * 2.08f), band).GetComponent<Collider>().enabled = false;
            Prim(PrimitiveType.Cylinder, "Hoop2", go.transform, new Vector3(0f, h * 0.75f, 0f), new Vector3(r * 2.08f, 0.04f, r * 2.08f), band).GetComponent<Collider>().enabled = false;
            return go;
        }

        static GameObject BuildBush(Transform parent, MapObstacle o) {
            Color c = Parse(o.color, new Color(0.31f, 0.79f, 0.48f));
            var go = new GameObject("Bush");
            go.transform.SetParent(parent, false);
            float w = o.w, h = o.h;
            Material m = Mat(c, 0.05f), dark = Mat(new Color(0.22f, 0.62f, 0.38f), 0.05f);
            Prim(PrimitiveType.Sphere, "Leaf1", go.transform, new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h * 1.1f, w), m);
            Prim(PrimitiveType.Sphere, "Leaf2", go.transform, new Vector3(w * 0.32f, h * 0.42f, w * 0.2f), new Vector3(w * 0.6f, h * 0.7f, w * 0.6f), dark).GetComponent<Collider>().enabled = false;
            Prim(PrimitiveType.Sphere, "Leaf3", go.transform, new Vector3(-w * 0.3f, h * 0.45f, -w * 0.18f), new Vector3(w * 0.62f, h * 0.72f, w * 0.62f), dark).GetComponent<Collider>().enabled = false;
            return go;
        }

        static GameObject BuildCrate(Transform parent, MapObstacle o) {
            Color c = Parse(o.color, new Color(0.85f, 0.64f, 0.36f));
            var go = new GameObject("Crate");
            go.transform.SetParent(parent, false);
            float w = o.w, h = o.h;
            Prim(PrimitiveType.Cube, "Box", go.transform, new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, w), Mat(c, 0.05f));
            // 木条边框
            Material dark = Mat(new Color(0.62f, 0.44f, 0.22f), 0.05f);
            Prim(PrimitiveType.Cube, "EdgeTop", go.transform, new Vector3(0f, h - 0.04f, 0f), new Vector3(w + 0.04f, 0.08f, w + 0.04f), dark).GetComponent<Collider>().enabled = false;
            Prim(PrimitiveType.Cube, "EdgeMid", go.transform, new Vector3(0f, h * 0.5f, 0f), new Vector3(w + 0.04f, 0.08f, w + 0.04f), dark).GetComponent<Collider>().enabled = false;
            return go;
        }

        static GameObject BuildShelf(Transform parent, MapObstacle o) {
            Color c = Parse(o.color, new Color(0.71f, 0.55f, 1f));
            var go = new GameObject("Shelf");
            go.transform.SetParent(parent, false);
            float w = o.w, h = o.h, d = o.d;
            Material frame = Mat(c, 0.2f), board = Mat(new Color(1f, 0.96f, 0.88f), 0.05f);
            // 侧板
            Prim(PrimitiveType.Cube, "SideL", go.transform, new Vector3(-w * 0.5f, h * 0.5f, 0f), new Vector3(0.08f, h, d), frame);
            Prim(PrimitiveType.Cube, "SideR", go.transform, new Vector3(w * 0.5f, h * 0.5f, 0f), new Vector3(0.08f, h, d), frame);
            // 背板
            Prim(PrimitiveType.Cube, "Back", go.transform, new Vector3(0f, h * 0.5f, -d * 0.5f + 0.04f), new Vector3(w, h, 0.04f), frame);
            // 层板
            Material pastel = Mat(new Color(1f, 0.93f, 0.82f), 0.05f);
            for (int i = 0; i < 3; i++) {
                float y = 0.35f + i * (h - 0.5f) / 2.6f;
                Prim(PrimitiveType.Cube, "Board" + i, go.transform, new Vector3(0f, y, 0f), new Vector3(w - 0.1f, 0.05f, d - 0.06f), board).GetComponent<Collider>().enabled = false;
                // 层板上的小糖果盒装饰
                for (int k = 0; k < 3; k++) {
                    if ((i + k) % 2 == 0) continue;
                    float bx = -w * 0.3f + k * w * 0.3f;
                    Prim(PrimitiveType.Cube, "Item", go.transform, new Vector3(bx, y + 0.18f, 0f), new Vector3(0.28f, 0.28f, 0.28f), pastel).GetComponent<Collider>().enabled = false;
                }
            }
            return go;
        }

        static GameObject BuildTable(Transform parent, MapObstacle o) {
            Color c = Parse(o.color, new Color(1f, 0.85f, 0.54f));
            var go = new GameObject("Table");
            go.transform.SetParent(parent, false);
            float w = o.w, h = o.h, d = o.d;
            Material top = Mat(c, 0.1f), leg = Mat(new Color(0.85f, 0.62f, 0.36f), 0.1f);
            Prim(PrimitiveType.Cube, "Top", go.transform, new Vector3(0f, h - 0.04f, 0f), new Vector3(w, 0.08f, d), top);
            float lx = w * 0.5f - 0.1f, lz = d * 0.5f - 0.1f, lh = h - 0.08f;
            Prim(PrimitiveType.Cube, "Leg1", go.transform, new Vector3(-lx, lh * 0.5f, -lz), new Vector3(0.1f, lh, 0.1f), leg).GetComponent<Collider>().enabled = false;
            Prim(PrimitiveType.Cube, "Leg2", go.transform, new Vector3(lx, lh * 0.5f, -lz), new Vector3(0.1f, lh, 0.1f), leg).GetComponent<Collider>().enabled = false;
            Prim(PrimitiveType.Cube, "Leg3", go.transform, new Vector3(-lx, lh * 0.5f, lz), new Vector3(0.1f, lh, 0.1f), leg).GetComponent<Collider>().enabled = false;
            Prim(PrimitiveType.Cube, "Leg4", go.transform, new Vector3(lx, lh * 0.5f, lz), new Vector3(0.1f, lh, 0.1f), leg).GetComponent<Collider>().enabled = false;
            return go;
        }

        static void BuildHideMarkers(Transform root, MapData map) {
            if (map.hideSpots == null) return;
            var parent = new GameObject("HideMarkers").transform;
            parent.SetParent(root, false);
            Material marker = Mat(new Color(1f, 0.95f, 0.6f), 0.1f);
            if (marker != null && marker.HasProperty("_Mode")) {
                marker.SetFloat("_Mode", 3f); // transparent
                marker.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                marker.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                marker.SetInt("_ZWrite", 0);
                marker.DisableKeyword("_ALPHATEST_ON");
                marker.EnableKeyword("_ALPHABLEND_ON");
                marker.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                marker.renderQueue = 3000;
                marker.color = new Color(1f, 0.95f, 0.6f, 0.35f);
            }
            foreach (var s in map.hideSpots) {
                // 藏身点：道具脚下一圈半透明光环（不可碰撞）
                var ring = Prim(PrimitiveType.Cylinder, "HideSpot_" + s.propIdx, parent, new Vector3(s.x, 0.04f, s.z), new Vector3(1.7f, 0.01f, 1.7f), marker);
                ring.GetComponent<Collider>().enabled = false;
                ring.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }
}

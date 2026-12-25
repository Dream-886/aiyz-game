# Kenney CC0 模型使用手册 (v1.1.2)

本项目使用 Kenney 提供的 CC0 开源低模资源。所有资源已放置在 `Assets/Resources/Models/kenney/` 下，通过 `KenneyModels.Spawn` 统一加载。

## 1. 资源路径与类目

| Kit 类别 | 资源路径前缀 | 核心模型建议 | 适用模式 |
| :--- | :--- | :--- | :--- |
| **Platformer** | `Models/kenney/platformer/` | `character-oobi` (蛋仔), `coin-gold`, `crate`, `platform`, `spring`, `flag` | 酷跑, 闯关, 迷宫 |
| **Racing** | `Models/kenney/racing/` | `barrierRed`, `flagCheckers`, `roadStraight` | 酷跑, 枪战 |
| **Food** | `Models/kenney/food/` | `donut`, `cake`, `candy`, `cookie` | 躲猫猫(伪装物) |
| **Characters**| `Models/kenney/blocky-characters/` | 各种低模角色 (FBX) | 枪战 (NPC/敌人) |

## 2. 快捷调用示例 (C#)

```csharp
// 生成一个蛋仔角色 (缩放 1.0)
GameObject egg = KenneyModels.Spawn("Models/kenney/platformer/character-oobi", pos, 0f, 1.0f, root);

// 生成一个金币 (缩放 0.5)
GameObject coin = KenneyModels.Spawn("Models/kenney/platformer/coin-gold", pos, 0f, 0.5f, root);

// 生成一个红路障 (Racing Kit)
GameObject barrier = KenneyModels.Spawn("Models/kenney/racing/barrierRed", pos, 90f, 1.0f, root);
```

## 3. 材质与调色板 (Colormaps)
每个 Kit 对应一张 `colormap_{kit}.png`。`KenneyModels` 会自动根据路径前缀加载对应的调色板，并赋予 `Standard` 材质，确保模型呈现出糖果色而非白模。

- **Platformer**: `colormap_platformer.png` (主色调：黄/绿/蓝)
- **Racing**: `colormap_racing.png` (主色调：红/白/灰)
- **Food**: `colormap_food.png` (主色调：粉/褐/奶油)

## 4. 注意事项
- **模型尺寸**：FBX 原始尺寸不一，调用时请根据预览效果调整 `scale` 参数（通常在 0.5 ~ 2.0 之间）。
- **朝向**：模型默认正前方为 Z 轴。
- **性能**：所有模型通过共享材质缓存，减少 DrawCall。

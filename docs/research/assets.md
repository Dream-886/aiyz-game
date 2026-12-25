# CC0 可商用低模素材清单（甜蜜联机）

> 调查日期：2026-12-25。所有素材许可均为 **CC0 1.0（可商用、免署名）**，已下载到 `.research/assets/`（仅调研用，未进 unity/Assets）。

## 1. Kenney 四个 Kit（已下载解压，均含 FBX / OBJ / GLB 三种格式）

Unity（Built-in 管线）**直接用 FBX 目录即可，无需转换**；GLB 备用（如用 GLB 需装 `com.unity.cloud.gltf` (glTFast) 包）。

| 包 | 体积 | 模型数 | 下载页 | 关键模型 | 适合模式 |
|---|---|---|---|---|---|
| platformer-kit 4.1 | 13.0MB | 153 | https://kenney.nl/assets/platformer-kit | 5 个蛋形角色(oobi/oodi/ooli/oopi/oozi)、coin-gold/silver/bronze、crate(-strong)、spring、platform(-ramp/-fortified)、flag、star、jewel、heart、key、chest、spike-block、trap-spikes、saw、hedge、fence-straight、tree(-pine)、barrel、ladder、conveyor-belt、arrow | 酷跑、闯关、迷宫（全模式通用） |
| racing-kit | 17.4MB | 112 | https://kenney.nl/assets/racing-kit | roadStart、barrierRed/White/Wall、flagCheckers、道路件、赛车 | 酷跑（跑道围栏/路障/终点旗） |
| food-kit | 13.0MB | 200 | https://kenney.nl/assets/food-kit | donut(-sprinkles)、cupcake、candy-bar、cookie、cake-birthday、ice 系列 | 酷跑/躲猫猫糖果装饰（蛋仔糖果风最搭） |
| blocky-characters 2.0 | 12.3MB | 18 角色带动画 | https://kenney.nl/assets/blocky-characters | character-a~r 方块小人（带骨骼动画） | 枪战 NPC、躲猫猫伪装物 |

许可文件在每个包内 `License.txt`：Creative Commons Zero，注明“商用免费，署名可选（建议感谢 Kenney）”。

## 2. mintdotgg/free-low-poly-models（已 clone，48.7MB）

- 地址：https://github.com/mintdotgg/free-low-poly-models（本仓库是 Kenney + Quaternius 精选合集，`models.json` 带 272 条元数据：出处、三角数、尺寸、CC0-1.0）
- 格式：**仅 GLB**（`glb/` 目录，31.4MB）。进 Unity 二选一：装 glTFast 包，或用 Blender 批转 FBX。
- 可用亮点：
  - 怪物/生物（躲猫猫伪装、枪战敌人）：low-poly-ghost-character、low-poly-fantasy-slime、low-poly-ninja-slime、cute-low-poly-dinosaur、t-rex 等 60+ 角色
  - 枪械偏少：flare-gun、pirate-cannon、cannonball（枪战主力建议用 Kenney blocky-characters + 程序化枪模，或后续补 Quaternius Ultimate Guns 包）
  - 装饰：cactus-monster、alien-tree、食品/街景/建筑 27+ 类

## 3. Quaternius 官网（未打包下载，按需取）

- 地址：https://quaternius.com ，全站许可 **CC0**（页面注明 Creative Commons Zero）
- 相关包：Platformer Game Kit（platformer 关卡件+角色）、Ultimate Guns Pack（FPS 枪模，补枪战）、Cute Animated Monsters、Ultimate Food Pack、Modular Platformer Pack
- 下载方式：官网打包走 itch.io / Patreon 链接，无稳定直链 zip；需要时从 itch.io 页面手动下载，或直接用上面 mintdotgg 合集（就是从这些包抽的）。

## 4. Kenney 直链下载说明（给 CI/脚本用）

kenney.nl 的下载是带签名的时效链接，**不能直接 curl 页面上的 zip**：
1. GET 资产页，取 `data-download-id`（hex，即 `assets/<slug>`）；
2. 真链为 `https://kenney.nl/download/<hex-id>/<sha>?expires=<unix>`，签名需经浏览器点击「Continue without donating...」后由 JS 生成；
3. 建议：CI 或脚本用 Playwright/浏览器流拿到链接；或一次性把 zip 提交到我们自己的存储，从 `game.aiyz.cloud` 分发。

## 5. 各模式素材落地方案

| 模式 | 用包 | 具体替换 |
|---|---|---|
| 酷跑 | platformer-kit + racing-kit + food-kit | 跑道=block-grass-long / roadStraight；金币=coin-gold；障碍=crate、barrierRed；跳板=spring / block-grass-large-slope；终点=flag / flagCheckers；路旁装饰=fence-straight、tree、donut、candy-bar |
| 闯关 | platformer-kit | 平台=platform 系列、crate-item(问号箱)、key+lock、chest、star(收集)、trap-spikes(危险)、ladder |
| 枪战 | blocky-characters + mintdotgg | 对手=blocky 角色 + flare-gun；靶子=slime/monster 系列；场地装饰=racing-kit 围栏 |
| 迷宫 | platformer-kit | 墙=hedge(-corner) / brick / block-grass-narrow 拼接；出口=flag；装饰=tree、mushrooms |
| 躲猫猫场景 | food-kit + mintdotgg | 伪装物=donut/cupcake/cake/箱桶(barrel/chest)；猎人用 blocky-characters |

导入步骤（每包）：`Assets/Models/<kit>/` 放 FBX → FBX Scale Factor 检查(通常 1) → 统一材质用包内 `Textures/` 的调色板贴图（单张 palette，共享材质省 drawcall）→ 预制体化。

## 6. 蛋仔风美术规范（给场景/UI 统一用）

- **主配色**（参考 designs/v4）：粉 #ff7db4 · 黄 #ffd23f · 薄荷 #4ee3b0 · 蓝 #4aa8ff · 紫 #9b7bff；草地用高饱和薄荷绿，天空亮蓝渐变
- **造型**：一切圆角——角色 1:1.1 头身比、蛋形无四肢摆动靠挤压拉伸动画；箱子/平台倒角；UI 大圆角(24px+)厚描边
- **场景元素**：糖果/甜品装饰点缀（每 8~10 米一件）、云朵浮岛、气球；障碍红白条纹或糖果色撞色
- **光照**：亮环境光 + 柔和主平行光，阴影浅淡；禁用写实深色阴影

## 7. 待办与已交付

### 已交付：蛋仔风 UI 素材（第二批，PIL 手绘，透明底 PNG）
- 生成脚本：`designs/ui-assets/make_ui_assets.py`（可重跑/改色再生成）；校验脚本 `check_assets.py`
- 位置：`designs/ui-assets/`（已同步一份到 `unity/Assets/Resources/Textures/ui/`，15 个文件）
- 清单：
  - 按钮 512×512：`jump.png`(薄荷/上箭头)、`slide.png`(蓝/下箭头)、`back.png`(粉/返回)、`pause.png`(黄/暂停)、`settings.png`(蓝/齿轮)
  - 图标 512×512：`coin.png`(金币)、`timer.png`(计时器)、`star_on.png`/`star_off.png`(星星评分两档)、`trophy.png`(奖杯)
  - 面板：`panel_result.png`(900×560 圆角白卡+粉描边+糖果圆点)、`hud_pill.png`(640×140 半透明白胶囊)
  - 装饰条：`deco_bunting.png`(彩旗)、`deco_clouds.png`(云朵)、`deco_fence.png`(糖果围栏，各 1200 宽，可九宫格平铺)
- 风格：糖果五色（粉#ff7db4/黄#ffd23f/薄荷#4ee3b0/蓝#4aa8ff/紫#9b7bff）+ 粗白描边 + 圆角；总览图 `designs/ui-assets/overview.png`

### 待办
- 概念图 3 张（酷跑）**仍未出**：Fish Pocket 余额不足（402，本次重试仍失败），余额恢复后重试生成到 `docs/research/art/coolrun-concepts/`
- 概念图构图要求已备好：16:9 横屏、后追相机、三跑道、金币弧、红白障碍箱、跳板、糖果围栏、右下跳键左下摇杆、顶部 HUD

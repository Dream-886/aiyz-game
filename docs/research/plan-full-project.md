# 甜蜜联机完整 Unity 工程迁移评估

## 最终路线

保留 Unity 6000.3.31f1、Built-in 管线和现有单场景入口。不开源许可不明确的 EmotionsGame、Trash Dash 不搬代码或资源。Tusmo 只有 19 个脚本，没有场景、预制体、模型和贴图，不作为工程底座，仅参考三跑道操作手感。

酷跑样板采用 Kenney CC0 低模资源，资源放入 `Assets/Resources/Models/kenney`，FBX 由 `Resources.Load` 自动进入 Player 包。调色板放入 `Assets/Resources/Textures/colormap_*.png`，由 `KenneyModels` 统一创建 Built-in Standard 材质。保留现有登录、大厅、商城、签到、活动和躲猫猫 WS 接入，酷跑样板先验证完整工程结构、资源加载、页面生命周期和移动端相机。

## 资源映射

| 模式 | Kenney 资源 | 用途 |
| --- | --- | --- |
| 酷跑 | platformer-kit 的角色、金币、箱子、弹簧、平台、旗子、尖刺、围栏、树、草块，加 racing-kit 的路障和终点旗，加 food-kit 的甜品 | 三跑道、金币、低矮障碍、高栏、终点和环境装饰 |
| 枪战 | blocky-characters 的角色，加 platformer-kit 的箱子和围栏，加 food-kit 的甜品靶场装饰 | 玩家、靶子、掩体和场景装饰 |
| 闯关 | platformer-kit 的角色、平台、弹簧、金币、旗子、尖刺、树和围栏 | 平台碰撞、检查点、收集物和终点 |
| 迷宫 | platformer-kit 的角色、围栏、树、箱子，加 food-kit 的糖果装饰 | 迷宫墙、出口、环境和玩家 |
| 躲猫猫 | food-kit 的甜品、platformer-kit 的箱子、木桶、灌木和货架类资源 | 可藏身道具和糖果仓库掩体 |

## 工程结构

```text
Assets/
  Scenes/Main.unity
  Prefabs/Characters/
  Prefabs/Gameplay/
  Models/Characters/
  Models/Environment/
  Materials/
  Textures/UI/
  Audio/Music/
  Audio/SFX/
  Resources/Models/kenney/
  Resources/Textures/colormap_*.png
  Scripts/Core/
  Scripts/Screens/
  Scripts/World/
```

## 构建与生命周期

`Build.BuildIOS()` 在构建前统计 `Resources/Models` 下的 FBX 和 `Resources/Textures` 下的 `colormap_*.png`，缺失时输出 Warning。Unity 会自动把 `Resources` 资源打入 Player 包，无需额外拷贝步骤。`Standard`、`Sprites/Default`、`UI/Default` 继续加入 Always Included Shaders，`Resources/Materials/BaseStd.mat` 继续保留。

所有运行时 3D 对象挂到当前页面的 RuntimeWorld 根节点，页面销毁时销毁根节点并恢复 WorldStage、主相机位置和 FOV。GameScreen 销毁时发送 `queue.leave`、释放 WebSocket、销毁地图和玩家、清空远端玩家。

## 阶段

1. 导入 Kenney CC0 FBX、调色板和模型加载器，先完成酷跑资源加载与三跑道样板。
2. 在 Unity 编辑器中验证酷跑的换道、跳跃、滑行、金币、障碍、加速、后追相机和结算。
3. 把已验证的资源映射推广到枪战、闯关、迷宫和躲猫猫，保持每个页面独立 RuntimeWorld。
4. 验证登录→大厅→模式选择→对局→结算完整流程与中文字体、横屏布局、Shader、内存和重复进入清理。
5. 使用 Codemagic `unity-ios-unsigned` 生成未签名 IPA，核对版本号、Bundle ID、横屏配置和包内资源。

## 风险与验证状态

EmotionsGame、Trash Dash 没有可直接使用的项目级许可证。JumpRace3D 为 MIT 且版本较旧，只作参考。当前环境没有 Unity 编辑器，本轮仅完成代码静态检查和构建脚本自检逻辑，尚未声称 Unity 编译、运行或 iOS 真机验证通过。

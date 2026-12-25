# Tusmo（HHqZz/Tusmo）酷跑样板底子评估

- 评估人：千问 · 2026-12-25
- 仓库：https://github.com/HHqZz/Tusmo（默认分支 main，commit b18ee045）
- 许可：**Unlicense（公有领域）**，可任意复制、修改、商用、闭源 —— 许可零风险
- 星标：0★；仓库体积约 1.7 MB；仓库文件总数 **27 个**（19 个 .cs，约 3.5 万字节）

> 评估方式说明：本机直连 github.com 超时（网络原因），未能 `git clone` 到 `.research/tusmo`，
> 改为通过 GitHub API（tree + raw 文件逐个读取）完成全量评估，覆盖了仓库全部 27 个文件中的关键文件。
> `.research/tusmo` 目录未建立，无残留文件。

## 结论（先说重点）

**Tusmo 不能当「完整工程底子」，它连 Unity 工程都不是。**

- 仓库里**没有** ProjectVersion.txt、**没有** Packages/manifest.json、**没有**任何场景（.unity）、
  预制体（.prefab）、模型、贴图、材质、音频。
- 只有：19 个 C# 脚本 + 2 个残缺的 ProjectSettings 文件 + README/TESTING/package.json/setup.sh。
- README 自己承认：要在 Unity 编辑器里手动 New Scene、手动建 GameManager/Cube Player/Canvas，
  再手动挂脚本、手动接引用。**它是「脚本包 + 搭建说明书」，不是游戏工程。**
- 代码质量：脚本注释一半是法语、一半是中文（多人拼贴痕迹），逻辑非常浅（多数模式脚本 1.5–2 KB），
  SubwaySurfersMode 的 `GenerateUrbanEnvironment()` 是空方法；无跳跃/滑行的完整实现（README 宣称的功能与代码不完全对得上）；
  ObjectPool 的取还逻辑有 bug（pool 空时 Dequeue 会抛异常）；UI 用反射找 TMP/Text 组件，绕了一圈。
- 之前群里说它是「Unity 6.4 完整工程、10 种跑酷模式」——**这个前提不成立**，需要修正决策。

## 仓库结构（全量）

```
Tusmo/
├─ Assets/Scripts/           # 唯一实质内容，19 个 .cs
│   ├─ GameModeBase.cs        (761 B)  模式抽象基类：speed/score 计时
│   ├─ GameModeManager.cs     (8.7 KB) 10 模式切换 + 相机 Lerp 过渡 + 12s 自动轮播
│   ├─ PlayerController.cs    (5.5 KB) 输入分发（键盘 + 粗糙的 Swipe 检测）
│   ├─ SubwaySurfersMode.cs   (2.0 KB) 三跑道：换道、障碍随机生成、相机跟随
│   ├─ TempleRunMode.cs / DoodleJumpMode.cs / JetpackJoyrideMode.cs /
│   │  FlappyBirdMode.cs / AltoAdventureMode.cs / GeometryDashMode.cs /
│   │  CrossyRoadMode.cs / VectorMode.cs / SonicDashMode.cs   其余 8 个模式（各 ~2 KB，都很浅）
│   ├─ ObjectPool.cs          (1.0 KB) 对象池（有 bug）
│   ├─ Obstacle.cs            (359 B)  触发碰撞 → GameOver
│   ├─ UIManager.cs           (2.3 KB) 反射找 TMP/uGUI Text 更新分数
│   ├─ SoundManager.cs / PerformanceManager.cs / TestSetup.cs
├─ ProjectSettings/           # 仅 AudioManager.asset、GraphicsSettings.asset（GraphicsSettings 无 URP，Built-in）
├─ README.md / TESTING.md / setup.sh / package.json / LICENSE
```

## 可复用文件清单

| 路径 | 用途 | 复用价值 |
|---|---|---|
| Assets/Scripts/ObjectPool.cs | 障碍/金币对象池思路 | 思路可参考，代码需重写（现有实现有 bug） |
| Assets/Scripts/SubwaySurfersMode.cs | 三跑道换道 + 相机跟随的参数手感（laneWidth=3、相机 0,5,-10、俯角 15°） | 参数可抄，代码要重写 |
| Assets/Scripts/GameModeManager.cs | 相机 Lerp 过渡写法 | 思路参考 |
| 其余脚本 | — | 不建议复用（浅、且部分逻辑与我们的联机/结算流程冲突） |

**没有任何美术/场景资源可借**：0 个 prefab、0 个 model、0 个贴图、0 个场景。

## 对照：therabbithd/EmotionsGame（API 顺手查的）

378 个文件：55 .cs、20 prefab、10 FBX 模型、12 材质、5 场景、46 asset，**是个真·完整 Unity 工程**
（Unity 6 + URP + 敌人/道具/关卡系统），但**无 LICENSE 文件**，法律上默认「保留所有权利」，不能直接入仓，
只能联系作者授权或借鉴结构。若要大样本可再看 deadlykam/JumpRace3D 等。

## 移植可行性（如果只抄代码思路）

Tusmo 脚本本身依赖极少（无 URP、GraphicsSettings 是 Built-in、UI 兼容 uGUI Text），
理论上 19 个 .cs 直接丢进我们 Unity 6000.3.31f1 工程即可编译（无需新包、无 TMP 硬依赖）。
但因为它没有场景/模型/预制体，**移植它 ≈ 自己从零写酷跑**，只多了 ~1500 行浅逻辑参考，收益很低。

## 建议（给大肥鱼）

1. **不要以 Tusmo 为底子**，宣传的「完整工程」与实际不符。
2. 若坚持「拿完整开源工程改」：EmotionsGame 结构最像，但**必须先解决许可**（无 LICENSE，需作者授权，或只用其结构不用其资源）；可再补查 JumpRace3D、Trash Dash（无许可）做对比。
3. 更务实的路线：**保持我们纯代码 Unity 工程 + CC0 低模（Kenney/Quaternius）**，酷跑按 Trash Dash 的公开设计（三跑道、换道/跳/滑、金币、障碍、后追相机）自己实现——Tusmo 的三个手感参数可以顺手抄走。这条路没有许可风险，且与我们的 CI（Codemagic 无界面）流程完全兼容。

## 风险与工作量

- 许可风险：Tusmo 无（Unlicense）；EmotionsGame 有（无 LICENSE）。
- 走建议 3（自己实现酷跑 + CC0 模型）：约 1–2 天出样板（含后追相机、三跑道、金币、障碍、手机滑动输入）。
- 走 EmotionsGame 底子：需先拿授权 + 迁 URP/TMP + 裁剪模式，估计 3–5 天且美术风格未必是蛋仔风。
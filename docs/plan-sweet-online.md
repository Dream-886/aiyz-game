# 甜蜜联机 · Unity 重写完整方案

> 基于现有可跑通的资产（Node + MySQL + WebSocket 服务端、Unity 6.3 iOS 出包管线、v3 3D 设计预览）制定，
> 吸收了分享方案里的情侣定位、小游戏合集平台、公共框架优先、AI 辅助开发等思路，并替换掉我们暂时用不上/要花钱的部分。

## 1. 产品定位

- **名称**：甜蜜联机（App 显示名 `甜蜜联机`；Unity 工程/可执行名 `SweetLink`；bundle id 沿用 `cloud.aiyz.game`）
- **定位**：情侣 / 好友双人实时联机 3D 卡通小游戏平台，先双人（2 人局），兼容 2-8 人
- **画风**：3D 卡通，圆润角色 + 夜晚庭院场景；UI 沿用 v3 预览的「深海军蓝 + 海克斯金 + 和平精英式大厅」
- **流程**：**启动动画** → 登录 → 大厅 → 模式选择 → 对局 → 结算 → 回大厅
- **slogan**：两个人一起玩，一起闯关，一起制造回忆。

## 2. 技术架构（沿用现有 + 少量自研）

| 层 | 方案 | 说明 |
| --- | --- | --- |
| 客户端 | Unity 6 LTS（6000.3.31f1）+ C# | 全代码生成 uGUI 界面与 3D 场景（不手摆预制体），CI 可验证 |
| 联机/业务后端 | 现有 Node.js + MySQL + WebSocket | `game.aiyz.cloud`：`/game-api`、`/game-ws`、`/admin`，已含账号/金币/签到/商城/活动/匹配/房间/结算/管理后台 |
| 打包 | Codemagic `mac_mini_m2` | Unity Personal 授权已打通，约 6-7 分钟出未签名 IPA |
| 分发 | 自己的服务器 | `https://game.aiyz.cloud/AiyzGame-unsigned.ipa` 同名覆盖，用户本地签名安装 |
| 资源 | CC0 3D 模型 + 程序化贴图 + Noto Sans SC | 全部进仓库，无外部付费服务 |

**与分享方案的差异（有意的取舍）**

- 不采用 Photon Fusion / ASP.NET Core / PostgreSQL / Redis：我们已有免费自控的 Node + MySQL + WS 房间，协议已跑通。
- 不一开始做 6 款小游戏、情侣小屋、宠物、商城皮肤特效：先立公共框架 + 第一款可玩。
- 保留其精华：情侣定位、公共房间/结算框架、每款小游戏只写玩法的接口、AI 编程流程、16 周节奏拆成阶段验收。

## 3. 功能范围

### 首发（MVP，先跑通）
- 启动动画：甜蜜联机 品牌 logo 动效（约 2.5-3 秒）→ 进登录
- 登录 / 注册：接现有 `/auth/login`、`/auth/register`、`/me`；记住 token 自动登录
- 大厅：头像/昵称/等级/经验/金币/点券；签到、商城、活动、我的；玩法卡；金色「开始匹配」
- 模式选择：躲猫猫（可玩）、跑酷/闯关/默契（敬请期待占位）
- 结算：胜负、金币、经验、排名
- 躲猫猫 3D：20.4×14.4m 庭院 + 15 个道具点 + 喷泉/石墙/树/灯；变身木桶/灌木/木箱、扫描、2-8 人（优先 2 人情侣局），与 v3 预览一致

### 二期
- 情侣系统：邀请码绑定、情侣关系、亲密度、情侣主页「我们的星球」、双人任务
- 第二款小游戏：双人跑酷或闯关（复用公共框架）
- 更多小游戏（默契问答、记忆翻牌、推推、雪球、密室等，按分享方案的清单挑选）

### 三期
- 情侣小屋、宠物、装扮皮肤、活动运营、管理后台扩展

## 4. 客户端架构（`unity/`）

```
unity/Assets/
  Editor/Build.cs          # CI：设置包名/版本/横屏/显示名；运行时生成场景并挂 SweetOnline.App
  Scripts/
    App.cs                 # 入口：初始化、页面状态机、切换
    Core/                  # Net(REST+WS)、Store(全局状态)、Theme(色板)、UiKit(程序化控件)、Audio
    Screens/               # Intro、Login、Lobby、Mode、Queue、Result、Profile、Checkin、Shop、Events
    Games/HideSeek/        # 3D 场景、角色、道具、摇杆、玩法（P2）
  Resources/Fonts/         # NotoSansSC-Regular/Bold（中文）
```

- 全代码生成 uGUI：CanvasScaler（参考 1566×720 横屏，自动适配安全区）；不依赖 Unity 编辑器手摆场景。
- 场景由 Build.cs 每次构建时生成（正交相机 + 空对象挂 `SweetOnline.App`）。
- 网络：`UnityWebRequest`（REST）+ `ClientWebSocket`（WS，沿用现有协议）。
- 色板/控件：沿用 v3 预览（深海军蓝底、海克斯金 #e8c477、圆角面板、金色 CTA、顶部标签栏）。

## 5. 服务端改动（增量，不动现有接口）

- 新增表：`couples`（user_a, user_b, since, intimacy）、`pair_invites`（code, from_user_id, expire_at）
- 新增接口：`/couple/invite`、`/couple/bind`、`/couple/info`、`/couple/unbind`
- 躲猫猫：恢复 `/tmp/pending-hide/` 的房间与规则（`hide.js`、`hideRoom.js`），`MODES` 启用 `hide`，`tryMatch` 用 `HideRoom`，`/config` 隐藏 `snake`
- 协议补充进 `docs/contract.md`；2 人局直接支持（现 2-8 人）

## 6. 路线图（每阶段出一个可安装 IPA 验收）

| 阶段 | 内容 | 验收 |
| --- | --- | --- |
| P0 ✅ | Unity 6.3 构建管线（Codemagic 激活 Personal 授权 → 未签名 IPA） | 已出空壳 IPA（10.35 MB） |
| P1（本次） | 改名「甜蜜联机」、启动动画 → 登录 → 大厅（含 我的/签到/商城/活动） | v1.1.0 IPA 可装、可登录、可看大厅 |
| P2 | 躲猫猫 Unity 3D 实机（场景/角色/摇杆/变身/扫描/联机），替换占位 | 两台手机可联机玩一局 |
| P3 | 情侣绑定 + 亲密度 + 双人任务；服务端 couples 表/接口 | 双方绑定成功、主页显示 |
| P4 | 第二款小游戏（跑酷/闯关）+ 公共游戏框架/结算 | 新玩法可玩 |
| P5 | 更多小游戏与运营（活动、皮肤、宠物/小屋） | 持续迭代 |

## 7. 美术资源

- 角色：CC0 可商用低模（Quaternius / KayKit / Kenney），带 Idle/Run 动画；后续可升级模型
- 场景：沿用 v3 的程序化贴图（草地、石板、木纹、树叶、石墙、水面）+ 木桶/灌木/木箱/喷泉/石墙/树/灯
- 字体：Noto Sans SC（已有 Regular + Bold）
- 所有素材放 `unity/Assets/Resources/` 或 `StreamingAssets/`

## 8. 风险与约定

- 不买服务：不用 Photon；Unity Personal 免费授权（启动有 Made with Unity 水印）；构建走 Codemagic 免费额度。
- 无本地 Unity 编辑器：所有改动经 CI 编译 + 出包验证；运行期问题靠真机反馈和日志定位。
- 每次发版递增 `client/VERSION`，Codemagic 构建时自动写入版本号与构建号。
- 苹果侧仍不上架、不办开发者账号，用户本地重签安装。

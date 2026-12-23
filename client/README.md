# 客户端（Godot 4 · GDScript）

iOS 3D 联机游戏客户端。界面和场景全部用代码动态构建，`.tscn` 只有一个根节点 `main.tscn`。

## 目录

```
client/
├── project.godot          Godot 4 工程（竖屏 720×1560，GL Compatibility）
├── main.tscn              主场景：根 Node 挂 scripts/main.gd
├── icon.svg               应用图标（占位）
├── export_presets.cfg     iOS 导出预设（bundle id: cloud.aiyz.game）
├── scripts/
│   ├── main.gd            根节点：全局状态、会话持久化、界面状态机、Toast、背景
│   ├── net.gd             网络层：REST(HTTPRequest) + WebSocket(WebSocketPeer) + DEV_MOCK 开关
│   ├── mock_backend.gd    DEV_MOCK 本地假后端：同契约 REST/WS + 本地贪吃蛇模拟（示例数据）
│   ├── ui.gd              统一 UI 风格与控件工厂（深色大厅 / 薄荷绿强调 / 玻璃面板）
│   ├── avatar_view.gd     圆形头像（avatar_1..avatar_8 颜色 + 昵称首字）
│   └── screens/
│       ├── boot_screen.gd     启动 / 拉配置 / 自动登录
│       ├── auth_screen.gd     登录 / 注册
│       ├── lobby_screen.gd    大厅（头像昵称金币 + 四个入口 + 开始匹配）
│       ├── mode_screen.gd     模式选择（贪吃蛇可玩，其余「敬请期待」）
│       ├── queue_screen.gd    匹配排队（可取消）
│       ├── game_screen.gd     3D 贪吃蛇对局（棋盘/蛇/食物/倒计时/HUD/方向键+滑动）
│       ├── result_screen.gd   结算（名次/得分/金币/排名）
│       ├── profile_screen.gd  个人主页（昵称/头像/战绩/退出登录）
│       ├── checkin_screen.gd  每日签到（7 天奖励）
│       ├── shop_screen.gd     商城（皮肤 / 头像框）
│       └── events_screen.gd   活动中心（进度 / 领奖）
└── README.md
```

## 切真接口

现在默认 `DEV_MOCK = true`，全部走本地假后端（卡面上已标注「本地测试 · 示例数据」）。
服务端上线后，把 `scripts/net.gd` 第 9 行改成：

```gdscript
const DEV_MOCK := false
```

其它代码不用动。地址写死为 `docs/contract.md` 里的：
- REST：`https://game.aiyz.cloud/game-api`
- WS：`wss://game.aiyz.cloud/game-ws?token=<token>`

token 存在 `user://session.json`（App 沙盒内，等价于本地持久化；iOS 上如需 Keychain 级存储，后续可换成原生插件）。

## 本地用 Godot 打开 / 运行

1. 安装 Godot 4.4 或更高（4.4 / 4.5 / 4.6 均可）。
2. 导入 `client/project.godot`，编辑器首次打开会自动导入 `icon.svg`。
3. 按 F5 运行（桌面端鼠标会模拟触摸）。`DEV_MOCK=true` 时任意合法输入都能登录（用户名 3-20 位、密码 ≥6 位、注册时填昵称）。
4. 导出 iOS：项目 → 导出 → iOS。`export_presets.cfg` 里 `application/export_project_only=true`，代表只导出 Xcode 工程（`build/ios/AiyzGame.xcodeproj`），由 macOS/CI 用 `xcodebuild` 打成未签名 IPA；签名和安装由用户本地完成。若 CI 需要别的导出路径或开关，直接改这个预设即可。

## 操作与流程

- 启动 → 读配置 → 有本地 token 自动登录进大厅，否则进登录/注册。
- 大厅：顶部头像/昵称/等级/金币；2×2 入口（个人主页、签到、商城、活动）；底部「开始匹配」。
- 模式选择：贪吃蛇 → 匹配排队（WS `queue.join`、可取消）→ 收到 `matched` 进入 3D 场景 → `room.ready` → 服务端 `room.state` 倒计时 → `snapshot` 渲染 → `result` 进结算 → 回大厅。
- 贪吃蛇场景：20×20 棋盘（3D 地砖 + 网格线 + 围墙），蛇身方块从 `snapshot` 平滑插值，食物为发光球体；相机斜俯视。操作： swipe 或屏幕下方方向键，发送 `input`（世界方向 up=-y / down=+y / left=-x / right=+x，映射到 3D 为 up=-z / down=+z / left=-x / right=+x）。
- 结算：自己的名次/得分/本局金币/余额 + 全员排名。

## 已完成 / 未完成

已完成：
- 全套界面流程（启动、登录注册、大厅、模式选择、排队、3D 贪吃蛇、结算、个人主页、签到、商城、活动、退出登录）。
- `net.gd` 按 `docs/contract.md` 实现全部 REST 与 WS 消息；`DEV_MOCK` 下一键本地跑通。
- 3D 棋盘、蛇块插值、发光食物、倒计时、HUD、方向键 + 滑动手势。
- 统一深色大厅视觉；**不涉及颜色/背景以外的全局主题资源**。

未完成 / 待联调：
- 真实服务端的 WebSocket 字段与 `snapshot` 格式需按实际返回再核一遍（目前严格按 `docs/contract.md`）。
- 商城买的「皮肤 / 头像框」暂时只在商城展示，尚未在对局中应用（契约里没有装备接口）。
- 音效、粒子、摇杆等打磨项。
- iOS 真机编译未在本机验证（本机无 Godot / Xcode，脚本仅做了静态检查）。

## 不确定的 API / 注意

- `export_presets.cfg` 是手写的 Godot 4.4 iOS 预设，CI 首次导出若提示预设字段有差异，以 Godot 编辑器生成的为准覆盖即可。
- `ThemeDB` / `Color("#hex")` 已尽量避免依赖；如遇 Godot 版本差异，优先看编辑器报错行。
- 真机 HTTPS/WSS 需要合法证书（`game.aiyz.cloud` 由服务端侧配置）。

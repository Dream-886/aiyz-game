# 客户端（Godot 4 · GDScript）

iOS 3D 联机游戏客户端。**横屏 1560×720**（sensor landscape），界面和场景全部用代码动态构建，`.tscn` 只有一个根节点 `main.tscn`。

## 目录

```
client/
├── VERSION                版本号（运行时由 FileAccess 读取，CI 同步到 Info.plist）
├── project.godot          横屏 1560×720，sensor landscape（orientation=4）
├── main.tscn              主场景：根 Node 挂 scripts/main.gd
├── icon.svg               应用图标（占位）
├── export_presets.cfg     iOS 导出预设（由 CI 同步版本号）
├── assets/fonts/          NotoSansSC Regular/Bold（全局中文字体）
├── scripts/
│   ├── main.gd            根节点：主题/全局字体、安全区避让、版本读取、界面状态机、Toast、背景
│   ├── net.gd             网络层：REST(HTTPRequest) + WebSocket(WebSocketPeer) + DEV_MOCK 开关
│   ├── mock_backend.gd    DEV_MOCK 本地假后端：同契约 REST/WS + 本地贪吃蛇模拟（示例数据）
│   ├── ui.gd              统一 UI 工厂：深色玻璃+金属描边+金色高亮、字体/Theme、金色 CTA
│   ├── avatar_view.gd     圆形头像（avatar_1..avatar_8 颜色 + 昵称首字）
│   └── screens/
│       ├── boot_screen.gd     启动 / 拉配置 / 自动登录 / 版本号
│       ├── auth_screen.gd     登录 / 注册（横屏左右分栏）
│       ├── lobby_screen.gd    大厅（左上资料+经验条；右上金币/点券/设置；右侧入口；玩法大卡；右下开始匹配）
│       ├── mode_screen.gd     模式选择（横排大卡片，选中金色描边，底部返回+开始）
│       ├── queue_screen.gd    匹配排队（可取消）
│       ├── game_screen.gd     3D 贪吃蛇（横屏宽视野相机、四角 HUD、左下方向键+滑动）
│       ├── result_screen.gd   结算（左我的成绩，右排名高亮）
│       ├── profile_screen.gd  个人主页（左头像昵称修改，右战绩+退出登录+版本）
│       ├── checkin_screen.gd  每日签到（左连续状态，右 7 天奖励）
│       ├── shop_screen.gd     商城（3 列卡片）
│       └── events_screen.gd   活动中心（2 列任务卡）
└── README.md
```

## 字体与主题

- 中文：`assets/fonts/NotoSansSC-Regular.ttf` / `NotoSansSC-Bold.ttf`。
- `main.gd` 启动时：`ThemeDB.fallback_font = Regular`，并给 `ui_layer` 挂 `UI.make_theme()`（`Theme` 的 `default_font` + 各类控件字体）；`UI.label / button / line_edit` 等工厂还会显式 `add_theme_font_override`，粗体用 Bold。所有 Label / Button / LineEdit / 自绘头像文字都有中文字体。

## 横屏与安全区

- `project.godot`：viewport `1560×720`，window override `780×360`，`window/handheld/orientation=4`（sensor landscape）。
- 11 个界面全部按横屏重新布局（不是拉伸）。
- `main.gd` 通过 `DisplayServer.get_display_safe_area()` 给界面容器加安全区内边距，刘海屏横屏不挡内容；窗口尺寸变化时重算。
- 3D 贪吃蛇：相机 `fov=50`、位置 `(0, 20.8, 15.6)` 斜俯视，棋盘约占画面中部；HUD 在四角（左上房间+退出、右上玩家+长度、左下方向键、右下操作提示），不挡棋盘；滑动/方向键逻辑不变。

## 版本号

- 启动页右下角、大厅左下角、个人主页底部显示 `v` + 运行时读取的 `res://VERSION`（`FileAccess.get_file_as_string`，读不到才回退 `1.0.0`）。
- 不要写死版本号；`export_presets.cfg` 的版本同步交给 CI。

## 切真接口

默认 `DEV_MOCK = true`（卡面标注「本地测试 · 示例数据」）。服务端上线后把 `scripts/net.gd` 的 `const DEV_MOCK := true` 改成 `false`，其余不用动：
- REST：`https://game.aiyz.cloud/game-api`
- WS：`wss://game.aiyz.cloud/game-ws?token=<token>`

## 本地运行 / 导出 / 自检

1. 安装 Godot 4.8（项目 features 为 4.8 + Mobile），导入 `client/project.godot`，F5 运行（桌面鼠标模拟触摸）。
2. 无头自检（CI）：`GAME_SMOKE=1 godot --headless --path client --quit-after 1500`（或 `godot --headless --path client -- --smoke`）。仅 mock 下有效，走 启动→登录→大厅→个人主页→签到→商城→活动→模式→匹配→3D 对局→结算→回大厅，成功打印 `[smoke] OK`，失败打印 `[smoke] FAIL` 并非 0 退出。
3. 导出 iOS：`export_presets.cfg` 为 `export_project_only=true`，导出 Xcode 工程后由 macOS/CI 打未签名 IPA；签名安装由用户本地完成。

## 已完成 / 待联调

已完成：
- 字体全局生效；横屏重排；大厅/模式/登录/签到/商城/活动/个人主页/排队/结算/3D HUD 全部按「深色玻璃+金属描边+金色高亮」重做。
- 版本号运行时读取。
- 联调字段已对照 `server/src`（`snapshot`、`room.state`、`result.coins` 为本局奖励、错误码、事件 `rule`、模式 id）。
- 对局断线自动重连 3 次（真接口），`DEV_MOCK` 下不模拟。

待验证 / 未完成：
- 本机无法运行 Godot（iOS 沙盒），只做了 gdtoolkit 语法解析 + 静态检查；需 CI 的 macOS 跑 `--smoke` 才算真正运行验证。
- 商城买的皮肤/头像框暂未应用到对局外观（契约无装备接口）。
- 音效、粒子、摇杆等打磨项。
- 横屏安全区按 `DisplayServer.get_display_safe_area()` 计算，真机若有偏差可微调 `main.gd::_apply_safe_area` 的上限比例。

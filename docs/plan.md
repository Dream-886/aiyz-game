# 游戏项目（暂名）分工与结构

目录：`/home/dsh/work/game`

- `client/`：Godot 4 客户端（肥鱼2号负责）
- `server/`：Node 24 + Express + ws + MySQL 后端（大肥鱼负责）
- `server/sql/`：MySQL 建表脚本
- `server/public/`：管理后台前端（大肥鱼负责，挂在 game.aiyz.cloud/admin）
- `.github/workflows/`：GitHub Actions 出未签名 IPA（大肥鱼负责）
- `docs/contract.md`：前后端接口契约（改契约先改这里并同步对方）

## 分工
- 大肥鱼：Node 服务（REST + WS 房间 + 贪吃蛇逻辑 + 金币结算）、MySQL 表、管理后台、部署到 39.109.59.78、GitHub 仓库、CI 打包 IPA、联调。
- 肥鱼2号：Godot 4 工程（启动→登录/注册→大厅→模式选择→匹配→3D 贪吃蛇→结算→回大厅；个人主页、签到、商城、活动、设置/退出），按 `docs/contract.md` 接接口，先跑假数据跑通界面，再接真接口。

## 约束
- 不碰 `/opt/zhuoji`、`zhuoji` 数据库，不碰 `app.aiyz.cloud`。
- 服务器路径：`/opt/aiyz-game/`（待建）；MySQL 库 `game`。
- 客户端是原生 Godot 4 导出 iOS，不是 H5。
- UI 风格：冷静克制的深色 3D 游戏大厅（简洁、大字、圆角、玻璃+渐变面板），具体由肥鱼2号出初版，发截图给人看。
- 不要提交任何密码/token 到 Git。

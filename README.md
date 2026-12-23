# aiyz-game（iOS 3D 联机游戏）

- 客户端：Godot 4.4+（`client/`），原生 iOS App，导出 Xcode 工程后由 GitHub Actions 打**未签名 IPA**
- 服务端：Node 24 + Express + ws + MySQL 8（`server/`），部署在香港服务器（39.109.59.78）
- 管理后台：`https://game.aiyz.cloud/admin/`（管理员单独登录）
- 接口：`https://game.aiyz.cloud/game-api`，联机 WS：`wss://game.aiyz.cloud/game-ws`
- 数据库：MySQL 库 `game`（独立用户 `game`），与灼记的 `zhuoji` 库完全分开

## 目录

```
client/       Godot 4 客户端（大厅、签到、商城、活动、贪吃蛇联机）
server/       Node 服务端
  src/          routes.js(REST), ws.js(房间/匹配), games/snake.js(贪吃蛇逻辑)
  sql/schema.sql MySQL 建表
  public/       管理后台单页网站
  deploy/       systemd 服务、Nginx 片段、deploy.sh
docs/         contract.md(接口契约), plan.md(分工)
.github/workflows/ios.yml  iOS 未签名 IPA 构建
```

## 部署（服务器）

在宝塔「计划任务 → 添加任务 → Shell 脚本」里新建一个任务（周期随便，用完可删），脚本内容：

```bash
cd /opt && rm -rf aiyz-game && git clone https://github.com/Dream-886/aiyz-game.git aiyz-game && cd aiyz-game/server && printf "PORT=3100\nDB_HOST=127.0.0.1\nDB_PORT=3306\nDB_USER=game\nDB_PASS=<数据库密码>\nDB_NAME=game\nADMIN_USER=dream\nADMIN_PASSWORD=<后台密码>\n" > .env && bash deploy/deploy.sh
```

保存后点**执行**即可：重新克隆到 `/opt/aiyz-game`、写 `.env`、装依赖、导入 schema、跑 seed、重启 systemd 服务 `aiyz-game`、补 Nginx location 并重载。执行日志在计划任务的「日志」里。

服务器上的 `.env` 路径：`/opt/aiyz-game/server/.env`。运行日志：`/opt/aiyz-game/logs/server.log`。

## 本地开发

```bash
cd server
pnpm install
node src/index.js        # 需要本地 MySQL 和 .env
```

Godot 客户端用 Godot 4.4+ 打开 `client/project.godot`。`client/scripts/net.gd` 里 `DEV_MOCK := true` 时走本地假数据（示例数据），改 `false` 接线上接口。

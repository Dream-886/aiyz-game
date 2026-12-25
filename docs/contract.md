# 游戏 API 与 WS 契约（v1）

- REST 基地址：`https://game.aiyz.cloud/game-api`
- WebSocket：`wss://game.aiyz.cloud/game-ws?token=<token>`
- 管理后台：`https://game.aiyz.cloud/admin`
- 所有 JSON，UTF-8。REST 成功返回 `{"ok":true,"data":...}`，失败返回 `{"ok":false,"error":"code","message":"中文提示"}`（HTTP 4xx/5xx 同结构）。
- 除 `/auth/register`、`/auth/login`、`/config` 外，REST 需带 `Authorization: Bearer <token>`。

## 1. REST

### GET /config
公开。返回 `{minVersion:"1.0.0", maintenance:false, notice:"", modes:[{id:"snake",name:"贪吃蛇",enabled:true,players:4}]}`。

### POST /auth/register
请求 `{username, password, nickname}`（username 3-20 位字母数字下划线，password 6-64 位，nickname 1-16 字）。
返回 `{token, user}`。新用户初始 100 金币，avatar=`avatar_1`。

### POST /auth/login
请求 `{username, password}`。返回 `{token, user}`。token 30 天有效。

### POST /auth/logout
需 Bearer。使当前 token 失效。返回 `{}`。

### POST /me/profile
请求 `{nickname?, avatar?}`。返回更新后的 `user`。

### GET /me
返回 `user` 对象：
```json
{"id":1,"username":"dream","nickname":"Dream","avatar":"avatar_1","coins":100,"level":1,"exp":0,"wins":0,"matches":0,"createdAt":"2026-12-24T01:00:00.000Z"}
```

### GET /checkin
返回 `{canCheckin:true,"streak":2,"todayIndex":2,"days":[{"day":1,"reward":10},{"day":2,"reward":10},{"day":3,"reward":15},{"day":4,"reward":15},{"day":5,"reward":20},{"day":6,"reward":20},{"day":7,"reward":50}]}`。
`todayIndex` 是今天对应 1-7 的天数；`streak` 是当前连续天数；`canCheckin` 今天是否还没签。

### POST /checkin
返回 `{reward, coins, streak}`。重复签到返回 409 `already_checked`。

### GET /shop
返回 `[{id,type,name,desc,price,icon,owned}]`，`type` 目前为 `skin`（角色皮肤）或 `frame`（头像框）。

### POST /shop/buy
请求 `{itemId}`。返回 `{coins, owned:[itemId...]}`。已拥有 409 `already_owned`，金币不足 400 `insufficient_coins`。

### GET /me/items
返回 `{items:[...]}` 已拥有物品 id 列表。

### GET /events
返回 `[{id,title,desc,startAt,endAt,rule,progress,target,reward,rewardType,claimed}]`。

### POST /events/:id/claim
领取活动奖励。返回 `{reward, coins}`。未达成 400 `not_completed`，已领 409 `already_claimed`。

## 2. WebSocket 消息（JSON 文本帧，字段 `t` 为类型）

连接：`wss://game.aiyz.cloud/game-ws?token=<token>`。服务端先发 `hello`。

### 客户端 → 服务端
- `{"t":"ping","ts":毫秒}` → 服务端回 `{"t":"pong","ts":同值}`
- `{"t":"queue.join","mode":"snake"}` 进入匹配队列
- `{"t":"queue.leave"}` 退出匹配
- `{"t":"room.ready"}` 加载完场景，准备开始
- `{"t":"input","seq":1,"dir":"up|down|left|right"}` 贪吃蛇转向（世界方向：up=-y, down=+y, left=-x, right=+x；不能 180° 掉头）

### 服务端 → 客户端
- `{"t":"hello","user":{...}}`
- `{"t":"queue.joined","mode":"snake","need":2}`
- `{"t":"queue.left"}`
- `{"t":"matched","roomId":"r-xxxx","mode":"snake","seed":12345,"players":[{"id":1,"nickname":"Dream","avatar":"avatar_1"}]}`
- `{"t":"room.state","phase":"waiting|countdown|playing|ended","countdown":3,"players":[{"id":1,"nickname":"Dream","avatar":"avatar_1","ready":true}]}`
- `{"t":"snapshot","tick":42,"state":{"grid":{"w":20,"h":20},"foods":[[3,4]],"snakes":[{"uid":1,"alive":true,"body":[[5,5],[4,5],[3,5]]}]}}` 每秒 5 次（每步 200ms 广播一次）
- `{"t":"result","rankings":[{"userId":1,"nickname":"Dream","rank":1,"score":5,"coins":40}],"coins":140}`
- `{"t":"error","code":"...","message":"..."}`

### 贪吃蛇规则（服务端权威）
- 20×20 网格；每 200ms 走一步；吃食物 +1 长度 +1 分；撞墙、撞自己、撞别人蛇身死亡；最后存活或 3 分钟到时按分数排名。
- 2-4 人一房；匹配满 2 人即开局（第一版），最多等 10 秒。
- 奖励：按名次发放（不叠加）：第 1 名 40 金币，第 2 名 25，第 3 名 15，第 4 名 10，写金币流水；每局 +10 经验。

## 3. SweetLink 客户端接入说明（P1：启动动画 → 登录 → 大厅）

> Unity 客户端（`unity/`，版本 1.1.0）P1 阶段只使用 REST，不连 WS。以下为 P1 用到/展示的接口与注意点，以 `server/src/routes.js` 实际实现为准。

### 3.1 通用约定
- Base URL：`https://game.aiyz.cloud/game-api`；JSON UTF-8。
- 成功：HTTP 2xx + `{"ok":true,"data":...}`；失败：HTTP 4xx/5xx + `{"ok":false,"error":"code","message":"中文提示"}`，客户端提示优先显示 `message`。
- 鉴权：除 `GET /config`、`POST /auth/register`、`POST /auth/login` 外都带 `Authorization: Bearer <token>`；token 30 天有效。
- 超时：登录/注册建议 25 秒（冷启动慢），其余 15 秒。
- P1 需要处理的错误码：`invalid_username`、`invalid_password`、`invalid_nickname`、`username_taken`、`bad_credentials`、`banned`、`unauthorized`、`already_checked`、`already_owned`、`insufficient_coins`、`not_completed`、`already_claimed`、`not_found`、`invalid_params`。

### 3.2 接口清单（P1）

| 页面/时机 | 调用 | 请求体 | 返回 `data` |
| --- | --- | --- | --- |
| 启动/配置 | `GET /config` | — | `{minVersion, maintenance, notice, modes:[{id,name,enabled,players}]}`；当前 `modes` 为 hide(启用)、snake(禁用)、gun/parkour/stage/maze(未启用)（v1.2 起躲猫猫启用） |
| 登录 | `POST /auth/login` | `{username, password}` | `{token, user}` |
| 注册 | `POST /auth/register` | `{username, password, nickname}` | `{token, user}`（username 3-20 位字母数字下划线；password 6-64；nickname 1-16 字；新用户 100 金币、avatar_1） |
| 自动登录/刷新 | `GET /me` | — | `user` |
| 退出登录 | `POST /auth/logout` | — | `{}`（需带 token） |
| 我的-改资料 | `POST /me/profile` | `{nickname?, avatar?}` | `user`（avatar 只能 `avatar_1`..`avatar_9`；没有任何可改字段时 400 `invalid_params`） |
| 签到页 | `GET /checkin` | — | `{canCheckin, streak, todayIndex, days:[{day,reward}]}`；`days` 固定 7 项（10/10/15/15/20/20/50） |
| 点签到 | `POST /checkin` | — | `{reward, coins, streak, todayIndex}`；重复 409 `already_checked` |
| 商城页 | `GET /shop` | — | `data` 为**数组**：`[{id,type,name,desc,price,icon,owned}]`，`type` 为 `skin` 或 `frame` |
| 购买 | `POST /shop/buy` | `{itemId: number}` | `{coins, owned:[itemId...]}`；已拥有 409 `already_owned`；金币不足 400 `insufficient_coins` |
| 活动页 | `GET /events` | — | `data` 为**数组**：`[{id,title,desc,startAt,endAt,rule,progress,target,reward,rewardType,claimed}]`；`rule` 为 `play_matches` 或 `wins` |
| 领奖 | `POST /events/:id/claim` | — | `{reward, coins}`；未达成 400 `not_completed`；已领 409 `already_claimed` |

`user` 对象（`/me`、登录/注册、`/me/profile` 返回同一结构）：
```json
{"id":1,"username":"dream","nickname":"Dream","avatar":"avatar_1","coins":100,"level":1,"exp":0,"wins":0,"matches":0,"createdAt":"2026-12-24T01:00:00.000Z"}
```

### 3.3 P1 客户端约定
- token 存 `PlayerPrefs`（键 `sweet_token`）；启动动画（约 2.6 秒）结束后：有 token → `GET /me`，成功进大厅；401/失败清 token 进登录页。
- 登录/注册成功保存返回的 `token` 与 `user` 并进大厅；进大厅后建议再 `GET /me` 刷新金币与等级。
- **服务端没有点券/优惠券字段**：v3 设计稿里的「点券」P1 不展示（或显示 0 占位）。
- **没有面向用户的公告接口**：大厅公告条只显示 `GET /config` 的 `notice`；`/announcements` 仅管理后台使用。
- 头像资源：服务端只返回 `avatar_1`..`avatar_9` 字符串，客户端用昵称首字 + 渐变圆底绘制，无需图片资源。
- 模式页：v1.2 起 `/config.modes` 里 `hide` 启用，模式页点躲猫猫「开始游戏」进入 `GameScreen`（WS 匹配）；其余模式仍为「敬请期待」。
- 版本号显示取 `Application.version`（= 构建时写入的 `client/VERSION` = `1.1.0`）。
- 网络实现：`UnityWebRequest`；`JsonUtility` 不能解析顶层数组，`/shop`、`/events` 需要把原始响应里的 `data` 数组重新包成 `{"items":[...]}` 再解析。
- 签到按北京时间计算，客户端只展示服务端返回的 `streak/todayIndex/days/reward`，不本地推算。
- 躲猫猫联机协议（v1.2 已启用）：见下方第 4 节。

## 4. 躲猫猫（hide）联机协议（v1.2 启用）

> Unity 兼容补充：为避免 `JsonUtility` 对 `null` 的解析差异，服务端 `snapshot` 中未决出胜负时 `winner` 为 `""`、未变身时 `propIdx` 为 `-1`、`room.state.countdown` 非倒计时为 `0`；客户端按此判空。

> 服务端实现：`server/src/games/hide.js`（纯逻辑）、`server/src/hideRoom.js`（房间）、`server/src/ws.js`（匹配/转发）、`routes.js`（/config 中 hide enabled）。

### 匹配
WS 发 `{"t":"queue.join","mode":"hide"}`（2-8 人，2 人即可开局；满 2 人或等待 15 秒后开）。服务端随机指定 1 名抓捕者（seeker），其余为躲藏者（hider）。

### 规则（服务端权威）
- 场地：横屏 3D 庭院，边界 x∈[-7.4,7.4]、z∈[-6.4,6.4]；场上有 9 个可躲藏道具点位（`state.props`，`type`: 0 木桶 / 1 灌木 / 2 木箱）。
- 阶段 1「躲藏阶段」20 秒：抓捕者蒙眼不能动；躲藏者可在场地内跑动，靠近任意空闲道具点位 1.9 米内可发 `morph` 变成该道具（位置吸附到道具点位）。
- 阶段 2「抓捕阶段」90 秒：抓捕者可移动；靠近躲藏者 1.35 米内自动抓到（无论是否变身）；躲藏者可随时 `unmorph` 解除变身跑动，再 `morph` 换位置；抓捕者每 8 秒可 `scan` 一次：半径 4.6 米内的躲藏者被标记暴露 1.6 秒（`reveal:true`）。
- 结束：所有躲藏者被抓 → 抓捕者胜；90 秒到仍有躲藏者存活 → 躲藏者胜。
- 奖励：抓捕者胜 +50 金币 / 负 +20；躲藏者存活 +35 / 被抓 +15；每局 +10 经验。写入 matches / match_players / coin_ledger，活动进度 `play_matches` 全体 +1，`wins` 给获胜方。

### 客户端 → 服务端
- `{"t":"input","seq":1,"x":0.5,"z":-0.8}` 移动方向向量（x 向右，z 向下/朝向屏幕外；长度会被归一化到 ≤1；躲藏阶段抓捕者的输入被忽略；变身成道具时位置不动）
- `{"t":"action","action":"morph"}` 变成附近空闲道具
- `{"t":"action","action":"unmorph"}` 解除变身
- `{"t":"action","action":"scan"}` 抓捕者扫描
- 操作失败服务端单独回 `{"t":"action.result","ok":false,"error":"no_prop_near","message":"..."}`（错误码：no_prop_near / already_morphed / not_morphed / not_hider / not_seeker / scan_cooling / wrong_phase）

### 服务端 → 客户端
- `matched`：同前（mode 为 `"hide"`，players 为参与者列表）
- `room.state`：同前（phase: waiting / countdown / playing / ended，countdown: 3/2/1）
- `{"t":"snapshot","tick":12,"state":{ ... }}` 每 100ms 一次：
```json
{
  "phase": "hide|seek|ended",
  "phaseLeft": 12.5,
  "hideTime": 20,
  "seekTime": 90,
  "winner": null,
  "arena": {"halfX": 7.4, "halfZ": 6.4},
  "props": [{"x": -3.6, "z": 1.6, "type": 0}, ...9 个],
  "seekerUid": 1,
  "players": [{"uid": 1, "role": "seeker", "x": 0, "z": 0, "morphed": false, "propIdx": null, "caught": false, "reveal": false}]
}
```
- `{"t":"event","kind":"morph","uid":2,"propIdx":0}` / `{"kind":"unmorph","uid":2}` / `{"kind":"scan","uid":1,"x":0,"z":0,"found":[2,3],"radius":4.6}` / `{"kind":"catch","uid":2,"seeker":1,"x":-3.6,"z":1.6,"remaining":1}` / `{"kind":"phase","phase":"seek"}` / `{"kind":"end","winner":"hiders|seeker"}`（实时广播，用于提示和特效）
- `result`：`{"t":"result","mode":"hide","winner":"hiders|seeker","rankings":[{"userId":2,"nickname":"A","avatar":"avatar_1","role":"hider","caught":false,"rank":1,"score":2,"coins":35}],"coins":35,"matchId":9}`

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

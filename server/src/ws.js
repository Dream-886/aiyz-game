import crypto from 'node:crypto';
import { WebSocketServer } from 'ws';
import { userByToken, addCoins } from './auth.js';
import { q, tx } from './db.js';
import { SnakeGame } from './games/snake.js';
import { HideRoom } from './hideRoom.js';

const MODES = {
  hide: { name: '躲猫猫', minPlayers: 2, maxPlayers: 8 },
  snake: { name: '贪吃蛇', minPlayers: 2, maxPlayers: 4 },
};
const RANK_COINS = { 1: 40, 2: 25, 3: 15, 4: 10 };

function send(ws, obj) {
  if (ws && ws.readyState === 1) {
    try { ws.send(JSON.stringify(obj)); } catch { /* ignore */ }
  }
}

export class Hub {
  constructor() {
    this.clients = new Map(); // ws -> { user }
    this.userSockets = new Map(); // userId -> Set<ws>
    this.queues = new Map(); // mode -> [{ ws, user }]
    this.rooms = new Map(); // roomId -> Room
  }

  attach(server) {
    const wss = new WebSocketServer({ noServer: true, maxPayload: 64 * 1024 });
    server.on('upgrade', async (req, socket, head) => {
      try {
        const url = new URL(req.url, 'http://localhost');
        if (url.pathname !== '/game-ws') {
          socket.destroy();
          return;
        }
        const token = url.searchParams.get('token') || '';
        const user = await userByToken(`Bearer ${token}`);
        if (!user) {
          socket.write('HTTP/1.1 401 Unauthorized\r\nConnection: close\r\n\r\n');
          socket.destroy();
          return;
        }
        wss.handleUpgrade(req, socket, head, (ws) => {
          wss.emit('connection', ws, req, user);
        });
      } catch (e) {
        console.error('[ws upgrade]', e);
        socket.destroy();
      }
    });

    wss.on('connection', (ws, req, user) => {
      this.onConnection(ws, user);
    });
  }

  onConnection(ws, user0) {
    // 用户信息可能被改名/改头像，用最新数据
    const user = { id: user0.id, nickname: user0.nickname, avatar: user0.avatar };
    this.clients.set(ws, { user });
    if (!this.userSockets.has(user.id)) this.userSockets.set(user.id, new Set());
    this.userSockets.get(user.id).add(ws);
    ws.isAlive = true;
    ws.on('pong', () => { ws.isAlive = true; });

    send(ws, { t: 'hello', user: { id: user.id, nickname: user.nickname, avatar: user.avatar } });

    // 断线重连：如果这个用户还在房间里，把新连接接回去
    for (const room of this.rooms.values()) {
      if (room.players.has(user.id) && !room.players.get(user.id).connected) {
        room.rebind(user.id, ws);
        break;
      }
    }

    ws.on('message', (buf) => {
      ws.isAlive = true;
      let msg;
      try { msg = JSON.parse(buf.toString()); } catch { return; }
      if (!msg || typeof msg.t !== 'string') return;
      this.onMessage(ws, msg).catch((e) => console.error('[ws msg]', msg.t, e));
    });
    ws.on('close', () => this.onClose(ws));
    ws.on('error', () => { /* close handler will clean up */ });
  }

  async onMessage(ws, msg) {
    const ctx = this.clients.get(ws);
    if (!ctx) return;
    const { user } = ctx;
    const roomOfUser = () => {
      for (const r of this.rooms.values()) if (r.players.has(user.id)) return r;
      return null;
    };

    switch (msg.t) {
      case 'ping':
        send(ws, { t: 'pong', ts: msg.ts });
        return;

      case 'queue.join': {
        const mode = msg.mode;
        const conf = MODES[mode];
        if (!conf) return send(ws, { t: 'error', code: 'bad_mode', message: '暂不支持该模式' });
        if (roomOfUser()) return send(ws, { t: 'error', code: 'in_room', message: '你已在房间里' });
        this.removeFromQueues(ws);
        if (!this.queues.has(mode)) this.queues.set(mode, []);
        const queue = this.queues.get(mode);
        if (!queue.some((e) => e.ws === ws)) queue.push({ ws, user });
        send(ws, { t: 'queue.joined', mode, need: conf.minPlayers });
        this.tryMatch(mode);
        return;
      }

      case 'queue.leave': {
        this.removeFromQueues(ws);
        send(ws, { t: 'queue.left' });
        return;
      }

      case 'room.ready': {
        const room = roomOfUser();
        if (room) room.onReady(user.id);
        return;
      }

      case 'input': {
        const room = roomOfUser();
        if (room) room.onInput(user.id, msg);
        return;
      }

      case 'action': {
        const room = roomOfUser();
        if (room) room.onInput(user.id, msg);
        return;
      }

      default:
        send(ws, { t: 'error', code: 'bad_message', message: '未知消息' });
    }
  }

  onClose(ws) {
    const ctx = this.clients.get(ws);
    if (!ctx) return;
    this.clients.delete(ws);
    const set = this.userSockets.get(ctx.user.id);
    if (set) {
      set.delete(ws);
      if (!set.size) this.userSockets.delete(ctx.user.id);
    }
    this.removeFromQueues(ws);
    for (const room of this.rooms.values()) {
      if (room.players.has(ctx.user.id) && room.players.get(ctx.user.id).ws === ws) {
        room.onDisconnect(ctx.user.id);
      }
    }
  }

  removeFromQueues(ws) {
    for (const [mode, queue] of this.queues.entries()) {
      const idx = queue.findIndex((e) => e.ws === ws);
      if (idx >= 0) queue.splice(idx, 1);
      if (!queue.length) this.queues.delete(mode);
    }
  }

  tryMatch(mode) {
    const conf = MODES[mode];
    if (!conf) return;
    let queue = this.queues.get(mode) || [];
    while (queue.length >= conf.minPlayers) {
      const take = Math.min(conf.maxPlayers, queue.length);
      const entries = queue.splice(0, take);
      if (!queue.length) this.queues.delete(mode);
      const roomId = 'r-' + crypto.randomBytes(4).toString('hex');
      const seed = crypto.randomInt(1, 2 ** 31 - 1);
      const RoomClass = mode === 'hide' ? HideRoom : Room;
      const room = new RoomClass(this, { roomId, mode, seed, entries, minPlayers: conf.minPlayers });
      this.rooms.set(roomId, room);
      room.start();
      queue = this.queues.get(mode) || [];
    }
  }

  onlineCount() {
    return this.userSockets.size;
  }

  listRooms(detail = false) {
    const out = [];
    for (const r of this.rooms.values()) {
      out.push({
        id: r.roomId, mode: r.mode, phase: r.phase,
        players: [...r.players.values()].map((p) => ({
          id: p.user.id, nickname: p.user.nickname, connected: p.connected, ready: p.ready,
        })),
        // 不把旧 ws 暴露给后台 JSON
        ...(detail ? { startedAt: r.startedAt } : {}),
      });
    }
    return out;
  }

  kickUser(userId, message = '你已被移出房间') {
    for (const room of this.rooms.values()) {
      const p = room.players.get(userId);
      if (p) {
        send(p.ws, { t: 'error', code: 'kicked', message });
        room.removePlayer(userId, true);
      }
    }
    const socks = this.userSockets.get(userId);
    if (socks) for (const ws of socks) { send(ws, { t: 'error', code: 'banned', message }); }
  }

  closeRoom(roomId, message = '房间已关闭') {
    const room = this.rooms.get(roomId);
    if (room) room.close(message);
  }
}

class Room {
  constructor(hub, { roomId, mode, seed, entries, minPlayers }) {
    this.hub = hub;
    this.roomId = roomId;
    this.mode = mode;
    this.seed = seed;
    this.minPlayers = minPlayers;
    this.phase = 'waiting';
    this.players = new Map(); // uid -> { user, ws, ready, connected }
    this.game = null;
    this.interval = null;
    this.readyTimer = null;
    this.countdownTimer = null;
    this.disconnectTimers = new Map();
    this.startedAt = null;
    for (const { ws, user } of entries) {
      this.players.set(user.id, { user: { id: user.id, nickname: user.nickname, avatar: user.avatar }, ws, ready: false, connected: true });
    }
  }

  start() {
    const list = [...this.players.values()].map((p) => ({ id: p.user.id, nickname: p.user.nickname, avatar: p.user.avatar }));
    for (const p of this.players.values()) {
      send(p.ws, { t: 'matched', roomId: this.roomId, mode: this.mode, seed: this.seed, players: list });
    }
    this.broadcastState();
    // 最多等 15 秒让客户端加载场景，超时自动开始
    this.readyTimer = setTimeout(() => this.tryStartCountdown(), 15000);
  }

  broadcastState(countdown = null) {
    for (const p of this.players.values()) {
      send(p.ws, {
        t: 'room.state', phase: this.phase, countdown,
        players: [...this.players.values()].map((x) => ({
          id: x.user.id, nickname: x.user.nickname, avatar: x.user.avatar, ready: x.ready,
        })),
      });
    }
  }

  onReady(uid) {
    const p = this.players.get(uid);
    if (!p) return;
    p.ready = true;
    this.broadcastState();
    const all = [...this.players.values()].every((x) => x.ready || !x.connected);
    if (all) this.tryStartCountdown();
  }

  tryStartCountdown() {
    if (this.phase !== 'waiting') return;
    if (this.readyTimer) { clearTimeout(this.readyTimer); this.readyTimer = null; }
    const connected = [...this.players.values()].filter((p) => p.connected);
    if (connected.length < this.minPlayers) {
      // 人数不够，解散房间，剩下的人回到队列
      for (const p of this.players.values()) {
        send(p.ws, { t: 'error', code: 'room_cancelled', message: '玩家不足，房间已解散' });
        if (p.connected) this.hub.tryRequeue?.(p.ws, p.user, this.mode);
      }
      this.destroy();
      return;
    }
    this.phase = 'countdown';
    let left = 3;
    this.broadcastState(left);
    this.countdownTimer = setInterval(() => {
      left -= 1;
      if (left > 0) {
        this.broadcastState(left);
        return;
      }
      clearInterval(this.countdownTimer);
      this.countdownTimer = null;
      this.beginGame();
    }, 1000);
  }

  beginGame() {
    this.phase = 'playing';
    this.startedAt = new Date();
    const list = [...this.players.values()].map((p) => ({ id: p.user.id, nickname: p.user.nickname, avatar: p.user.avatar }));
    this.game = new SnakeGame({ seed: this.seed, players: list });
    this.broadcastState();
    this.interval = setInterval(() => this.tick(), this.game.tickMs);
    this.tick();
  }

  tick() {
    if (!this.game || this.phase !== 'playing') return;
    try {
      this.game.step();
      for (const p of this.players.values()) {
        send(p.ws, { t: 'snapshot', tick: this.game.tickCount, state: this.game.snapshot() });
      }
      if (this.game.ended) this.settle();
    } catch (e) {
      console.error('[room tick]', this.roomId, e);
      this.settle();
    }
  }

  onInput(uid, msg) {
    if (!this.game || this.phase !== 'playing') return;
    if (typeof msg.dir === 'string') this.game.setInput(uid, msg.dir);
  }

  onDisconnect(uid) {
    const p = this.players.get(uid);
    if (!p) return;
    p.connected = false;
    p.ws = null;
    if (this.phase === 'waiting' || this.phase === 'countdown') {
      // 开始前退出：直接移除
      this.removePlayer(uid, false);
      return;
    }
    // 游戏中：保留 30 秒座位
    const timer = setTimeout(() => {
      this.disconnectTimers.delete(uid);
      if (!p.connected) this.removePlayer(uid, false);
    }, 30000);
    this.disconnectTimers.set(uid, timer);
  }

  rebind(uid, ws) {
    const p = this.players.get(uid);
    if (!p) return;
    p.ws = ws;
    p.connected = true;
    const t = this.disconnectTimers.get(uid);
    if (t) { clearTimeout(t); this.disconnectTimers.delete(uid); }
    send(ws, {
      t: 'matched', roomId: this.roomId, mode: this.mode, seed: this.seed,
      players: [...this.players.values()].map((x) => ({ id: x.user.id, nickname: x.user.nickname, avatar: x.user.avatar })),
    });
    this.broadcastState();
    if (this.game && this.phase === 'playing') {
      send(ws, { t: 'snapshot', tick: this.game.tickCount, state: this.game.snapshot() });
    }
  }

  removePlayer(uid, notify) {
    const p = this.players.get(uid);
    if (!p) return;
    if (notify) send(p.ws, { t: 'error', code: 'removed', message: '你已离开房间' });
    this.players.delete(uid);
    const t = this.disconnectTimers.get(uid);
    if (t) { clearTimeout(t); this.disconnectTimers.delete(uid); }

    if (this.phase === 'waiting') {
      if (this.players.size < this.minPlayers) {
        for (const other of this.players.values()) {
          send(other.ws, { t: 'error', code: 'room_cancelled', message: '玩家不足，房间已解散' });
        }
        this.destroy();
      } else {
        this.broadcastState();
      }
      return;
    }
    if (this.phase === 'countdown') {
      const connected = [...this.players.values()].filter((x) => x.connected);
      if (connected.length < this.minPlayers) {
        for (const other of this.players.values()) {
          send(other.ws, { t: 'error', code: 'room_cancelled', message: '玩家不足，房间已解散' });
        }
        this.destroy();
      }
      return;
    }
    if (this.phase === 'playing' && this.game) {
      // 让这个玩家的蛇死亡，其他人继续
      const s = this.game.snakes.find((x) => x.uid === uid);
      if (s && s.alive) s.alive = false;
      const alive = this.game.snakes.filter((x) => x.alive);
      if (alive.length <= 1) this.settle();
    }
  }

  async settle() {
    if (this.phase === 'ended') return;
    this.phase = 'ended';
    if (this.interval) { clearInterval(this.interval); this.interval = null; }
    if (this.countdownTimer) { clearInterval(this.countdownTimer); this.countdownTimer = null; }
    if (this.readyTimer) { clearTimeout(this.readyTimer); this.readyTimer = null; }
    for (const t of this.disconnectTimers.values()) clearTimeout(t);
    this.disconnectTimers.clear();

    const game = this.game;
    const rankings = game ? game.rankings() : [];
    const matchId = await this.saveResult(rankings);
    for (const r of rankings) {
      const p = this.players.get(r.userId);
      if (!p) continue;
      send(p.ws, {
        t: 'result',
        roomId: this.roomId,
        mode: this.mode,
        rankings,
        coins: r.coins,
        matchId,
      });
    }
    setTimeout(() => this.destroy(), 3000);
    this.hub.rooms.delete(this.roomId);
  }

  async saveResult(rankings) {
    try {
      return await tx(async (conn) => {
        const [mr] = await conn.query(
          'INSERT INTO matches (mode, room_id, seed, started_at, ended_at, status) VALUES (?,?,?,?,NOW(),"finished")',
          [this.mode, this.roomId, this.seed, this.startedAt || new Date()],
        );
        const matchId = mr.insertId;
        for (const r of rankings) {
          const coins = RANK_COINS[r.rank] || 10;
          r.coins = coins;
          await conn.query(
            'INSERT INTO match_players (match_id, user_id, rank_no, score, coins) VALUES (?,?,?,?,?)',
            [matchId, r.userId, r.rank, r.score, coins],
          );
          await addCoins(conn, r.userId, coins, 'match_reward', String(matchId));
          await conn.query(
            'UPDATE users SET matches = matches + 1, exp = exp + 10, wins = wins + ? , level = FLOOR((exp + 10) / 100) + 1 WHERE id = ?',
            [r.rank === 1 ? 1 : 0, r.userId],
          );
          // 活动进度
          const [evs] = await conn.query(
            'SELECT id, rule_type FROM events WHERE status = 1 AND start_at <= NOW() AND end_at >= NOW()',
          );
          for (const ev of evs) {
            let inc = 0;
            if (ev.rule_type === 'play_matches') inc = 1;
            else if (ev.rule_type === 'wins' && r.rank === 1) inc = 1;
            if (!inc) continue;
            await conn.query(
              `INSERT INTO event_progress (event_id, user_id, progress) VALUES (?,?,?)
               ON DUPLICATE KEY UPDATE progress = progress + VALUES(progress)`,
              [ev.id, r.userId, inc],
            );
          }
        }
        return matchId;
      });
    } catch (e) {
      console.error('[settle save]', this.roomId, e);
      return null;
    }
  }

  close(message) {
    for (const p of this.players.values()) {
      send(p.ws, { t: 'error', code: 'room_closed', message });
    }
    this.destroy();
  }

  destroy() {
    if (this.interval) { clearInterval(this.interval); this.interval = null; }
    if (this.countdownTimer) { clearInterval(this.countdownTimer); this.countdownTimer = null; }
    if (this.readyTimer) { clearTimeout(this.readyTimer); this.readyTimer = null; }
    for (const t of this.disconnectTimers.values()) clearTimeout(t);
    this.disconnectTimers.clear();
    this.players.clear();
    this.phase = 'ended';
    this.hub.rooms.delete(this.roomId);
  }
}

import { addCoins } from './auth.js';
import { tx } from './db.js';
import { HideGame } from './games/hide.js';

function send(ws, obj) {
  if (ws && ws.readyState === 1) {
    try { ws.send(JSON.stringify(obj)); } catch { /* ignore */ }
  }
}

const HIDE_ERRORS = {
  no_prop_near: '附近没有可变成的道具，靠近木桶/灌木/木箱再试',
  already_morphed: '已经伪装成道具了',
  not_morphed: '现在不是道具状态',
  not_hider: '只有躲藏者能变身',
  not_seeker: '只有抓捕者能扫描',
  scan_cooling: '扫描冷却中',
  wrong_phase: '当前阶段不能这样做',
};

export class HideRoom {
  constructor(hub, { roomId, mode, seed, entries, minPlayers }) {
    this.hub = hub;
    this.roomId = roomId;
    this.mode = mode || 'hide';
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
    this.tickCount = 0;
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
    this.readyTimer = setTimeout(() => this.tryStartCountdown(), 15000);
  }

  broadcastState(countdown = null) {
    for (const p of this.players.values()) {
      send(p.ws, {
        t: 'room.state', phase: this.phase, countdown: countdown || 0,
        players: [...this.players.values()].map((x) => ({
          id: x.user.id, nickname: x.user.nickname, avatar: x.user.avatar, ready: x.ready,
        })),
      });
    }
  }

  broadcastSnapshot() {
    if (!this.game) return;
    const state = this.game.snapshot();
    for (const p of this.players.values()) {
      send(p.ws, { t: 'snapshot', tick: this.tickCount, state });
    }
  }

  broadcastEvent(ev) {
    for (const p of this.players.values()) send(p.ws, { t: 'event', ...ev });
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
      for (const p of this.players.values()) send(p.ws, { t: 'error', code: 'room_cancelled', message: '玩家不足，房间已解散' });
      this.destroy();
      return;
    }
    this.phase = 'countdown';
    let left = 3;
    this.broadcastState(left);
    this.countdownTimer = setInterval(() => {
      left -= 1;
      if (left > 0) { this.broadcastState(left); return; }
      clearInterval(this.countdownTimer); this.countdownTimer = null;
      this.beginGame();
    }, 1000);
  }

  beginGame() {
    this.phase = 'playing';
    this.startedAt = new Date();
    const list = [...this.players.values()].map((p) => ({ id: p.user.id, nickname: p.user.nickname, avatar: p.user.avatar }));
    this.game = new HideGame({ players: list });
    this.broadcastState();
    this.broadcastSnapshot();
    this.interval = setInterval(() => this.onTick(), 50);
  }

  onTick() {
    if (this.phase !== 'playing' || !this.game) return;
    this.tickCount += 1;
    try {
      this.game.tick(0.05);
      const evs = this.game.drainEvents();
      for (const ev of evs) this.broadcastEvent(ev);
      if (this.tickCount % 2 === 0) this.broadcastSnapshot();
      if (this.game.ended) this.settle();
    } catch (e) {
      console.error('[hide tick]', this.roomId, e);
      this.settle();
    }
  }

  onInput(uid, msg) {
    if (!this.game || this.game.ended) return;
    if (typeof msg.action === 'string') {
      const res = this.game.action(uid, msg.action);
      if (!res.ok) {
        const p = this.players.get(uid);
        if (p) send(p.ws, { t: 'action.result', ok: false, error: res.error, message: HIDE_ERRORS[res.error] || '操作失败' });
      }
      // 立刻把产生的事件和状态发出去
      for (const ev of this.game.drainEvents()) this.broadcastEvent(ev);
      this.broadcastSnapshot();
      return;
    }
    if (msg.x !== undefined || msg.z !== undefined) {
      this.game.setInput(uid, msg.x || 0, msg.z || 0);
    }
  }

  onDisconnect(uid) {
    const p = this.players.get(uid);
    if (!p) return;
    p.connected = false;
    p.ws = null;
    if (this.phase === 'waiting' || this.phase === 'countdown') {
      this.removePlayer(uid, false);
      return;
    }
    const timer = setTimeout(() => {
      this.disconnectTimers.delete(uid);
      if (!p.connected) {
        // 断线超时：仍留在对局里（位置不动），但减少连接数
        if (this.players.size <= 1) this.settle();
      }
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
    if (this.game) this.broadcastSnapshot();
  }

  removePlayer(uid, notify) {
    const p = this.players.get(uid);
    if (!p) return;
    if (notify) send(p.ws, { t: 'error', code: 'removed', message: '你已离开房间' });
    this.players.delete(uid);
    const t = this.disconnectTimers.get(uid);
    if (t) { clearTimeout(t); this.disconnectTimers.delete(uid); }
    if (this.phase === 'waiting' || this.phase === 'countdown') {
      if (this.players.size < this.minPlayers) {
        for (const other of this.players.values()) send(other.ws, { t: 'error', code: 'room_cancelled', message: '玩家不足，房间已解散' });
        this.destroy();
      } else {
        this.broadcastState();
      }
    }
  }

  async settle() {
    if (this.phase === 'ended' || !this.game) return;
    this.phase = 'ended';
    if (this.interval) { clearInterval(this.interval); this.interval = null; }
    if (this.countdownTimer) { clearInterval(this.countdownTimer); this.countdownTimer = null; }
    if (this.readyTimer) { clearTimeout(this.readyTimer); this.readyTimer = null; }
    for (const t of this.disconnectTimers.values()) clearTimeout(t);
    this.disconnectTimers.clear();

    if (!this.game.ended) this.game.end('hiders');
    const rankings = this.game.rankings();
    const winner = this.game.winner;
    const matchId = await this.saveResult(rankings, winner);
    for (const p of this.players.values()) {
      const mine = rankings.find((r) => r.userId === p.user.id);
      send(p.ws, {
        t: 'result', roomId: this.roomId, mode: this.mode, winner,
        rankings, coins: mine ? mine.coins : 0, matchId,
      });
    }
    setTimeout(() => this.destroy(), 3000);
    this.hub.rooms.delete(this.roomId);
  }

  async saveResult(rankings, winner) {
    try {
      const winnerSet = new Set(this.game.winners());
      return await tx(async (conn) => {
        const [mr] = await conn.query(
          'INSERT INTO matches (mode, room_id, seed, started_at, ended_at, status) VALUES (?,?,?,?,NOW(),"finished")',
          [this.mode, this.roomId, this.seed, this.startedAt || new Date()],
        );
        const matchId = mr.insertId;
        for (const r of rankings) {
          await conn.query(
            'INSERT INTO match_players (match_id, user_id, rank_no, score, coins) VALUES (?,?,?,?,?)',
            [matchId, r.userId, r.rank, r.score, r.coins],
          );
          await addCoins(conn, r.userId, r.coins, 'match_reward', String(matchId));
          await conn.query(
            'UPDATE users SET matches = matches + 1, exp = exp + 10, wins = wins + ?, level = FLOOR((exp + 10) / 100) + 1 WHERE id = ?',
            [winnerSet.has(r.userId) ? 1 : 0, r.userId],
          );
          const [evs] = await conn.query('SELECT id, rule_type FROM events WHERE status = 1 AND start_at <= NOW() AND end_at >= NOW()');
          for (const ev of evs) {
            let inc = 0;
            if (ev.rule_type === 'play_matches') inc = 1;
            else if (ev.rule_type === 'wins' && winnerSet.has(r.userId)) inc = 1;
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
      console.error('[hide settle save]', this.roomId, e);
      return null;
    }
  }

  close(message) {
    for (const p of this.players.values()) send(p.ws, { t: 'error', code: 'room_closed', message });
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

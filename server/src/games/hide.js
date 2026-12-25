// 躲猫猫纯逻辑（服务端权威，不依赖网络/数据库，方便单测）
export const HIDE = {
  halfX: 7.4,
  halfZ: 6.4,
  hideTime: 20,
  seekTime: 90,
  hiderSpeed: 4.0,
  seekerSpeed: 4.2,
  catchDist: 1.35,
  morphDist: 1.9,
  scanRadius: 4.6,
  scanCooldown: 8,
  scanReveal: 1.6,
  // 可躲藏道具（与服务端/客户端一致的场景点位；type: 0 木桶 1 灌木 2 木箱）
  props: [
    { x: -3.6, z: 1.6, type: 0 },
    { x: 3.4, z: 1.2, type: 1 },
    { x: -1.2, z: -3.2, type: 2 },
    { x: 5.2, z: -2.6, type: 0 },
    { x: -5.6, z: -1.6, type: 1 },
    { x: 1.6, z: 3.8, type: 2 },
    { x: 0.2, z: -5.2, type: 0 },
    { x: 6.2, z: 2.2, type: 1 },
    { x: -6.4, z: 1.8, type: 2 },
  ],
};

function clamp(v, a, b) {
  return v < a ? a : v > b ? b : v;
}
function dist(a, b) {
  return Math.hypot(a.x - b.x, a.z - b.z);
}

export class HideGame {
  constructor({ players, seekerId = null }) {
    this.players = players.map((p, i) => {
      const ang = (i / Math.max(1, players.length)) * Math.PI * 2 + 0.6;
      const r = players.length > 1 ? 1.15 : 0;
      return {
        uid: p.id,
        nickname: p.nickname,
        avatar: p.avatar,
        role: 'hider',
        x: Math.cos(ang) * r,
        z: Math.sin(ang) * r,
        inputX: 0,
        inputZ: 0,
        morphed: false,
        propIdx: null,
        caught: false,
        caughtAt: 0,
        revealUntil: 0,
        scanReadyAt: 0,
      };
    });
    this.seekerUid = seekerId;
    if (this.seekerUid == null || !this.players.some((p) => p.uid === this.seekerUid)) {
      this.seekerUid = this.players[Math.floor(Math.random() * this.players.length)].uid;
    }
    for (const p of this.players) {
      if (p.uid === this.seekerUid) {
        p.role = 'seeker';
        p.x = 0;
        p.z = 0;
      }
    }
    this.phase = 'hide';
    this.phaseElapsed = 0;
    this.totalElapsed = 0;
    this.ended = false;
    this.winner = null;
    this.events = [];
    this.lastScan = null; // { x, z, until }
    this.catchCount = 0;
  }

  emit(ev) {
    this.events.push(ev);
  }

  drainEvents() {
    const out = this.events;
    this.events = [];
    return out;
  }

  byUid(uid) {
    return this.players.find((p) => p.uid === uid);
  }

  setInput(uid, x, z) {
    const p = this.byUid(uid);
    if (!p || p.caught || p.morphed || this.ended) return false;
    const nx = Number(x), nz = Number(z);
    if (!Number.isFinite(nx) || !Number.isFinite(nz)) return false;
    const len = Math.hypot(nx, nz);
    if (len > 1) {
      p.inputX = nx / len;
      p.inputZ = nz / len;
    } else {
      p.inputX = nx;
      p.inputZ = nz;
    }
    return true;
  }

  /** 玩家主动操作：morph 变身 / unmorph 解除变身 / scan 扫描（仅抓捕者） */
  action(uid, action) {
    const p = this.byUid(uid);
    if (!p || this.ended || p.caught) return { ok: false, error: 'invalid' };
    if (action === 'morph') {
      if (p.role !== 'hider') return { ok: false, error: 'not_hider' };
      if (p.morphed) return { ok: false, error: 'already_morphed' };
      if (p.uid === this.seekerUid) return { ok: false, error: 'not_hider' };
      const used = new Set(this.players.filter((q) => q.morphed && q.uid !== p.uid).map((q) => q.propIdx));
      let best = -1;
      let bestD = 1e9;
      for (let i = 0; i < HIDE.props.length; i++) {
        if (used.has(i)) continue;
        const d = Math.hypot(p.x - HIDE.props[i].x, p.z - HIDE.props[i].z);
        if (d <= HIDE.morphDist && d < bestD) { best = i; bestD = d; }
      }
      if (best < 0) return { ok: false, error: 'no_prop_near' };
      p.morphed = true;
      p.propIdx = best;
      p.x = HIDE.props[best].x;
      p.z = HIDE.props[best].z;
      p.inputX = 0; p.inputZ = 0;
      this.emit({ kind: 'morph', uid, propIdx: best });
      return { ok: true };
    }
    if (action === 'unmorph') {
      if (p.role !== 'hider' || !p.morphed) return { ok: false, error: 'not_morphed' };
      p.morphed = false;
      p.propIdx = null;
      this.emit({ kind: 'unmorph', uid });
      return { ok: true };
    }
    if (action === 'scan') {
      if (p.role !== 'seeker') return { ok: false, error: 'not_seeker' };
      if (this.phase !== 'seek') return { ok: false, error: 'wrong_phase' };
      if (this.totalElapsed < p.scanReadyAt) return { ok: false, error: 'scan_cooling' };
      p.scanReadyAt = this.totalElapsed + HIDE.scanCooldown;
      const found = [];
      for (const h of this.players) {
        if (h.role !== 'hider' || h.caught) continue;
        if (Math.hypot(h.x - p.x, h.z - p.z) <= HIDE.scanRadius) {
          h.revealUntil = this.totalElapsed + HIDE.scanReveal;
          found.push(h.uid);
        }
      }
      this.lastScan = { x: p.x, z: p.z, until: this.totalElapsed + 0.9 };
      this.emit({ kind: 'scan', uid: p.uid, x: p.x, z: p.z, found, radius: HIDE.scanRadius });
      return { ok: true };
    }
    return { ok: false, error: 'bad_action' };
  }

  tick(dt) {
    if (this.ended) return;
    this.phaseElapsed += dt;
    this.totalElapsed += dt;
    if (this.phase === 'hide' && this.phaseElapsed >= HIDE.hideTime) {
      this.phase = 'seek';
      this.phaseElapsed = 0;
      this.emit({ kind: 'phase', phase: 'seek' });
    } else if (this.phase === 'seek' && this.phaseElapsed >= HIDE.seekTime) {
      this.end('hiders');
      return;
    }
    for (const p of this.players) {
      if (p.caught || p.morphed) continue;
      if (p.role === 'seeker' && this.phase === 'hide') continue; // 躲藏阶段抓捕者蒙眼不能动
      const len = Math.hypot(p.inputX, p.inputZ);
      if (len < 0.05) continue;
      const speed = p.role === 'seeker' ? HIDE.seekerSpeed : HIDE.hiderSpeed;
      p.x = clamp(p.x + p.inputX * speed * dt, -HIDE.halfX, HIDE.halfX);
      p.z = clamp(p.z + p.inputZ * speed * dt, -HIDE.halfZ, HIDE.halfZ);
    }
    if (this.phase === 'seek') {
      const seeker = this.byUid(this.seekerUid);
      let allCaught = true;
      for (const h of this.players) {
        if (h.role !== 'hider') continue;
        if (h.caught) continue;
        if (dist(seeker, h) <= HIDE.catchDist) {
          h.caught = true;
          h.caughtAt = this.totalElapsed;
          h.morphed = false;
          h.propIdx = null;
          h.revealUntil = 0;
          this.catchCount += 1;
          this.emit({ kind: 'catch', uid: h.uid, seeker: seeker.uid, x: h.x, z: h.z, remaining: this.players.filter((q) => q.role === 'hider' && !q.caught).length });
        } else {
          allCaught = false;
        }
      }
      if (allCaught) this.end('seeker');
    }
  }

  end(winner) {
    if (this.ended) return;
    this.ended = true;
    this.phase = 'ended';
    this.winner = winner;
    this.emit({ kind: 'end', winner });
  }

  aliveHiders() {
    return this.players.filter((p) => p.role === 'hider' && !p.caught).length;
  }

  snapshot() {
    const phaseLeft = this.ended ? 0 : (this.phase === 'hide' ? Math.max(0, HIDE.hideTime - this.phaseElapsed) : Math.max(0, HIDE.seekTime - this.phaseElapsed));
    return {
      phase: this.phase,
      phaseLeft: Number(phaseLeft.toFixed(2)),
      hideTime: HIDE.hideTime,
      seekTime: HIDE.seekTime,
      winner: this.winner || '',
      arena: { halfX: HIDE.halfX, halfZ: HIDE.halfZ },
      props: HIDE.props,
      seekerUid: this.seekerUid,
      players: this.players.map((p) => ({
        uid: p.uid,
        role: p.role,
        x: Number(p.x.toFixed(3)),
        z: Number(p.z.toFixed(3)),
        morphed: p.morphed,
        propIdx: typeof p.propIdx === 'number' ? p.propIdx : -1,
        caught: p.caught,
        reveal: !this.ended && !p.caught && this.totalElapsed < p.revealUntil,
      })),
    };
  }

  rankings() {
    const seeker = this.byUid(this.seekerUid);
    const hiders = this.players.filter((p) => p.role === 'hider');
    const seekerWon = this.winner === 'seeker';
    const sorted = seekerWon
      ? [seeker, ...[...hiders].sort((a, b) => (a.caughtAt || 1e9) - (b.caughtAt || 1e9))]
      : [...hiders].sort((a, b) => Number(a.caught) - Number(b.caught)).concat([seeker]);
    return sorted.map((p, i) => {
      let score;
      let coins;
      if (p.role === 'seeker') {
        score = this.catchCount;
        coins = seekerWon ? 50 : 20;
      } else if (!p.caught) {
        score = 2;
        coins = 35;
      } else {
        score = 1;
        coins = 15;
      }
      return {
        userId: p.uid, nickname: p.nickname, avatar: p.avatar,
        role: p.role, caught: p.caught, rank: i + 1, score, coins,
      };
    });
  }

  /** 获胜方 uid 集合（活动 wins 进度用） */
  winners() {
    if (this.winner === 'seeker') return [this.seekerUid];
    return this.players.filter((p) => p.role === 'hider' && !p.caught).map((p) => p.uid);
  }
}

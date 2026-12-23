// 贪吃蛇纯逻辑（不依赖网络和数据库，方便单测）
export const DIRS = {
  up: { x: 0, y: -1 },
  down: { x: 0, y: 1 },
  left: { x: -1, y: 0 },
  right: { x: 1, y: 0 },
};

function mulberry32(seed) {
  let a = seed >>> 0;
  return function () {
    a |= 0; a = (a + 0x6D2B79F5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

const OPPOSITE = { up: 'down', down: 'up', left: 'right', right: 'left' };

export class SnakeGame {
  constructor({ seed, players, w = 20, h = 20, tickMs = 200, maxMs = 180000 }) {
    this.seed = seed >>> 0;
    this.rand = mulberry32(this.seed);
    this.w = w;
    this.h = h;
    this.tickMs = tickMs;
    this.maxMs = maxMs;
    this.elapsed = 0;
    this.tickCount = 0;
    this.ended = false;
    this.snakes = [];
    this.occupied = new Set();
    this.foods = [];

    const dirKeys = Object.keys(DIRS);
    for (const p of players) {
      // 多次尝试，直到整条蛇身都不和别人重叠
      let placed = null;
      for (let attempt = 0; attempt < 60 && !placed; attempt++) {
        const start = this.findFreeCell(3);
        if (!start) break;
        const [sx, sy] = start;
        const dirKey = dirKeys[Math.floor(this.rand() * dirKeys.length)];
        const d = DIRS[dirKey];
        const body = [];
        let ok = true;
        for (let i = 0; i < 3; i++) {
          const x = (sx - d.x * i + this.w) % this.w;
          const y = (sy - d.y * i + this.h) % this.h;
          if (this.occupied.has(`${x},${y}`)) { ok = false; break; }
          body.push([x, y]);
        }
        if (ok) placed = { body, dirKey };
      }
      if (!placed) continue;
      for (const [x, y] of placed.body) this.occupied.add(`${x},${y}`);
      this.snakes.push({
        uid: p.id, nickname: p.nickname, avatar: p.avatar,
        body: placed.body, dirKey: placed.dirKey, pendingDirKey: placed.dirKey, alive: true, score: 0,
      });
    }
    this.foods.push(this.spawnFood());
    this.foods.push(this.spawnFood());
  }

  findFreeCell(minDistFromHeads = 0) {
    for (let tries = 0; tries < 400; tries++) {
      const x = Math.floor(this.rand() * this.w);
      const y = Math.floor(this.rand() * this.h);
      if (this.occupied.has(`${x},${y}`)) continue;
      if (this.foods.some(([fx, fy]) => fx === x && fy === y)) continue;
      if (minDistFromHeads > 0 && this.snakes.some((s) => Math.abs(s.body[0][0] - x) + Math.abs(s.body[0][1] - y) < minDistFromHeads + 2)) continue;
      if (minDistFromHeads > 0 && this.snakes.some((s) => Math.abs(s.body[0][0] - x) + Math.abs(s.body[0][1] - y) < 4)) continue;
      return [x, y];
    }
    return null;
  }

  spawnFood() {
    const c = this.findFreeCell(0);
    return c || [0, 0];
  }

  setInput(uid, dirKey) {
    if (!DIRS[dirKey]) return false;
    const s = this.snakes.find((x) => x.uid === uid);
    if (!s || !s.alive) return false;
    if (OPPOSITE[dirKey] === s.dirKey) return false;
    s.pendingDirKey = dirKey;
    return true;
  }

  step() {
    if (this.ended) return;
    this.tickCount += 1;
    this.elapsed += this.tickMs;

    // 1. 先应用转向
    for (const s of this.snakes) {
      if (!s.alive) continue;
      if (s.pendingDirKey && OPPOSITE[s.pendingDirKey] !== s.dirKey) s.dirKey = s.pendingDirKey;
    }

    // 2. 计算新头
    const moves = new Map();
    for (const s of this.snakes) {
      if (!s.alive) continue;
      const d = DIRS[s.dirKey];
      const [hx, hy] = s.body[0];
      const nx = hx + d.x;
      const ny = hy + d.y;
      const eatIdx = this.foods.findIndex(([fx, fy]) => fx === nx && fy === ny);
      moves.set(s.uid, { nx, ny, eatIdx });
    }

    // 3. 生成每个蛇的新身体
    const nextBodies = new Map();
    for (const s of this.snakes) {
      if (!s.alive) continue;
      const { nx, ny, eatIdx } = moves.get(s.uid);
      const grow = eatIdx >= 0;
      const body = [[nx, ny], ...s.body];
      if (!grow) body.pop();
      nextBodies.set(s.uid, { body, nx, ny, grow, eatIdx });
    }

    // 4. 判定死亡
    const dead = [];
    for (const s of this.snakes) {
      if (!s.alive) continue;
      const { nx, ny, body } = nextBodies.get(s.uid);
      let isDead = nx < 0 || ny < 0 || nx >= this.w || ny >= this.h;
      if (!isDead) {
        // 撞自己（新身体去掉头之后的部分）
        for (let i = 1; i < body.length; i++) {
          if (body[i][0] === nx && body[i][1] === ny) { isDead = true; break; }
        }
      }
      if (!isDead) {
        for (const o of this.snakes) {
          if (o.uid === s.uid || !o.alive) continue;
          const ob = nextBodies.get(o.uid).body;
          // 对方的新身体（含头，头碰头同归于尽）
          for (let i = 0; i < ob.length; i++) {
            if (ob[i][0] === nx && ob[i][1] === ny) { isDead = true; break; }
          }
          if (isDead) break;
        }
      }
      if (isDead) dead.push(s.uid);
    }

    // 5. 应用结果
    for (const s of this.snakes) {
      if (!s.alive) continue;
      if (dead.includes(s.uid)) {
        s.alive = false;
        continue;
      }
      const { body, eatIdx } = nextBodies.get(s.uid);
      for (const [x, y] of s.body) this.occupied.delete(`${x},${y}`);
      s.body = body;
      for (const [x, y] of s.body) this.occupied.add(`${x},${y}`);
      if (eatIdx >= 0) {
        s.score += 1;
        this.foods.splice(eatIdx, 1);
        const nf = this.spawnFood();
        if (nf) this.foods.push(nf);
      }
    }

    // 6. 结束判定
    const alive = this.snakes.filter((s) => s.alive);
    if (alive.length <= 1 || this.elapsed >= this.maxMs) {
      this.ended = true;
    }
  }

  rankings() {
    return [...this.snakes]
      .sort((a, b) => {
        if (a.alive !== b.alive) return a.alive ? -1 : 1;
        if (b.score !== a.score) return b.score - a.score;
        return b.body.length - a.body.length;
      })
      .map((s, i) => ({
        userId: s.uid, nickname: s.nickname, avatar: s.avatar,
        rank: i + 1, score: s.score, alive: s.alive, length: s.body.length,
      }));
  }

  snapshot() {
    return {
      tick: this.tickCount,
      grid: { w: this.w, h: this.h },
      foods: this.foods,
      snakes: this.snakes.map((s) => ({
        uid: s.uid, alive: s.alive, score: s.score, body: s.body,
      })),
    };
  }
}

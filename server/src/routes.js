import crypto from 'node:crypto';
import { Router } from 'express';
import { q, tx } from './db.js';
import {
  hashPassword, verifyPassword, createUserSession, publicUser, userByToken, adminByToken,
  addCoins, logAdmin, sha256, createAdminSession,
} from './auth.js';

const CHECKIN_REWARDS = [10, 10, 15, 15, 20, 20, 50];
const SERVER_VERSION = '1.0.0';

function bjDate(offsetDays = 0) {
  const d = new Date(Date.now() + 8 * 3600 * 1000 + offsetDays * 86400 * 1000);
  return d.toISOString().slice(0, 10);
}

function toDateStr(v) {
  if (v instanceof Date) return v.toISOString().slice(0, 10);
  return String(v).slice(0, 10);
}

function fail(res, status, error, message) {
  return res.status(status).json({ ok: false, error, message });
}

function wrap(fn) {
  return (req, res) => Promise.resolve(fn(req, res)).catch((e) => {
    if (e.code === 'insufficient_coins') return fail(res, 400, 'insufficient_coins', '金币不足');
    console.error('[api]', req.method, req.path, e);
    return fail(res, 500, 'server_error', '服务器开小差了，稍后再试');
  });
}

const API_ERRORS = {
  insufficient_coins: [400, '金币不足'],
  already_owned: [409, '已经拥有该物品'],
  already_checked: [409, '今天已经签到过了'],
  not_completed: [400, '还没达到领取条件'],
  already_claimed: [409, '奖励已经领取过了'],
  not_found: [404, '内容不存在'],
  username_taken: [409, '用户名已被注册'],
};

const wrapAsync = (fn) => (req, res) => Promise.resolve(fn(req, res)).catch((e) => {
  if (e.code && API_ERRORS[e.code]) {
    const [status, message] = API_ERRORS[e.code];
    return fail(res, status, e.code, message);
  }
  console.error('[api]', req.method, req.path, e);
  return fail(res, 500, 'server_error', '服务器开小差了，稍后再试');
});

async function getConfigMap() {
  const rows = await q('SELECT k, v FROM game_config');
  const out = {};
  for (const r of rows) out[r.k] = r.v;
  return out;
}

export function makeApiRouter(hub) {
  const r = Router();

  r.get('/health', (req, res) => res.json({ ok: true, data: { ts: Date.now(), version: SERVER_VERSION } }));

  // ---------- config ----------
  r.get('/config', wrapAsync(async (req, res) => {
    const cfg = await getConfigMap();
    const modes = [
      { id: 'snake', name: '贪吃蛇', enabled: true, players: 4 },
      { id: 'hide', name: '躲猫猫', enabled: false, players: 8 },
      { id: 'gun', name: '枪战', enabled: false, players: 8 },
      { id: 'parkour', name: '酷跑', enabled: false, players: 4 },
      { id: 'stage', name: '闯关', enabled: false, players: 4 },
      { id: 'maze', name: '迷宫解密', enabled: false, players: 4 },
    ];
    res.json({
      ok: true,
      data: {
        minVersion: cfg.min_version || '1.0.0',
        maintenance: cfg.maintenance === '1',
        notice: cfg.notice || '',
        modes,
      },
    });
  }));

  // ---------- auth ----------
  r.post('/auth/register', wrapAsync(async (req, res) => {
    const { username, password, nickname } = req.body || {};
    if (typeof username !== 'string' || !/^[a-zA-Z0-9_]{3,20}$/.test(username)) {
      return fail(res, 400, 'invalid_username', '用户名需 3-20 位字母、数字或下划线');
    }
    if (typeof password !== 'string' || password.length < 6 || password.length > 64) {
      return fail(res, 400, 'invalid_password', '密码需 6-64 位');
    }
    const nick = (typeof nickname === 'string' ? nickname.trim() : '') || username;
    if (nick.length < 1 || nick.length > 16) return fail(res, 400, 'invalid_nickname', '昵称需 1-16 个字符');
    const exists = await q('SELECT id FROM users WHERE username = ?', [username]);
    if (exists.length) return fail(res, 409, 'username_taken', '用户名已被注册');
    const hash = hashPassword(password);
    const ret = await q(
      'INSERT INTO users (username, password_hash, nickname, avatar, coins, last_login_at, last_ip) VALUES (?,?,?,?,?,NOW(),?)',
      [username, hash, nick, 'avatar_1', 100, req.ip || ''],
    );
    const id = ret.insertId;
    const token = await createUserSession(id);
    const rows = await q('SELECT * FROM users WHERE id = ?', [id]);
    res.json({ ok: true, data: { token, user: publicUser(rows[0]) } });
  }));

  r.post('/auth/login', wrapAsync(async (req, res) => {
    const { username, password } = req.body || {};
    if (typeof username !== 'string' || typeof password !== 'string') {
      return fail(res, 400, 'invalid_params', '请输入用户名和密码');
    }
    const rows = await q('SELECT * FROM users WHERE username = ?', [username]);
    const u = rows[0];
    if (!u || !verifyPassword(password, u.password_hash)) {
      return fail(res, 401, 'bad_credentials', '用户名或密码错误');
    }
    if (u.status !== 1 || (u.ban_until && new Date(u.ban_until).getTime() > Date.now())) {
      return fail(res, 403, 'banned', u.ban_reason ? `账号已被封禁：${u.ban_reason}` : '账号已被封禁');
    }
    const token = await createUserSession(u.id);
    await q('UPDATE users SET last_login_at = NOW(), last_ip = ? WHERE id = ?', [req.ip || '', u.id]);
    res.json({ ok: true, data: { token, user: publicUser(u) } });
  }));

  r.post('/auth/logout', wrapAsync(async (req, res) => {
    const h = req.headers.authorization || '';
    if (h.startsWith('Bearer ')) {
      await q('DELETE FROM sessions WHERE token_hash = ?', [sha256(h.slice(7).trim())]);
    }
    res.json({ ok: true, data: {} });
  }));

  // ---- authenticated user middleware for the rest ----
  const auth = (handler) => wrapAsync(async (req, res) => {
    const u = await userByToken(req.headers.authorization);
    if (!u) return fail(res, 401, 'unauthorized', '请先登录');
    req.user = u;
    return handler(req, res);
  });

  r.get('/me', auth(async (req, res) => {
    res.json({ ok: true, data: publicUser(req.user) });
  }));

  r.post('/me/profile', auth(async (req, res) => {
    const { nickname, avatar } = req.body || {};
    const sets = [];
    const vals = [];
    if (nickname !== undefined) {
      if (typeof nickname !== 'string' || nickname.trim().length < 1 || nickname.trim().length > 16) {
        return fail(res, 400, 'invalid_nickname', '昵称需 1-16 个字符');
      }
      sets.push('nickname = ?');
      vals.push(nickname.trim());
    }
    if (avatar !== undefined) {
      if (typeof avatar !== 'string' || !/^avatar_[1-9]$/.test(avatar)) {
        return fail(res, 400, 'invalid_avatar', '头像不合法');
      }
      sets.push('avatar = ?');
      vals.push(avatar);
    }
    if (!sets.length) return fail(res, 400, 'invalid_params', '没有要修改的内容');
    vals.push(req.user.id);
    await q(`UPDATE users SET ${sets.join(', ')} WHERE id = ?`, vals);
    const rows = await q('SELECT * FROM users WHERE id = ?', [req.user.id]);
    res.json({ ok: true, data: publicUser(rows[0]) });
  }));

  // ---------- checkin ----------
  r.get('/checkin', auth(async (req, res) => {
    const today = bjDate(0);
    const yesterday = bjDate(-1);
    const rows = await q('SELECT date, streak FROM checkins WHERE user_id = ? ORDER BY date DESC LIMIT 1', [req.user.id]);
    const last = rows[0];
    const lastDate = last ? toDateStr(last.date) : null;
    let canCheckin = true;
    let streak = 0;
    let todayIndex;
    if (lastDate === today) {
      canCheckin = false;
      streak = last.streak;
      todayIndex = ((last.streak - 1) % 7) + 1;
    } else {
      streak = lastDate === yesterday ? last.streak : 0;
      todayIndex = (streak % 7) + 1;
    }
    res.json({
      ok: true,
      data: {
        canCheckin,
        streak,
        todayIndex,
        days: CHECKIN_REWARDS.map((reward, i) => ({ day: i + 1, reward })),
      },
    });
  }));

  r.post('/checkin', auth(async (req, res) => {
    const today = bjDate(0);
    const yesterday = bjDate(-1);
    const result = await tx(async (conn) => {
      const [lastRows] = await conn.query('SELECT date, streak FROM checkins WHERE user_id = ? ORDER BY date DESC LIMIT 1', [req.user.id]);
      const last = lastRows[0];
      const lastDate = last ? toDateStr(last.date) : null;
      if (lastDate === today) {
        const e = new Error('already_checked');
        e.code = 'already_checked';
        throw e;
      }
      const streak = lastDate === yesterday ? last.streak + 1 : 1;
      const dayIndex = ((streak - 1) % 7) + 1;
      const reward = CHECKIN_REWARDS[dayIndex - 1];
      await conn.query('INSERT INTO checkins (user_id, date, streak, day_index, reward) VALUES (?,?,?,?,?)', [req.user.id, today, streak, dayIndex, reward]);
      const coins = await addCoins(conn, req.user.id, reward, 'checkin', today);
      return { reward, coins, streak, todayIndex: dayIndex };
    });
    res.json({ ok: true, data: result });
  }));

  // ---------- shop ----------
  r.get('/shop', auth(async (req, res) => {
    const items = await q('SELECT * FROM shop_items WHERE on_sale = 1 ORDER BY sort ASC, id ASC');
    const owned = await q('SELECT item_id FROM user_items WHERE user_id = ?', [req.user.id]);
    const ownedSet = new Set(owned.map((o) => o.item_id));
    res.json({
      ok: true,
      data: items.map((i) => ({
        id: i.id, type: i.type, name: i.name, desc: i.description, price: i.price, icon: i.icon,
        owned: ownedSet.has(i.id),
      })),
    });
  }));

  r.get('/me/items', auth(async (req, res) => {
    const owned = await q('SELECT item_id FROM user_items WHERE user_id = ?', [req.user.id]);
    res.json({ ok: true, data: { items: owned.map((o) => o.item_id) } });
  }));

  r.post('/shop/buy', auth(async (req, res) => {
    const itemId = Number((req.body || {}).itemId);
    if (!Number.isInteger(itemId)) return fail(res, 400, 'invalid_params', '商品不存在');
    const out = await tx(async (conn) => {
      const [items] = await conn.query('SELECT * FROM shop_items WHERE id = ? AND on_sale = 1', [itemId]);
      if (!items.length) { const e = new Error('not_found'); e.code = 'not_found'; throw e; }
      const item = items[0];
      const [already] = await conn.query('SELECT 1 FROM user_items WHERE user_id = ? AND item_id = ?', [req.user.id, itemId]);
      if (already.length) { const e = new Error('already_owned'); e.code = 'already_owned'; throw e; }
      const coins = await addCoins(conn, req.user.id, -item.price, 'shop_buy', String(itemId));
      await conn.query('INSERT INTO user_items (user_id, item_id, source) VALUES (?,?,?)', [req.user.id, itemId, 'shop']);
      const [owned] = await conn.query('SELECT item_id FROM user_items WHERE user_id = ?', [req.user.id]);
      return { coins, owned: owned.map((o) => o.item_id) };
    });
    res.json({ ok: true, data: out });
  }));

  // ---------- events ----------
  r.get('/events', auth(async (req, res) => {
    const evs = await q(
      `SELECT * FROM events WHERE status = 1 AND start_at <= NOW() AND end_at >= NOW() ORDER BY id DESC`,
    );
    const prog = await q('SELECT * FROM event_progress WHERE user_id = ?', [req.user.id]);
    const pm = new Map(prog.map((p) => [p.event_id, p]));
    res.json({
      ok: true,
      data: evs.map((e) => {
        const p = pm.get(e.id);
        return {
          id: e.id, title: e.title, desc: e.description, startAt: e.start_at, endAt: e.end_at,
          rule: e.rule_type, target: e.target, progress: p ? p.progress : 0,
          reward: e.reward, rewardType: e.reward_type, claimed: !!(p && p.claimed),
        };
      }),
    });
  }));

  r.post('/events/:id/claim', auth(async (req, res) => {
    const eventId = Number(req.params.id);
    const out = await tx(async (conn) => {
      const [evs] = await conn.query('SELECT * FROM events WHERE id = ? AND status = 1 AND start_at <= NOW() AND end_at >= NOW()', [eventId]);
      if (!evs.length) { const e = new Error('not_found'); e.code = 'not_found'; throw e; }
      const ev = evs[0];
      const [ps] = await conn.query('SELECT * FROM event_progress WHERE event_id = ? AND user_id = ? FOR UPDATE', [eventId, req.user.id]);
      const p = ps[0];
      if (!p || p.progress < ev.target) { const e = new Error('not_completed'); e.code = 'not_completed'; throw e; }
      if (p.claimed) { const e = new Error('already_claimed'); e.code = 'already_claimed'; throw e; }
      await conn.query('UPDATE event_progress SET claimed = 1 WHERE event_id = ? AND user_id = ?', [eventId, req.user.id]);
      let coins;
      if (ev.reward_type === 'coins') {
        coins = await addCoins(conn, req.user.id, ev.reward, 'event_reward', String(eventId));
      } else {
        const [u] = await conn.query('SELECT coins FROM users WHERE id = ?', [req.user.id]);
        coins = u[0].coins;
      }
      return { reward: ev.reward, coins };
    });
    res.json({ ok: true, data: out });
  }));

  // ---------- admin ----------
  r.post('/admin/login', wrapAsync(async (req, res) => {
    const { username, password } = req.body || {};
    if (typeof username !== 'string' || typeof password !== 'string') return fail(res, 400, 'invalid_params', '请输入账号和密码');
    const rows = await q('SELECT * FROM admin_users WHERE username = ?', [username]);
    const a = rows[0];
    if (!a || !verifyPassword(password, a.password_hash)) return fail(res, 401, 'bad_credentials', '账号或密码错误');
    const token = await createAdminSession(a.id);
    await q('UPDATE admin_users SET last_login_at = NOW() WHERE id = ?', [a.id]);
    res.json({ ok: true, data: { token, admin: { id: a.id, username: a.username, role: a.role } } });
  }));

  const adminAuth = (fn) => async (req, res) => {
    const a = await adminByToken(req.headers.authorization);
    if (!a) return fail(res, 401, 'unauthorized', '请先登录管理后台');
    req.admin = a;
    try {
      return await fn(req, res);
    } catch (e) {
      if (['insufficient_coins', 'already_owned', 'not_found', 'not_completed', 'already_claimed'].includes(e.code)) {
        const map = {
          insufficient_coins: [400, '金币不足'], already_owned: [409, '已拥有'],
          not_found: [404, '不存在'], not_completed: [400, '未达成'], already_claimed: [409, '已领取'],
        };
        return fail(res, map[e.code][0], e.code, map[e.code][1]);
      }
      console.error('[admin]', req.method, req.path, e);
      return fail(res, 500, 'server_error', '服务器错误');
    }
  };

  r.get('/admin/overview', adminAuth(async (req, res) => {
    const [[users]] = await Promise.all([q('SELECT COUNT(*) AS total, SUM(coins) AS coins FROM users')]);
    const [[today]] = await Promise.all([q('SELECT COUNT(*) AS n FROM users WHERE DATE(created_at) = ?', [bjDate(0)])]);
    const [matches] = await Promise.all([q('SELECT COUNT(*) AS n FROM matches WHERE DATE(started_at) = ?', [bjDate(0)])]);
    const [online] = [hub.onlineCount()];
    const [ledger] = await Promise.all([q('SELECT COALESCE(SUM(delta),0) AS n FROM coin_ledger WHERE reason <> "shop_buy" AND DATE(created_at) = ?', [bjDate(0)])]);
    res.json({
      ok: true,
      data: {
        users: users.total, coinsTotal: Number(users.coins || 0),
        newUsersToday: today.n, matchesToday: matches[0].n, online,
        coinsIssuedToday: Number(ledger[0].n || 0),
        rooms: hub.listRooms(),
      },
    });
  }));

  r.get('/admin/users', adminAuth(async (req, res) => {
    const query = String(req.query.query || '').trim();
    const page = Math.max(1, Number(req.query.page) || 1);
    const pageSize = 20;
    const where = query ? 'WHERE username LIKE ? OR nickname LIKE ?' : '';
    const params = query ? [`%${query}%`, `%${query}%`] : [];
    const rows = await q(
      `SELECT id, username, nickname, avatar, coins, level, exp, wins, matches, status, ban_until, ban_reason, created_at, last_login_at
       FROM users ${where} ORDER BY id DESC LIMIT ? OFFSET ?`,
      [...params, pageSize, (page - 1) * pageSize],
    );
    const [cnt] = [await q(`SELECT COUNT(*) AS n FROM users ${where}`, params)];
    res.json({ ok: true, data: { total: cnt[0].n, page, pageSize, list: rows } });
  }));

  r.post('/admin/users/:id/coins', adminAuth(async (req, res) => {
    const userId = Number(req.params.id);
    const delta = Number((req.body || {}).delta);
    const reason = String((req.body || {}).reason || '').trim();
    if (!Number.isInteger(delta) || delta === 0) return fail(res, 400, 'invalid_params', '金币增减值不合法');
    if (!reason) return fail(res, 400, 'invalid_params', '必须填写原因');
    const coins = await tx((conn) => addCoins(conn, userId, delta, 'admin_adjust', reason.slice(0, 64)));
    await logAdmin(req.admin.id, 'user_coins', 'user', userId, { delta, reason }, req.ip);
    res.json({ ok: true, data: { coins } });
  }));

  r.post('/admin/users/:id/ban', adminAuth(async (req, res) => {
    const userId = Number(req.params.id);
    const { banDays, reason } = req.body || {};
    const days = Number(banDays);
    if (!Number.isFinite(days) || days <= 0) return fail(res, 400, 'invalid_params', '封禁天数不合法');
    const until = new Date(Date.now() + days * 86400 * 1000);
    await q('UPDATE users SET status = 0, ban_until = ?, ban_reason = ? WHERE id = ?', [until, String(reason || '').slice(0, 200), userId]);
    await q('DELETE FROM sessions WHERE user_id = ?', [userId]);
    hub.kickUser(userId, '账号已被封禁');
    await logAdmin(req.admin.id, 'user_ban', 'user', userId, { days, reason }, req.ip);
    res.json({ ok: true, data: {} });
  }));

  r.post('/admin/users/:id/unban', adminAuth(async (req, res) => {
    const userId = Number(req.params.id);
    await q('UPDATE users SET status = 1, ban_until = NULL, ban_reason = NULL WHERE id = ?', [userId]);
    await logAdmin(req.admin.id, 'user_unban', 'user', userId, {}, req.ip);
    res.json({ ok: true, data: {} });
  }));

  // shop items CRUD
  r.get('/admin/shop-items', adminAuth(async (req, res) => {
    res.json({ ok: true, data: await q('SELECT * FROM shop_items ORDER BY sort ASC, id ASC') });
  }));
  r.post('/admin/shop-items', adminAuth(async (req, res) => {
    const { type, name, description, price, icon, on_sale, sort } = req.body || {};
    if (!/^[a-z_]{2,16}$/.test(String(type || '')) || !String(name || '').trim()) return fail(res, 400, 'invalid_params', '请填写名称和类型');
    if (!Number.isInteger(Number(price)) || Number(price) < 0) return fail(res, 400, 'invalid_params', '价格不合法');
    const ret = await q(
      'INSERT INTO shop_items (type, name, description, price, icon, on_sale, sort) VALUES (?,?,?,?,?,?,?)',
      [type, String(name).slice(0, 64), String(description || '').slice(0, 255), Number(price), String(icon || '').slice(0, 64), on_sale ? 1 : 0, Number(sort) || 0],
    );
    await logAdmin(req.admin.id, 'shop_add', 'shop_item', ret.insertId, req.body, req.ip);
    res.json({ ok: true, data: { id: ret.insertId } });
  }));
  r.put('/admin/shop-items/:id', adminAuth(async (req, res) => {
    const id = Number(req.params.id);
    const { type, name, description, price, icon, on_sale, sort } = req.body || {};
    await q(
      'UPDATE shop_items SET type=?, name=?, description=?, price=?, icon=?, on_sale=?, sort=? WHERE id=?',
      [type, String(name || '').slice(0, 64), String(description || '').slice(0, 255), Number(price) || 0, String(icon || '').slice(0, 64), on_sale ? 1 : 0, Number(sort) || 0, id],
    );
    await logAdmin(req.admin.id, 'shop_edit', 'shop_item', id, req.body, req.ip);
    res.json({ ok: true, data: {} });
  }));
  r.delete('/admin/shop-items/:id', adminAuth(async (req, res) => {
    const id = Number(req.params.id);
    await q('DELETE FROM shop_items WHERE id = ?', [id]);
    await logAdmin(req.admin.id, 'shop_del', 'shop_item', id, {}, req.ip);
    res.json({ ok: true, data: {} });
  }));

  // events CRUD
  r.get('/admin/events', adminAuth(async (req, res) => {
    res.json({ ok: true, data: await q('SELECT * FROM events ORDER BY id DESC') });
  }));
  r.post('/admin/events', adminAuth(async (req, res) => {
    const { title, description, rule_type, target, reward, reward_type, start_at, end_at, status } = req.body || {};
    if (!String(title || '').trim()) return fail(res, 400, 'invalid_params', '请填写标题');
    const ret = await q(
      'INSERT INTO events (title, description, rule_type, target, reward, reward_type, start_at, end_at, status) VALUES (?,?,?,?,?,?,?,?,?)',
      [String(title).slice(0, 64), String(description || '').slice(0, 255), String(rule_type || 'play_matches'), Number(target) || 1, Number(reward) || 0, String(reward_type || 'coins'), start_at || new Date(), end_at || new Date(Date.now() + 7 * 86400 * 1000), status ? 1 : 0],
    );
    await logAdmin(req.admin.id, 'event_add', 'event', ret.insertId, req.body, req.ip);
    res.json({ ok: true, data: { id: ret.insertId } });
  }));
  r.put('/admin/events/:id', adminAuth(async (req, res) => {
    const id = Number(req.params.id);
    const { title, description, rule_type, target, reward, reward_type, start_at, end_at, status } = req.body || {};
    await q(
      'UPDATE events SET title=?, description=?, rule_type=?, target=?, reward=?, reward_type=?, start_at=?, end_at=?, status=? WHERE id=?',
      [String(title || '').slice(0, 64), String(description || '').slice(0, 255), String(rule_type || 'play_matches'), Number(target) || 1, Number(reward) || 0, String(reward_type || 'coins'), start_at || new Date(), end_at || new Date(), status ? 1 : 0, id],
    );
    await logAdmin(req.admin.id, 'event_edit', 'event', id, req.body, req.ip);
    res.json({ ok: true, data: {} });
  }));
  r.delete('/admin/events/:id', adminAuth(async (req, res) => {
    const id = Number(req.params.id);
    await q('DELETE FROM events WHERE id = ?', [id]);
    await logAdmin(req.admin.id, 'event_del', 'event', id, {}, req.ip);
    res.json({ ok: true, data: {} });
  }));

  // announcements
  r.get('/admin/announcements', adminAuth(async (req, res) => {
    res.json({ ok: true, data: await q('SELECT * FROM announcements ORDER BY id DESC LIMIT 50') });
  }));
  r.post('/admin/announcements', adminAuth(async (req, res) => {
    const { title, content, start_at, end_at } = req.body || {};
    if (!String(content || '').trim()) return fail(res, 400, 'invalid_params', '请填写内容');
    const ret = await q(
      'INSERT INTO announcements (title, content, start_at, end_at, status, created_by) VALUES (?,?,?,?,1,?)',
      [String(title || '公告').slice(0, 100), String(content).slice(0, 2000), start_at || new Date(), end_at || new Date(Date.now() + 7 * 86400 * 1000), req.admin.id],
    );
    await logAdmin(req.admin.id, 'announcement_add', 'announcement', ret.insertId, req.body, req.ip);
    res.json({ ok: true, data: { id: ret.insertId } });
  }));
  r.delete('/admin/announcements/:id', adminAuth(async (req, res) => {
    await q('DELETE FROM announcements WHERE id = ?', [Number(req.params.id)]);
    await logAdmin(req.admin.id, 'announcement_del', 'announcement', req.params.id, {}, req.ip);
    res.json({ ok: true, data: {} });
  }));

  // matches / ledger / audit / config / rooms
  r.get('/admin/matches', adminAuth(async (req, res) => {
    const page = Math.max(1, Number(req.query.page) || 1);
    const list = await q('SELECT * FROM matches ORDER BY id DESC LIMIT 20 OFFSET ?', [(page - 1) * 20]);
    for (const m of list) {
      m.players = await q('SELECT mp.*, u.nickname, u.username FROM match_players mp JOIN users u ON u.id = mp.user_id WHERE mp.match_id = ?', [m.id]);
    }
    res.json({ ok: true, data: list });
  }));

  r.get('/admin/ledger', adminAuth(async (req, res) => {
    const userId = Number(req.query.userId) || 0;
    const rows = userId
      ? await q('SELECT * FROM coin_ledger WHERE user_id = ? ORDER BY id DESC LIMIT 50', [userId])
      : await q('SELECT * FROM coin_ledger ORDER BY id DESC LIMIT 50');
    res.json({ ok: true, data: rows });
  }));

  r.get('/admin/audit-log', adminAuth(async (req, res) => {
    const rows = await q(
      `SELECT l.*, a.username AS admin_username FROM admin_audit_log l LEFT JOIN admin_users a ON a.id = l.admin_id ORDER BY l.id DESC LIMIT 100`,
    );
    res.json({ ok: true, data: rows });
  }));

  r.get('/admin/config', adminAuth(async (req, res) => {
    res.json({ ok: true, data: await getConfigMap() });
  }));
  r.put('/admin/config', adminAuth(async (req, res) => {
    const body = req.body || {};
    for (const k of Object.keys(body)) {
      if (!/^[a-z_]{2,40}$/.test(k)) continue;
      await q('INSERT INTO game_config (k, v) VALUES (?,?) ON DUPLICATE KEY UPDATE v = VALUES(v)', [k, String(body[k])]);
    }
    await logAdmin(req.admin.id, 'config_edit', 'config', '', body, req.ip);
    res.json({ ok: true, data: await getConfigMap() });
  }));

  r.get('/admin/rooms', adminAuth(async (req, res) => {
    res.json({ ok: true, data: hub.listRooms(true) });
  }));
  r.post('/admin/rooms/:id/close', adminAuth(async (req, res) => {
    hub.closeRoom(req.params.id, '管理员关闭了房间');
    await logAdmin(req.admin.id, 'room_close', 'room', req.params.id, {}, req.ip);
    res.json({ ok: true, data: {} });
  }));

  r.use((req, res) => fail(res, 404, 'not_found', '接口不存在'));

  return r;
}

export { getConfigMap, wrap };

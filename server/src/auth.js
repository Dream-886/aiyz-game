import crypto from 'node:crypto';
import { q, tx } from './db.js';

export function hashPassword(pw) {
  const salt = crypto.randomBytes(16).toString('hex');
  const hash = crypto.scryptSync(pw, salt, 64).toString('hex');
  return `scrypt$${salt}$${hash}`;
}

export function verifyPassword(pw, stored) {
  try {
    const [algo, salt, hash] = String(stored).split('$');
    if (algo !== 'scrypt') return false;
    const got = crypto.scryptSync(pw, salt, 64);
    const want = Buffer.from(hash, 'hex');
    return got.length === want.length && crypto.timingSafeEqual(got, want);
  } catch {
    return false;
  }
}

export function sha256(s) {
  return crypto.createHash('sha256').update(s).digest('hex');
}

export function newToken() {
  return crypto.randomBytes(32).toString('hex');
}

export async function createUserSession(userId) {
  const token = newToken();
  const expires = new Date(Date.now() + 30 * 24 * 3600 * 1000);
  await q('INSERT INTO sessions (token_hash, user_id, expires_at) VALUES (?,?,?)', [sha256(token), userId, expires]);
  return token;
}

export async function createAdminSession(adminId) {
  const token = newToken();
  const expires = new Date(Date.now() + 12 * 3600 * 1000);
  await q('INSERT INTO admin_sessions (token_hash, admin_id, expires_at) VALUES (?,?,?)', [sha256(token), adminId, expires]);
  return token;
}

export function publicUser(row) {
  return {
    id: row.id,
    username: row.username,
    nickname: row.nickname,
    avatar: row.avatar,
    coins: row.coins,
    level: row.level,
    exp: row.exp,
    wins: row.wins,
    matches: row.matches,
    createdAt: row.created_at,
  };
}

export async function userByToken(authHeader) {
  if (!authHeader || !authHeader.startsWith('Bearer ')) return null;
  const token = authHeader.slice(7).trim();
  if (!token) return null;
  const rows = await q(
    `SELECT u.* FROM sessions s JOIN users u ON u.id = s.user_id
     WHERE s.token_hash = ? AND s.expires_at > NOW() LIMIT 1`,
    [sha256(token)],
  );
  if (!rows.length) return null;
  const u = rows[0];
  if (u.status !== 1) return null;
  if (u.ban_until && new Date(u.ban_until).getTime() > Date.now()) return null;
  return u;
}

export async function adminByToken(authHeader) {
  if (!authHeader || !authHeader.startsWith('Bearer ')) return null;
  const token = authHeader.slice(7).trim();
  if (!token) return null;
  const rows = await q(
    `SELECT a.* FROM admin_sessions s JOIN admin_users a ON a.id = s.admin_id
     WHERE s.token_hash = ? AND s.expires_at > NOW() LIMIT 1`,
    [sha256(token)],
  );
  return rows[0] || null;
}

export async function addCoins(conn, userId, delta, reason, refId = null) {
  const [rows] = await conn.query('SELECT coins FROM users WHERE id = ? FOR UPDATE', [userId]);
  if (!rows.length) throw new Error('user_not_found');
  const balance = rows[0].coins + delta;
  if (balance < 0) {
    const err = new Error('insufficient_coins');
    err.code = 'insufficient_coins';
    throw err;
  }
  await conn.query('UPDATE users SET coins = ? WHERE id = ?', [balance, userId]);
  await conn.query(
    'INSERT INTO coin_ledger (user_id, delta, balance_after, reason, ref_id) VALUES (?,?,?,?,?)',
    [userId, delta, balance, reason, refId],
  );
  return balance;
}

export async function creditCoins(userId, delta, reason, refId = null) {
  return tx((conn) => addCoins(conn, userId, delta, reason, refId));
}

export async function logAdmin(adminId, action, targetType, targetId, detail, ip) {
  await q(
    'INSERT INTO admin_audit_log (admin_id, action, target_type, target_id, detail, ip) VALUES (?,?,?,?,?,?)',
    [adminId, action, targetType || '', targetId == null ? '' : String(targetId), detail ? JSON.stringify(detail) : null, ip || ''],
  );
}

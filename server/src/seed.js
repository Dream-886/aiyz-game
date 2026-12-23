import { q, pool } from './db.js';
import { hashPassword } from './auth.js';

const SHOP_ITEMS = [
  ['skin', '星尘皮肤', '角色皮肤：星尘渐变', 200, 'skin_stardust', 1, 1],
  ['skin', '炽焰皮肤', '角色皮肤：炽焰红金', 300, 'skin_flame', 1, 2],
  ['skin', '极光皮肤', '角色皮肤：极光蓝绿', 300, 'skin_aurora', 1, 3],
  ['frame', '鎏金头像框', '头像框：鎏金细边', 150, 'frame_gold', 1, 4],
  ['frame', '霓虹头像框', '头像框：霓虹脉冲', 150, 'frame_neon', 1, 5],
  ['frame', '樱花头像框', '头像框：樱花飘落', 200, 'frame_sakura', 1, 6],
];

async function main() {
  // 管理员账号（默认 dream / 取自 ADMIN_PASSWORD，没有则跳过并提示）
  const adminUser = process.env.ADMIN_USER || 'dream';
  const adminPass = process.env.ADMIN_PASSWORD;
  if (adminPass) {
    const exists = await q('SELECT id FROM admin_users WHERE username = ?', [adminUser]);
    if (exists.length) {
      console.log('[seed] admin exists:', adminUser);
    } else {
      await q('INSERT INTO admin_users (username, password_hash, role) VALUES (?,?,?)', [adminUser, hashPassword(adminPass), 'super']);
      console.log('[seed] admin created:', adminUser);
    }
  } else {
    console.log('[seed] ADMIN_PASSWORD 未设置，跳过管理员创建');
  }

  const itemCount = (await q('SELECT COUNT(*) AS n FROM shop_items'))[0].n;
  if (itemCount === 0) {
    for (const it of SHOP_ITEMS) {
      await q('INSERT INTO shop_items (type, name, description, price, icon, on_sale, sort) VALUES (?,?,?,?,?,?,?)', it);
    }
    console.log('[seed] shop items created:', SHOP_ITEMS.length);
  }

  const evCount = (await q('SELECT COUNT(*) AS n FROM events'))[0].n;
  if (evCount === 0) {
    await q(
      `INSERT INTO events (title, description, rule_type, target, reward, reward_type, start_at, end_at, status)
       VALUES (?,?,?,?,?,?,NOW(), DATE_ADD(NOW(), INTERVAL 30 DAY), 1)`,
      ['新手任务：完成 3 局对战', '在贪吃蛇模式完成 3 局对战，即可领取奖励', 'play_matches', 3, 50, 'coins'],
    );
    await q(
      `INSERT INTO events (title, description, rule_type, target, reward, reward_type, start_at, end_at, status)
       VALUES (?,?,?,?,?,?,NOW(), DATE_ADD(NOW(), INTERVAL 30 DAY), 1)`,
      ['首胜挑战：贪吃蛇拿 1 次第一', '在贪吃蛇模式拿到一次第 1 名', 'wins', 1, 80, 'coins'],
    );
    console.log('[seed] events created: 2');
  }

  const cfg = await q('SELECT COUNT(*) AS n FROM game_config');
  if (cfg[0].n === 0) {
    const defaults = {
      min_version: '1.0.0', maintenance: '0', notice: '欢迎来到 3D 联机游戏大厅！',
    };
    for (const [k, v] of Object.entries(defaults)) {
      await q('INSERT INTO game_config (k, v) VALUES (?,?)', [k, v]);
    }
    console.log('[seed] config created');
  }
  console.log('[seed] done');
  await pool.end();
}

main().catch((e) => { console.error('[seed] failed', e); process.exit(1); });

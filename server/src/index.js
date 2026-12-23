import http from 'node:http';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import express from 'express';
import { config } from './config.js';
import { makeApiRouter } from './routes.js';
import { Hub } from './ws.js';
import { pool } from './db.js';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const pubDir = path.join(__dirname, '..', 'public');

const app = express();
app.disable('x-powered-by');
app.set('trust proxy', true);
app.use(express.json({ limit: '64kb' }));

const hub = new Hub();

app.use('/game-api', makeApiRouter(hub));
app.use('/admin-api', makeApiRouter(hub)); // 管理接口路径在 /admin-api/admin/* 下，见 Nginx
app.use('/admin', express.static(pubDir, { index: 'index.html' }));
app.get('/', (req, res) => res.json({ ok: true, data: { name: 'aiyz-game-server', version: '1.0.0' } }));

app.use((err, req, res, next) => {
  if (err && err.type === 'entity.too.large') return res.status(413).json({ ok: false, error: 'too_large', message: '请求过大' });
  console.error('[express]', err);
  res.status(500).json({ ok: false, error: 'server_error', message: '服务器错误' });
});

const server = http.createServer(app);
hub.attach(server);

server.listen(config.port, '127.0.0.1', () => {
  console.log(`[game-server] listening on 127.0.0.1:${config.port}`);
});

// 心跳：清理失活连接
setInterval(() => {
  for (const ws of hub.clients.keys()) {
    if (ws.isAlive === false) { try { ws.terminate(); } catch { /* ignore */ } continue; }
    ws.isAlive = false;
    try { ws.ping(); } catch { /* ignore */ }
  }
}, 30000).unref();

process.on('SIGTERM', () => {
  server.close(() => { pool.end().finally(() => process.exit(0)); });
});

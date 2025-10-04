// Simple mock server for world API with CORS + WebSocket broadcasting
// 说明：
// - 这是一个用于本地开发/调试的轻量级 mock 服务，返回世界描述、远征、领奖等模拟数据
// - 支持 WebSocket 广播，用于前端监听实时事件（例如远征创建/完成）
// - 仅用于开发/测试，不建议在生产环境使用
const express = require('express');
const bodyParser = require('body-parser');
const fs = require('fs');
const path = require('path');
const cors = require('cors');
const http = require('http');
const WebSocket = require('ws');

const app = express();
app.use(cors());
app.use(bodyParser.json());

const DATA_PATH = path.join(__dirname, '..', 'data', 'world_example_descriptor.json');
const EXPED_PATH = path.join(__dirname, 'data_storage', 'expeditions.json');
const CLAIMS_PATH = path.join(__dirname, 'data_storage', 'claims.json');

// 安全读取 JSON 文件，读取失败时返回 fallback
function loadJsonSafe(p, fallback) {
  try {
    if (!fs.existsSync(p)) return fallback;
    const s = fs.readFileSync(p, 'utf8');
    return JSON.parse(s || '{}');
  } catch (e) {
    console.warn('loadJsonSafe', p, e);
    return fallback;
  }
}

let expeditions = loadJsonSafe(EXPED_PATH, {});
let claimsStore = loadJsonSafe(CLAIMS_PATH, { claimed: {} });

function persistExpeditions() {
  try { fs.writeFileSync(EXPED_PATH, JSON.stringify(expeditions, null, 2)); } catch(e){ console.warn('persistExpeditions', e); }
}

function persistClaims() {
  try { fs.writeFileSync(CLAIMS_PATH, JSON.stringify(claimsStore, null, 2)); } catch(e){ console.warn('persistClaims', e); }
}

// 返回全世界描述（用于前端加载地图/节点数据）
app.get('/worlds/:worldID/regions', (req, res) => {
  fs.readFile(DATA_PATH, 'utf8', (err, data) => {
    if (err) return res.status(500).json({ error: 'cannot read world data' });
    const json = JSON.parse(data);
    res.json(json);
  });
});

// 返回指定节点信息
app.get('/regions/:regionID/nodes/:nodeID', (req, res) => {
  fs.readFile(DATA_PATH, 'utf8', (err, data) => {
    if (err) return res.status(500).json({ error: 'cannot read world data' });
    const json = JSON.parse(data);
    const node = (json.nodes || []).find(n => n.nodeId === req.params.nodeID);
    if (node) return res.json(node);
    return res.status(404).json({ error: 'node not found' });
  });
});

// 创建远征（模拟）：校验输入、保存并广播事件
app.post('/expeditions', (req, res) => {
  const { nodeId, durationSeconds } = req.body || {};
  if (!nodeId || !durationSeconds) return res.status(400).json({ error: 'nodeId and durationSeconds required' });
  const id = `exp_${Date.now()}_${Math.floor(Math.random()*10000)}`;
  const now = Date.now();
  expeditions[id] = { id, nodeId, startedAt: now, endAt: now + durationSeconds*1000, status: 'ongoing' };
  persistExpeditions();
  // broadcast to ws clients
  broadcast({ type: 'expedition_created', data: expeditions[id] });
  res.status(201).json(expeditions[id]);
});

// 获取远征详情，若已过结束时间则自动标为 completed
app.get('/expeditions/:id', (req, res) => {
  const e = expeditions[req.params.id];
  if (!e) return res.status(404).json({ error: 'expedition not found' });
  // auto-complete if past endAt
  if (e.status === 'ongoing' && Date.now() >= e.endAt) {
    e.status = 'completed';
    e.result = { reward: { wood: 5 } };
    persistExpeditions();
    broadcast({ type: 'expedition_completed', data: e });
  }
  res.json(e);
});

// claim endpoints: check and set claimed
app.get('/claims/:id', (req, res) => {
  const id = req.params.id;
  const claimed = !!(claimsStore && claimsStore.claimed && claimsStore.claimed[id]);
  res.json({ id, claimed });
});

app.post('/claims/:id/claim', (req, res) => {
  const id = req.params.id;
  if (!claimsStore) claimsStore = { claimed: {} };
  if (claimsStore.claimed[id]) return res.status(200).json({ id, claimed: true });
  claimsStore.claimed[id] = true;
  persistClaims();
  res.json({ id, claimed: true });
});

const port = process.env.PORT || 4000;
const server = http.createServer(app);
const wss = new WebSocket.Server({ server });

function broadcast(msg) {
  const payload = JSON.stringify(msg);
  wss.clients.forEach(client => {
    if (client.readyState === WebSocket.OPEN) client.send(payload);
  });
}

// Periodically check for expired expeditions and auto-complete
setInterval(() => {
  const now = Date.now();
  for (const id of Object.keys(expeditions)) {
    const e = expeditions[id];
    // 修复：在 JS 中 if 条件必须用括号
    if (e.status === 'ongoing' && e.endAt <= now) {
      e.status = 'completed';
      e.result = { reward: { wood: 5 } };
      persistExpeditions();
      broadcast({ type: 'expedition_completed', data: e });
    }
  }
}, 2000);

server.listen(port, () => console.log(`Mock server listening on ${port}`));

// Graceful shutdown
process.on('SIGINT', () => {
  console.log('Shutting down mock server...');
  wss.close(() => process.exit(0));
});

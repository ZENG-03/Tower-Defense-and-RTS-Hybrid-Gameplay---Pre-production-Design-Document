// Simple generator to create a larger world_example_descriptor.json
// Usage: node scripts\gen_world.js --nodes 48 --regions 12 --seed 12345
const fs = require('fs');
const path = require('path');

function seededRandom(seed) {
  let s = seed % 2147483647;
  if (s <= 0) s += 2147483646;
  return function() {
    s = s * 16807 % 2147483647;
    return (s - 1) / 2147483646;
  };
}

// simple cli args parsing
const args = process.argv.slice(2);
const argMap = {};
for (let i = 0; i < args.length; i++) {
  const a = args[i];
  if (a.startsWith('--')) {
    const key = a.replace(/^--/, '');
    const next = args[i+1];
    if (next && !next.startsWith('--')) {
      argMap[key] = next;
      i++;
    } else {
      argMap[key] = true;
    }
  }
}

const outPath = path.join(__dirname, '..', 'data', 'world_example_descriptor.json');
const regionsCount = parseInt(argMap.nodes || argMap.regions ? argMap.regions : '12', 10) || 12; // fallback
const requestedRegions = parseInt(argMap.regions || '12', 10) || 12;
const totalNodes = parseInt(argMap.nodes || '36', 10) || 36;
const seed = parseInt(argMap.seed || '12345', 10) || 12345;

// predefined region names (will be trimmed or extended if requestedRegions differs)
const regionNames = [
  '北境平原','中心王都','雾影森林','赤焰山脉','西海荒滩','幽冥沼泽','落日草原','北岸港口','古遗迹群岛','高原灯塔','黑岩盆地','寒霜群岛','风暴海湾','晶羽峡谷'
];

const regions = [];
for (let i = 0; i < requestedRegions; i++) {
  regions.push({ id: `r${i+1}`, name: regionNames[i] || `Region_${i+1}`, minLevel: Math.max(1, 1 + Math.floor(i/2)), maxLevel: Math.max(2, Math.floor(3 + i/2)) });
}

const rnd = seededRandom(seed);

const nodeTypes = ['Resource','Outpost','Town','Base','Mine','Hidden','EnemyCamp','Harbor','Shipwreck','Ruin','BanditCamp','AncientSite'];
const resourcesPool = [
  { wood: 12 },
  { iron: 10 },
  { gold: 6 },
  { food: 15 },
  { crystal: 2 },
  { oil: 4 },
  { tradeGoods: 8 },
  { scrap: 10 },
  { ancientRelic: 1 },
  { herbs: 6 }
];

const nodes = [];
let nodeIndex = 1;

function pickResource() {
  const r = resourcesPool[Math.floor(rnd() * resourcesPool.length)];
  return r;
}

for (let i = 0; i < totalNodes; i++) {
  const nid = `n${nodeIndex++}`;
  const region = regions[Math.floor(rnd() * regions.length)];
  const type = nodeTypes[Math.floor(rnd() * nodeTypes.length)];
  const posX = Math.floor(2 + rnd() * 36);
  const posY = Math.floor(2 + rnd() * 26);
  const difficulty = Math.max(1, Math.floor(region.minLevel + rnd() * (region.maxLevel - region.minLevel + 1)));
  const ownerRoll = rnd();
  const owner = ownerRoll < 0.7 ? 'Neutral' : (ownerRoll < 0.9 ? 'Friendly' : 'Enemy');
  const garrison = type.match(/Outpost|EnemyCamp|BanditCamp|Base/) ? { unitTemplateId: `${type.toLowerCase()}_guard`, count: Math.floor(3 + rnd() * 20) } : null;
  const resourceYield = (type === 'Resource' || type === 'Mine' || type === 'Shipwreck' || type === 'Ruin') ? pickResource() : (type === 'Town' || type === 'Harbor' ? pickResource() : {});
  const respawnSeconds = type === 'Resource' ? 3600 + Math.floor(rnd() * 7200) : (type === 'Mine' ? 7200 + Math.floor(rnd() * 14400) : 0);

  nodes.push({
    nodeId: nid,
    nodeType: type,
    position: { x: posX, y: posY },
    regionId: region.id,
    difficulty,
    owner,
    garrison,
    resourceYield,
    respawnSeconds,
    connectedNodes: [],
    eventTriggers: []
  });
}

// create simple connections - link nearby nodes
for (let i = 0; i < nodes.length; i++) {
  const a = nodes[i];
  for (let j = i+1; j < nodes.length; j++) {
    const b = nodes[j];
    const dx = a.position.x - b.position.x;
    const dy = a.position.y - b.position.y;
    const dist = Math.sqrt(dx*dx + dy*dy);
    if (dist < 6 && a.regionId === b.regionId) {
      a.connectedNodes.push(b.nodeId);
      b.connectedNodes.push(a.nodeId);
    }
    // small chance cross-region link
    if (dist < 4 && rnd() < 0.02) {
      a.connectedNodes.push(b.nodeId);
      b.connectedNodes.push(a.nodeId);
    }
  }
}

// assign some eventTriggers randomly
const eventPool = ['banditRaid','patrol','marketDay','ghostSail','ancientEcho','mysticRift','raid','tremor','guardianAwaken','arrival','beacon','worldBoss','ambush'];
for (let n of nodes) {
  if (rnd() < 0.25) {
    n.eventTriggers.push(eventPool[Math.floor(rnd() * eventPool.length)]);
  }
}

// assemble region node lists
const regionMap = {};
for (let r of regions) regionMap[r.id] = [];
for (let n of nodes) {
  if (!regionMap[n.regionId]) regionMap[n.regionId] = [];
  regionMap[n.regionId].push(n.nodeId);
}

const outRegions = regions.map(r => ({ regionId: r.id, name: r.name, levelRange: [r.minLevel, r.maxLevel], nodes: regionMap[r.id] || [] }));

const descriptor = {
  worldSize: regions.length,
  regions: outRegions,
  nodes: nodes,
  parameters: {
    expeditionCooldownHours: 6,
    maxConcurrentExpeditions: 5,
    fogOfWar: true,
    nodeDiscoveryRadius: 2
  }
};

fs.writeFileSync(outPath, JSON.stringify(descriptor, null, 2), 'utf8');
console.log('Generated world descriptor at', outPath, 'nodes=', totalNodes, 'regions=', requestedRegions, 'seed=', seed);

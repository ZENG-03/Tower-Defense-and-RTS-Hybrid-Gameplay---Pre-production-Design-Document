import AsyncStorage from '@react-native-async-storage/async-storage';
import playerResources from './playerResources';
import localDescriptor from '../data/world_example_descriptor.json';
import configService from './configService';

export interface Expedition {
  id: string;
  nodeId: string;
  startedAt: number; // unix ms
  endAt: number; // unix ms
  status: 'ongoing' | 'completed' | 'cancelled';
  result?: any;
}

const EXPEDITIONS_KEY = '@blue_domain_expeditions_v1';

async function loadAll(): Promise<Expedition[]> {
  try {
    const raw = await AsyncStorage.getItem(EXPEDITIONS_KEY);
    if (!raw) return [];
    return JSON.parse(raw) as Expedition[];
  } catch (e) {
    console.warn('expeditions.loadAll error', e);
    return [];
  }
}

async function saveAll(items: Expedition[]) {
  try {
    await AsyncStorage.setItem(EXPEDITIONS_KEY, JSON.stringify(items));
  } catch (e) {
    console.warn('expeditions.saveAll error', e);
  }
}

function getMaxConcurrent(): number {
  try {
    const p = (localDescriptor as any).parameters;
    if (p && typeof p.maxConcurrentExpeditions === 'number') return p.maxConcurrentExpeditions;
  } catch (e) {
    // ignore
  }
  return 3; // default
}

export async function createExpedition(nodeId: string, durationSeconds: number, useRemote?: boolean): Promise<Expedition> {
  // concurrency guard: check local ongoing count
  const allBefore = await loadAll();
  const ongoingCount = allBefore.filter(e => e.status === 'ongoing').length;
  const maxConcurrent = getMaxConcurrent();
  if (ongoingCount >= maxConcurrent) {
    throw new Error(`max concurrent expeditions reached (${maxConcurrent})`);
  }

  // determine config
  let cfg;
  if (typeof useRemote === 'boolean') cfg = { useRemote };
  else cfg = await configService.loadConfig();

  if (cfg.useRemote) {
    // call remote mock server to create expedition
    const base = cfg.mockServerBaseUrl || 'http://localhost:4000';
    try {
      const res = await fetch(`${base}/expeditions`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ nodeId, durationSeconds })
      });
      if (!res.ok) throw new Error('remote create failed');
      const remoteExp = await res.json();
      // persist locally as well
      const all = await loadAll();
      all.push(remoteExp as Expedition);
      await saveAll(all);
      return remoteExp as Expedition;
    } catch (e) {
      console.warn('createExpedition remote failed, falling back to local', e);
      // fallback to local
    }
  }

  // local creation
  const now = Date.now();
  const expedition: Expedition = {
    id: `exp_${now}_${Math.floor(Math.random() * 10000)}`,
    nodeId,
    startedAt: now,
    endAt: now + durationSeconds * 1000,
    status: 'ongoing',
  };
  const all = await loadAll();
  all.push(expedition);
  await saveAll(all);
  return expedition;
}

export async function getExpedition(id: string): Promise<Expedition | null> {
  const all = await loadAll();
  return all.find(e => e.id === id) || null;
}

export async function getAllExpeditions(): Promise<Expedition[]> {
  return await loadAll();
}

async function creditRewardForExpedition(exp: Expedition, explicitResult?: any) {
  try {
    // If explicitResult contains reward, use it. Otherwise lookup node in localDescriptor
    let reward: Record<string, number> | undefined = explicitResult?.reward;
    if (!reward) {
      const nodes = (localDescriptor as any).nodes || [];
      const node = nodes.find((n: any) => n.nodeId === exp.nodeId);
      if (node) {
        reward = {};
        const baseYield = node.resourceYield || {};
        // scale reward by a small multiplier to make expeditions worthwhile; if duration long, scale up
        const durationSeconds = Math.max(1, Math.floor((exp.endAt - exp.startedAt) / 1000));
        const timeFactor = Math.min(4, Math.max(1, durationSeconds / 30));
        for (const k of Object.keys(baseYield)) {
          reward[k] = Math.max(0, Math.round((Number(baseYield[k]) || 0) * (1 + timeFactor * 0.5)));
        }
      }
    }
    if (reward && Object.keys(reward).length > 0) {
      // convert to numbers and call addResources
      const numeric: Record<string, number> = {};
      for (const k of Object.keys(reward)) {
        numeric[k] = Number(reward[k]) || 0;
      }
      await playerResources.addResources(numeric);
      return numeric;
    }
  } catch (e) {
    console.warn('creditRewardForExpedition error', e);
  }
  return null;
}

export async function completeExpedition(id: string, result: any) {
  const all = await loadAll();
  const idx = all.findIndex(e => e.id === id);
  if (idx === -1) return null;
  const current = all[idx];
  if (current.status === 'completed') {
    // already completed - avoid double credit
    return current;
  }
  all[idx].status = 'completed';
  all[idx].result = result;
  await saveAll(all);
  // credit rewards
  try {
    await creditRewardForExpedition(all[idx], result);
  } catch (e) {
    console.warn('failed to credit reward', e);
  }
  return all[idx];
}

export async function cleanupExpired() {
  const now = Date.now();
  const all = await loadAll();
  let changed = false;
  for (const e of all) {
    if (e.status === 'ongoing' && e.endAt <= now) {
      e.status = 'completed';
      e.result = { note: 'auto-completed by cleanup' };
      // credit reward
      try {
        await creditRewardForExpedition(e, e.result);
      } catch (err) {
        console.warn('cleanup credit failed', err);
      }
      changed = true;
    }
  }
  if (changed) await saveAll(all);
}

export function getMaxConcurrentExpeditions(): number {
  return getMaxConcurrent();
}

export default {
  createExpedition,
  getExpedition,
  getAllExpeditions,
  completeExpedition,
  cleanupExpired,
  getMaxConcurrentExpeditions,
};

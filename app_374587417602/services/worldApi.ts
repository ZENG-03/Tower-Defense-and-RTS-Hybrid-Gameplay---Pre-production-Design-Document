import localDescriptor from '../data/world_example_descriptor.json';
import configService from './configService';

async function resolveConfig(useRemote?: boolean) {
  if (typeof useRemote === 'boolean') return { useRemote };
  try {
    const cfg = await configService.loadConfig();
    return { useRemote: !!cfg.useRemote, baseUrl: cfg.mockServerBaseUrl };
  } catch (e) {
    return { useRemote: false, baseUrl: 'http://localhost:4000' };
  }
}

export async function loadWorld(worldId: string = 'demo', useRemote?: boolean) {
  const cfg = await resolveConfig(useRemote);
  if (!cfg.useRemote) return localDescriptor as any;

  const base = cfg.baseUrl || 'http://localhost:4000';
  try {
    const res = await fetch(`${base}/worlds/${encodeURIComponent(worldId)}/regions`);
    if (!res.ok) throw new Error('fetch failed');
    const json = await res.json();
    return json;
  } catch (e) {
    console.warn('worldApi.loadWorld remote fetch failed, falling back to local', e);
    return localDescriptor as any;
  }
}

export async function getNode(regionId: string, nodeId: string, useRemote?: boolean) {
  const cfg = await resolveConfig(useRemote);
  if (!cfg.useRemote) {
    const nodes = (localDescriptor as any).nodes || [];
    return nodes.find((n: any) => n.nodeId === nodeId) || null;
  }

  const base = cfg.baseUrl || 'http://localhost:4000';
  try {
    const res = await fetch(`${base}/regions/${encodeURIComponent(regionId)}/nodes/${encodeURIComponent(nodeId)}`);
    if (!res.ok) return null;
    return await res.json();
  } catch (e) {
    console.warn('worldApi.getNode fetch failed', e);
    return null;
  }
}

export default { loadWorld, getNode };

import AsyncStorage from '@react-native-async-storage/async-storage';

const RES_KEY = '@blue_domain_player_resources_v1';

export type Resources = Record<string, number>;

let _subscribers: Array<(res: Resources) => void> = [];

export async function loadResources(): Promise<Resources> {
  try {
    const raw = await AsyncStorage.getItem(RES_KEY);
    if (!raw) return { metal: 0, energy: 0, wood: 0, crystal: 0 };
    return JSON.parse(raw) as Resources;
  } catch (e) {
    console.warn('playerResources.loadResources error', e);
    return { metal: 0, energy: 0, wood: 0, crystal: 0 };
  }
}

export async function saveResources(res: Resources) {
  try {
    await AsyncStorage.setItem(RES_KEY, JSON.stringify(res));
    // notify subscribers
    _subscribers.forEach(s => {
      try { s(res); } catch (e) { console.warn('playerResources subscriber error', e); }
    });
  } catch (e) {
    console.warn('playerResources.saveResources error', e);
  }
}

export async function addResources(delta: Resources) {
  const cur = await loadResources();
  const updated: Resources = { ...cur };
  for (const k of Object.keys(delta)) {
    const key = k as string;
    updated[key] = (updated[key] || 0) + (delta[key] || 0);
  }
  await saveResources(updated);
  return updated;
}

export function subscribe(fn: (res: Resources) => void) {
  _subscribers.push(fn);
  return () => {
    _subscribers = _subscribers.filter(s => s !== fn);
  };
}

export default { loadResources, saveResources, addResources, subscribe };

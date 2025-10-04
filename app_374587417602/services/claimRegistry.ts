import AsyncStorage from '@react-native-async-storage/async-storage';

const CLAIM_KEY = '@blue_domain_claim_registry_v1';

export async function loadClaims(): Promise<Record<string, boolean>> {
  try {
    const raw = await AsyncStorage.getItem(CLAIM_KEY);
    if (!raw) return {};
    return JSON.parse(raw) as Record<string, boolean>;
  } catch (e) {
    console.warn('claimRegistry.loadClaims error', e);
    return {};
  }
}

export async function hasClaimed(id: string): Promise<boolean> {
  const all = await loadClaims();
  return !!all[id];
}

export async function setClaimed(id: string) {
  try {
    const all = await loadClaims();
    all[id] = true;
    await AsyncStorage.setItem(CLAIM_KEY, JSON.stringify(all));
  } catch (e) {
    console.warn('claimRegistry.setClaimed error', e);
  }
}

export default { loadClaims, hasClaimed, setClaimed };


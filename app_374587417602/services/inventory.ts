import AsyncStorage from '@react-native-async-storage/async-storage';

const INV_KEY = '@blue_domain_inventory_v1';

export interface InventoryItemRecord {
  id: string;
  quantity: number;
}

let _subscribers: Array<() => void> = [];

export async function loadInventory(): Promise<InventoryItemRecord[]> {
  try {
    const raw = await AsyncStorage.getItem(INV_KEY);
    if (!raw) return [];
    return JSON.parse(raw) as InventoryItemRecord[];
  } catch (e) {
    console.warn('inventory.loadInventory error', e);
    return [];
  }
}

export async function saveInventory(items: InventoryItemRecord[]) {
  try {
    await AsyncStorage.setItem(INV_KEY, JSON.stringify(items));
    _subscribers.forEach(s => { try { s(); } catch (e) { console.warn('inventory subscriber error', e); } });
  } catch (e) {
    console.warn('inventory.saveInventory error', e);
  }
}

export async function addItems(itemsToAdd: InventoryItemRecord[]) {
  const cur = await loadInventory();
  const map: Record<string, number> = {};
  cur.forEach(i => { map[i.id] = (map[i.id] || 0) + i.quantity; });
  itemsToAdd.forEach(i => { map[i.id] = (map[i.id] || 0) + i.quantity; });
  const merged = Object.keys(map).map(k => ({ id: k, quantity: map[k] }));
  await saveInventory(merged);
  return merged;
}

export async function removeItem(itemId: string, qty: number = 1) {
  const cur = await loadInventory();
  const updated = cur.map(i => ({ ...i }));
  const idx = updated.findIndex(i => i.id === itemId);
  if (idx === -1) return updated;
  updated[idx].quantity -= qty;
  if (updated[idx].quantity <= 0) updated.splice(idx, 1);
  await saveInventory(updated);
  return updated;
}

export function subscribe(fn: () => void) {
  _subscribers.push(fn);
  return () => { _subscribers = _subscribers.filter(s => s !== fn); };
}

export default { loadInventory, saveInventory, addItems, removeItem, subscribe };


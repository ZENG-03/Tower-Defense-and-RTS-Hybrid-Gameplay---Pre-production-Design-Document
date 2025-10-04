

export type CategoryType = 'all' | 'resources' | 'items' | 'equipment' | 'blueprints';

export type RarityType = 'common' | 'rare' | 'epic' | 'legendary';

export interface ItemStats {
  [key: string]: number;
}

export interface InventoryItem {
  id: string;
  name: string;
  category: Exclude<CategoryType, 'all'>;
  rarity: RarityType;
  icon: string;
  iconColor: string;
  quantity: number;
  description: string;
  type: string;
  weight: string;
  price: number;
  priceResource: string;
  stats?: ItemStats;
  equipped?: boolean;
}

export interface CategoryTab {
  key: CategoryType;
  label: string;
}


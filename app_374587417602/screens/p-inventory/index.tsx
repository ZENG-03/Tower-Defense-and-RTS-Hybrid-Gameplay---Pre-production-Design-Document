import React, { useState, useCallback, useEffect } from 'react';
import { View, Text, TouchableOpacity, FlatList, Alert, Dimensions, } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useRouter } from 'expo-router';
import { FontAwesome6 } from '@expo/vector-icons';
import { LinearGradient } from 'expo-linear-gradient';
import styles from './styles';
import { InventoryItem, CategoryType } from './types';
import inventoryService from '../../services/inventory';
import itemsCatalog from '../../data/items_catalog.json';

const InventoryScreen = () => {
  const router = useRouter();
  
  const [itemsData, setItemsData] = useState<InventoryItem[]>([]);
  // const [itemsData, setItemsData] = useState<InventoryItem[]>([
  //   // 资源类
  //   {
  //     id: 'energy-crystal',
  //     name: '能量水晶',
  //     category: 'resources',
  //     rarity: 'rare',
  //     icon: 'gem',
  //     iconColor: '#F59E0B',
  //     quantity: 5,
  //     description: '蕴含强大能量的神秘水晶，可用于加速建筑建造和科技研发。是基地发展的重要战略资源。',
  //     type: '特殊资源',
  //     weight: '0.1kg',
  //     price: 100,
  //     priceResource: '金属'
  //   },
  //   {
  //     id: 'alloy-ingot',
  //     name: '合金锭',
  //     category: 'resources',
  //     rarity: 'common',
  //     icon: 'cog',
  //     iconColor: '#06B6D4',
  //     quantity: 25,
  //     description: '高强度合金材料，用于高级建筑和装备制造。',
  //     type: '金属资源',
  //     weight: '1.0kg',
  //     price: 20,
  //     priceResource: '金属'
  //   },
  //   {
  //     id: 'bio-fuel',
  //     name: '生物燃料',
  //     category: 'resources',
  //     rarity: 'common',
  //     icon: 'leaf',
  //     iconColor: '#10B981',
  //     quantity: 15,
  //     description: '环保型燃料，为基地提供可持续能源。',
  //     type: '能源资源',
  //     weight: '0.5kg',
  //     price: 15,
  //     priceResource: '能源'
  //   },

  //   // 道具类
  //   {
  //     id: 'repair-kit',
  //     name: '维修工具箱',
  //     category: 'items',
  //     rarity: 'common',
  //     icon: 'tools',
  //     iconColor: '#CBD5E1',
  //     quantity: 3,
  //     description: '包含各种维修工具和备用零件，可快速修复受损建筑。',
  //     type: '消耗道具',
  //     weight: '2.0kg',
  //     price: 50,
  //     priceResource: '金属'
  //   },
  //   {
  //     id: 'scanner',
  //     name: '资源扫描仪',
  //     category: 'items',
  //     rarity: 'rare',
  //     icon: 'search',
  //     iconColor: '#3B82F6',
  //     quantity: 1,
  //     description: '先进的资源探测设备，可发现隐藏的资源点和兴趣点。',
  //     type: '功能道具',
  //     weight: '0.8kg',
  //     price: 200,
  //     priceResource: '金属'
  //   },
  //   {
  //     id: 'medkit',
  //     name: '医疗包',
  //     category: 'items',
  //     rarity: 'common',
  //     icon: 'heart',
  //     iconColor: '#EF4444',
  //     quantity: 8,
  //     description: '紧急医疗用品，可恢复部队生命值。',
  //     type: '消耗道具',
  //     weight: '0.3kg',
  //     price: 30,
  //     priceResource: '能源'
  //   },

  //   // 装备类
  //   {
  //     id: 'combat-armor',
  //     name: '战斗装甲',
  //     category: 'equipment',
  //     rarity: 'epic',
  //     icon: 'shield-halved',
  //     iconColor: '#8B5CF6',
  //     quantity: 1,
  //     description: '高科技战斗装甲，大幅提升士兵的防御力和生存能力。',
  //     type: '防御装备',
  //     weight: '15.0kg',
  //     price: 500,
  //     priceResource: '金属',
  //     stats: { defense: 50, health: 20 }
  //   },
  //   {
  //     id: 'laser-rifle',
  //     name: '激光步枪',
  //     category: 'equipment',
  //     rarity: 'rare',
  //     icon: 'crosshairs',
  //     iconColor: '#06B6D4',
  //     quantity: 1,
  //     description: '能量武器，具有极高的精准度和穿透力。',
  //     type: '攻击装备',
  //     weight: '4.5kg',
  //     price: 350,
  //     priceResource: '金属',
  //     stats: { attack: 40, accuracy: 15 }
  //   },
  //   {
  //     id: 'command-helmet',
  //     name: '指挥头盔',
  //     category: 'equipment',
  //     rarity: 'legendary',
  //     icon: 'crown',
  //     iconColor: '#F59E0B',
  //     quantity: 1,
  //     description: '指挥官专用战术头盔，集成了先进的通讯和战术分析系统。',
  //     type: '战术装备',
  //     weight: '3.2kg',
  //     price: 1000,
  //     priceResource: '金属',
  //     stats: { command: 100, vision: 50 }
  //   },

  //   // 蓝图类
  //   {
  //     id: 'aircraft-blueprint',
  //     name: '飞行器蓝图',
  //     category: 'blueprints',
  //     rarity: 'epic',
  //     icon: 'drafting-compass',
  //     iconColor: '#3B82F6',
  //     quantity: 1,
  //     description: '先进飞行器的制造图纸，解锁新的空中作战单位。',
  //     type: '建筑蓝图',
  //     weight: '0.2kg',
  //     price: 800,
  //     priceResource: '金属'
  //   },
  //   {
  //     id: 'shield-blueprint',
  //     name: '护盾发生器蓝图',
  //     category: 'blueprints',
  //     rarity: 'legendary',
  //     icon: 'drafting-compass',
  //     iconColor: '#8B5CF6',
  //     quantity: 1,
  //     description: '能量护盾技术的核心图纸，为基地提供强大的防护能力。',
  //     type: '防御蓝图',
  //     weight: '0.2kg',
  //     price: 1500,
  //     priceResource: '金属'
  //   },
  //   {
  //     id: 'nuclear-blueprint',
  //     name: '核能发电站蓝图',
  //     category: 'blueprints',
  //     rarity: 'rare',
  //     icon: 'drafting-compass',
  //     iconColor: '#06B6D4',
  //     quantity: 1,
  //     description: '高效能源生产设施的建造图纸，大幅提升能源产量。',
  //     type: '资源蓝图',
  //     weight: '0.2kg',
  //     price: 600,
  //     priceResource: '金属'
  //   }
  // ]);

  const [currentCategory, setCurrentCategory] = useState<CategoryType>('all');
  const [selectedItem, setSelectedItem] = useState<InventoryItem | null>(null);
  const [isDetailPanelVisible, setIsDetailPanelVisible] = useState(false);

  const categoryTabs = [
    { key: 'all', label: '全部' },
    { key: 'resources', label: '资源' },
    { key: 'items', label: '道具' },
    { key: 'equipment', label: '装备' },
    { key: 'blueprints', label: '蓝图' },
  ];

  const handleBackPress = useCallback(() => {
    if (router.canGoBack()) {
      router.back();
    }
  }, [router]);

  const handleCategoryPress = useCallback((category: CategoryType) => {
    setCurrentCategory(category);
    setIsDetailPanelVisible(false);
    setSelectedItem(null);
  }, []);

  const handleSortPress = useCallback(() => {
    console.log('排序功能');
    // 这里可以实现排序逻辑
  }, []);

  const handleExpandPress = useCallback(() => {
    console.log('扩展背包容量');
    // 这里可以实现扩展背包容量的逻辑
  }, []);

  const handleItemPress = useCallback((item: InventoryItem) => {
    setSelectedItem(item);
    setIsDetailPanelVisible(true);
  }, []);

  const handleUseItem = useCallback(() => {
    if (!selectedItem) return;

    console.log('使用物品:', selectedItem.name);
    
    // 模拟使用效果
    let useEffect = '';
    if (selectedItem.id === 'repair-kit') {
      useEffect = '维修工具箱使用成功！所有建筑生命值恢复20%';
    } else if (selectedItem.id === 'scanner') {
      useEffect = '资源扫描仪使用成功！发现了新的资源点';
    } else if (selectedItem.id === 'medkit') {
      useEffect = '医疗包使用成功！部队生命值恢复50%';
    } else if (selectedItem.id === 'energy-crystal') {
      useEffect = '能量水晶使用成功！获得1小时加速时间';
    }

    if (useEffect) {
      Alert.alert('使用成功', useEffect);
    }

    // persist removal via inventory service
    (async () => {
      await inventoryService.removeItem(selectedItem.id, 1);
    })();
  }, [selectedItem]);

  const handleSellItem = useCallback(() => {
    if (!selectedItem) return;

    console.log('出售物品:', selectedItem.name);
    
    Alert.alert(
      '确认出售',
      `确定要出售 ${selectedItem.name} x1 吗？将获得 ${selectedItem.price} ${selectedItem.priceResource}`,
      [
        { text: '取消', style: 'cancel' },
        {
          text: '确定',
          onPress: () => {
            Alert.alert('出售成功', `获得 ${selectedItem.price} ${selectedItem.priceResource}`);
            
            // persist removal via inventory service
            (async () => {
              await inventoryService.removeItem(selectedItem.id, 1);
            })();
          }
        }
      ]
    );
  }, [selectedItem]);

  const handleEquipItem = useCallback(() => {
    if (!selectedItem) return;

    console.log('装备物品:', selectedItem.name);
    
    // 模拟装备效果
    let effectText = '';
    if (selectedItem.stats) {
      const parts: string[] = [];
      const stats = selectedItem.stats as Record<string, any>;
      for (const k of Object.keys(stats)) {
        parts.push(`${k} +${stats[k]}`);
      }
      effectText = parts.join('，');
    }
    
    Alert.alert(`装备 ${selectedItem.name} 成功！${effectText}`);
    
    // 标记为已装备（这里可以添加装备状态管理）
    setItemsData(prevItems => 
      prevItems.map(item => 
        item.id === selectedItem.id 
          ? { ...item, equipped: true }
          : item
      )
    );
  }, [selectedItem]);

  const getFilteredItems = useCallback(() => {
    if (currentCategory === 'all') {
      return itemsData;
    }
    return itemsData.filter(item => item.category === currentCategory);
  }, [itemsData, currentCategory]);

  const getUsedSlots = useCallback(() => {
    return itemsData.reduce((total, item) => total + item.quantity, 0);
  }, [itemsData]);

  const getRarityText = useCallback((rarity: string) => {
    const rarityMap: { [key: string]: string } = {
      'common': '普通',
      'rare': '稀有',
      'epic': '史诗',
      'legendary': '传说'
    };
    return rarityMap[rarity] || rarity;
  }, []);

  const getRarityColor = useCallback((rarity: string) => {
    const colorMap: { [key: string]: string } = {
      'common': '#9CA3AF',
      'rare': '#3B82F6',
      'epic': '#8B5CF6',
      'legendary': '#F59E0B'
    };
    return colorMap[rarity] || '#9CA3AF';
  }, []);

  const renderCategoryTab = useCallback(({ item }: { item: typeof categoryTabs[0] }) => {
    const isActive = currentCategory === item.key;
    return (
      <TouchableOpacity
        style={[styles.categoryTab, isActive ? styles.categoryTabActive : styles.categoryTabInactive]}
        onPress={() => handleCategoryPress(item.key as CategoryType)}
      >
        <Text style={[styles.categoryTabText, isActive ? styles.categoryTabTextActive : styles.categoryTabTextInactive]}>
          {item.label}
        </Text>
      </TouchableOpacity>
    );
  }, [currentCategory, handleCategoryPress]);

  const renderItem = useCallback(({ item }: { item: InventoryItem }) => {
    return (
      <TouchableOpacity
        style={[styles.itemCard, { borderColor: getRarityColor(item.rarity) }]}
        onPress={() => handleItemPress(item)}
      >
        <View style={styles.itemCardContent}>
          <View style={[styles.itemIcon, { backgroundColor: `${item.iconColor}20` }]}>
            <FontAwesome6 name={item.icon as any} size={20} color={item.iconColor} />
          </View>
          <Text style={styles.itemName} numberOfLines={1}>
            {item.name}
          </Text>
          <View style={styles.quantityBadge}>
            <Text style={styles.quantityText}>{item.quantity}</Text>
          </View>
        </View>
      </TouchableOpacity>
    );
  }, [handleItemPress, getRarityColor]);

  const renderEmptyState = useCallback(() => (
    <View style={styles.emptyState}>
      <FontAwesome6 name="suitcase" size={60} color="#CBD5E1" style={styles.emptyStateIcon} />
      <Text style={styles.emptyStateTitle}>暂无物品</Text>
      <Text style={styles.emptyStateSubtitle}>切换分类或继续探索获取更多物品</Text>
    </View>
  ), []);

  const renderDetailPanel = useCallback(() => {
    if (!selectedItem || !isDetailPanelVisible) return null;

    return (
      <View style={styles.detailPanel}>
        <View style={styles.detailHeader}>
          <View style={[styles.itemIconLarge, { backgroundColor: `${selectedItem.iconColor}20` }]}>
            <FontAwesome6 name={selectedItem.icon as any} size={30} color={selectedItem.iconColor} />
          </View>
          <Text style={styles.itemNameLarge}>{selectedItem.name}</Text>
          <Text style={[styles.itemRarity, { color: getRarityColor(selectedItem.rarity) }]}>
            {getRarityText(selectedItem.rarity)}
          </Text>
          <Text style={styles.itemQuantity}>数量: {selectedItem.quantity}</Text>
        </View>
        
        <View style={styles.itemDescription}>
          <Text style={styles.descriptionText}>{selectedItem.description}</Text>
        </View>
        
        <View style={styles.itemAttributes}>
          <View style={styles.attributeRow}>
            <Text style={styles.attributeLabel}>类型</Text>
            <Text style={styles.attributeValue}>{selectedItem.type}</Text>
          </View>
          <View style={styles.attributeRow}>
            <Text style={styles.attributeLabel}>重量</Text>
            <Text style={styles.attributeValue}>{selectedItem.weight}</Text>
          </View>
          <View style={styles.attributeRow}>
            <Text style={styles.attributeLabel}>出售价格</Text>
            <Text style={styles.attributePrice}>{selectedItem.price} {selectedItem.priceResource}</Text>
          </View>
        </View>
        
        <View style={styles.actionButtons}>
          <TouchableOpacity style={styles.useButton} onPress={handleUseItem}>
            <FontAwesome6 name="wand-magic-sparkles" size={16} color="#FFFFFF" style={styles.buttonIcon} />
            <Text style={styles.buttonText}>使用</Text>
          </TouchableOpacity>
          <TouchableOpacity style={styles.sellButton} onPress={handleSellItem}>
            <FontAwesome6 name="coins" size={16} color="#FFFFFF" style={styles.buttonIcon} />
            <Text style={styles.buttonText}>出售</Text>
          </TouchableOpacity>
          {selectedItem.category === 'equipment' && (
            <TouchableOpacity style={styles.equipButton} onPress={handleEquipItem}>
              <FontAwesome6 name="sword" size={16} color="#FFFFFF" style={styles.buttonIcon} />
              <Text style={styles.buttonText}>装备</Text>
            </TouchableOpacity>
          )}
        </View>
      </View>
    );
  }, [selectedItem, isDetailPanelVisible, getRarityText, getRarityColor, handleUseItem, handleSellItem, handleEquipItem]);

  const filteredItems = getFilteredItems();
  const usedSlots = getUsedSlots();
  const totalSlots = 100;

  return (
    <SafeAreaView style={styles.container}>
      <LinearGradient
        colors={['#1E40AF', '#3B82F6', '#8B5CF6']}
        style={styles.backgroundGradient}
        start={{ x: 0, y: 0 }}
        end={{ x: 1, y: 1 }}
      >
        {/* 顶部导航栏 */}
        <View style={styles.header}>
          <LinearGradient
            colors={['rgba(59, 130, 246, 0.1)', 'rgba(139, 92, 246, 0.1)']}
            style={styles.headerGradient}
            start={{ x: 0, y: 0 }}
            end={{ x: 1, y: 1 }}
          >
            <View style={styles.headerContent}>
              <View style={styles.headerLeft}>
                <TouchableOpacity style={styles.backButton} onPress={handleBackPress}>
                  <FontAwesome6 name="arrow-left" size={18} color="#F8FAFC" />
                </TouchableOpacity>
                <View style={styles.titleSection}>
                  <Text style={styles.pageTitle}>背包</Text>
                  <Text style={styles.inventoryCapacity}>
                    {usedSlots}/{totalSlots} 格
                  </Text>
                </View>
              </View>
              <View style={styles.headerRight}>
                <TouchableOpacity style={styles.sortButton} onPress={handleSortPress}>
                  <FontAwesome6 name="sort" size={18} color="#F8FAFC" />
                </TouchableOpacity>
                <TouchableOpacity style={styles.expandButton} onPress={handleExpandPress}>
                  <FontAwesome6 name="plus" size={18} color="#FFFFFF" />
                </TouchableOpacity>
              </View>
            </View>
          </LinearGradient>
        </View>

        {/* 物品分类标签 */}
        <View style={styles.categoryTabsContainer}>
          <View style={styles.categoryTabsBackground}>
            <FlatList
              data={categoryTabs}
              renderItem={renderCategoryTab}
              keyExtractor={(item) => item.key}
              horizontal
              showsHorizontalScrollIndicator={false}
              contentContainerStyle={styles.categoryTabsContent}
            />
          </View>
        </View>

        {/* 主内容区 */}
        <View style={styles.mainContent}>
          {/* 物品列表区 */}
          <View style={styles.itemsSection}>
            {filteredItems.length === 0 ? (
              renderEmptyState()
            ) : (
              <FlatList
                data={filteredItems}
                renderItem={renderItem}
                keyExtractor={(item) => item.id}
                numColumns={3}
                contentContainerStyle={styles.itemsGrid}
                showsVerticalScrollIndicator={false}
              />
            )}
          </View>
          
          {/* 物品详情面板 */}
          {renderDetailPanel()}
        </View>
      </LinearGradient>
    </SafeAreaView>
  );
};

export default InventoryScreen;

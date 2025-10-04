

import React, { useState, useCallback } from 'react';
import { View, Text, TouchableOpacity, ScrollView, FlatList, Alert, } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useRouter } from 'expo-router';
import { FontAwesome5, FontAwesome6 } from '@expo/vector-icons';
import { LinearGradient } from 'expo-linear-gradient';
import styles from './styles';

interface BuildingData {
  id: string;
  name: string;
  type: string;
  level: number;
  status: 'normal' | 'can-upgrade' | 'under-construction' | 'can-build';
  description: string;
  icon: string;
  color: string;
  attributes: Array<{
    label: string;
    value: string;
  }>;
  upgradeCost?: Array<{
    resource: string;
    required: number;
    current: number;
    icon: string;
  }>;
  upgradeEffects?: string[];
  upgradeTime?: string;
  remainingTime?: string;
  canAffordUpgrade?: boolean;
}

interface GridCell {
  id: string;
  buildingId?: string;
  position: { row: number; col: number };
}

type BuildingTabType = 'resource' | 'military' | 'defense' | 'function';

const BaseBuildScreen: React.FC = () => {
  const router = useRouter();
  
  const [selectedTab, setSelectedTab] = useState<BuildingTabType>('resource');
  const [selectedBuildingId, setSelectedBuildingId] = useState<string>('command-center');
  const [isLayoutMode, setIsLayoutMode] = useState<boolean>(false);
  const [isMovingBuilding, setIsMovingBuilding] = useState<string | null>(null);

  const buildingDatabase: Record<string, BuildingData> = {
    'command-center': {
      id: 'command-center',
      name: '指挥中心',
      type: 'function',
      level: 8,
      status: 'can-upgrade',
      description: '基地的核心建筑，控制所有其他建筑的建造和升级',
      icon: 'fort-awesome',
      color: '#10B981',
      attributes: [
        { label: '建造位', value: '9/9' },
        { label: '电力消耗', value: '150/h' },
        { label: '维护费用', value: '50金属/h' }
      ],
      upgradeCost: [
        { resource: '金属', required: 5000, current: 12500, icon: 'mountain' },
        { resource: '能源', required: 3500, current: 8200, icon: 'bolt' },
        { resource: '木材', required: 2000, current: 15800, icon: 'tree' }
      ],
      upgradeEffects: [
        '解锁新的建造位 +1',
        '提升所有建筑建造速度 10%'
      ],
      upgradeTime: '4小时30分',
      canAffordUpgrade: true
    },
    'metal-mine': {
      id: 'metal-mine',
      name: '金属矿场',
      type: 'resource',
      level: 6,
      status: 'can-upgrade',
      description: '自动生产金属资源，是基地建设的重要资源来源',
      icon: 'mountain',
      color: '#06B6D4',
      attributes: [
        { label: '产量', value: '+240/h' },
        { label: '电力消耗', value: '30/h' },
        { label: '维护费用', value: '10金属/h' }
      ],
      upgradeCost: [
        { resource: '金属', required: 2000, current: 12500, icon: 'mountain' },
        { resource: '能源', required: 1500, current: 8200, icon: 'bolt' },
        { resource: '木材', required: 1000, current: 15800, icon: 'tree' }
      ],
      upgradeEffects: [
        '产量提升至 +300/h',
        '减少电力消耗 10%'
      ],
      upgradeTime: '2小时',
      canAffordUpgrade: true
    },
    'energy-plant': {
      id: 'energy-plant',
      name: '能源站',
      type: 'resource',
      level: 5,
      status: 'can-upgrade',
      description: '提供基地所需的电力能源，支持各种建筑运行',
      icon: 'bolt',
      color: '#F59E0B',
      attributes: [
        { label: '产量', value: '+180/h' },
        { label: '占地面积', value: '1x1' },
        { label: '维护费用', value: '15金属/h' }
      ],
      upgradeCost: [
        { resource: '金属', required: 2500, current: 12500, icon: 'mountain' },
        { resource: '能源', required: 1000, current: 8200, icon: 'bolt' },
        { resource: '木材', required: 1800, current: 15800, icon: 'tree' }
      ],
      upgradeEffects: [
        '产量提升至 +220/h',
        '解锁高级能源技术'
      ],
      upgradeTime: '3小时',
      canAffordUpgrade: true
    },
    'wood-farm': {
      id: 'wood-farm',
      name: '木材农场',
      type: 'resource',
      level: 0,
      status: 'can-build',
      description: '生产木材资源',
      icon: 'tree',
      color: '#10B981',
      attributes: [
        { label: '产量', value: '0/h' },
        { label: '电力消耗', value: '20/h' },
        { label: '维护费用', value: '5金属/h' }
      ]
    },
    'barracks': {
      id: 'barracks',
      name: '兵营',
      type: 'military',
      level: 4,
      status: 'can-upgrade',
      description: '训练士兵单位',
      icon: 'shield-alt',
      color: '#EF4444',
      attributes: [
        { label: '训练队列', value: '2/2' },
        { label: '士兵容量', value: '500' },
        { label: '维护费用', value: '40金属/h' }
      ]
    },
    'airport': {
      id: 'airport',
      name: '机场',
      type: 'military',
      level: 2,
      status: 'can-upgrade',
      description: '生产飞行器',
      icon: 'rocket',
      color: '#3B82F6',
      attributes: [
        { label: '生产队列', value: '1/1' },
        { label: '停机坪', value: '4/4' },
        { label: '维护费用', value: '60金属/h' }
      ]
    },
    'defense-tower': {
      id: 'defense-tower',
      name: '防御塔',
      type: 'defense',
      level: 7,
      status: 'can-upgrade',
      description: '基地防御设施',
      icon: 'crosshairs',
      color: '#06B6D4',
      attributes: [
        { label: '攻击范围', value: '8格' },
        { label: '攻击力', value: '120' },
        { label: '维护费用', value: '35金属/h' }
      ]
    },
    'wall': {
      id: 'wall',
      name: '围墙',
      type: 'defense',
      level: 0,
      status: 'can-build',
      description: '增强基地防御',
      icon: 'th',
      color: '#6B7280',
      attributes: [
        { label: '防御值', value: '0' },
        { label: '占地面积', value: '1x1' },
        { label: '维护费用', value: '5金属/h' }
      ]
    },
    'research-lab': {
      id: 'research-lab',
      name: '科研所',
      type: 'function',
      level: 3,
      status: 'under-construction',
      description: '进行科技研发的核心设施，解锁新的技术和建筑',
      icon: 'flask',
      color: '#8B5CF6',
      attributes: [
        { label: '研发队列', value: '1/1' },
        { label: '电力消耗', value: '80/h' },
        { label: '维护费用', value: '30金属/h' }
      ],
      remainingTime: '2小时15分'
    },
    'warehouse': {
      id: 'warehouse',
      name: '仓库',
      type: 'function',
      level: 6,
      status: 'can-upgrade',
      description: '资源存储设施',
      icon: 'boxes',
      color: '#10B981',
      attributes: [
        { label: '存储容量', value: '50,000' },
        { label: '保护比例', value: '20%' },
        { label: '维护费用', value: '25金属/h' }
      ]
    }
  };

  const baseGrid: GridCell[] = [
    { id: '0-0', buildingId: 'command-center', position: { row: 0, col: 0 } },
    { id: '0-1', buildingId: 'metal-mine', position: { row: 0, col: 1 } },
    { id: '0-2', buildingId: 'energy-plant', position: { row: 0, col: 2 } },
    { id: '1-0', buildingId: 'barracks', position: { row: 1, col: 0 } },
    { id: '1-1', buildingId: 'research-lab', position: { row: 1, col: 1 } },
    { id: '1-2', buildingId: 'defense-tower', position: { row: 1, col: 2 } },
    { id: '2-0', buildingId: 'warehouse', position: { row: 2, col: 0 } },
    { id: '2-1', buildingId: 'airport', position: { row: 2, col: 1 } },
    { id: '2-2', position: { row: 2, col: 2 } }
  ];

  const getBuildingsByType = useCallback((type: BuildingTabType): BuildingData[] => {
    const typeMap = {
      'resource': ['metal-mine', 'energy-plant', 'wood-farm'],
      'military': ['barracks', 'airport'],
      'defense': ['defense-tower', 'wall'],
      'function': ['command-center', 'research-lab', 'warehouse']
    };
    
    return typeMap[type].map(id => buildingDatabase[id]);
  }, []);

  const handleBackPress = useCallback(() => {
    if (router.canGoBack()) {
      router.back();
    }
  }, [router]);

  const handleTabPress = useCallback((tab: BuildingTabType) => {
    setSelectedTab(tab);
  }, []);

  const handleBuildingListItemPress = useCallback((buildingId: string) => {
    setSelectedBuildingId(buildingId);
  }, []);

  const handleGridCellPress = useCallback((cell: GridCell) => {
    if (isLayoutMode) {
      if (isMovingBuilding && !cell.buildingId) {
        // 移动建筑到空位置
        console.log(`移动建筑 ${isMovingBuilding} 到位置 ${cell.id}`);
        setIsMovingBuilding(null);
      }
    } else {
      if (cell.buildingId) {
        setSelectedBuildingId(cell.buildingId);
      } else if (selectedBuildingId && buildingDatabase[selectedBuildingId]?.status === 'can-build') {
        // 在空位置建造选中的建筑
        console.log(`在位置 ${cell.id} 建造建筑 ${selectedBuildingId}`);
      }
    }
  }, [isLayoutMode, isMovingBuilding, selectedBuildingId]);

  const handleLayoutModeToggle = useCallback(() => {
    setIsLayoutMode(prev => !prev);
    if (isMovingBuilding) {
      setIsMovingBuilding(null);
    }
  }, [isMovingBuilding]);

  const handleUpgradePress = useCallback(() => {
    const building = buildingDatabase[selectedBuildingId];
    if (!building || building.status !== 'can-upgrade' || !building.canAffordUpgrade) {
      Alert.alert('提示', '无法升级此建筑');
      return;
    }
    
    Alert.alert(
      '确认升级',
      `确定要将 ${building.name} 升级到 Lv.${building.level + 1} 吗？`,
      [
        { text: '取消', style: 'cancel' },
        { 
          text: '确定', 
          onPress: () => {
            console.log(`开始升级 ${building.name}`);
          }
        }
      ]
    );
  }, [selectedBuildingId]);

  const handleMovePress = useCallback(() => {
    if (selectedBuildingId === 'command-center') {
      Alert.alert('提示', '无法移动指挥中心');
      return;
    }
    setIsMovingBuilding(selectedBuildingId);
    setIsLayoutMode(true);
  }, [selectedBuildingId]);

  const handleDemolishPress = useCallback(() => {
    if (selectedBuildingId === 'command-center') {
      Alert.alert('提示', '无法拆除指挥中心');
      return;
    }
    
    const building = buildingDatabase[selectedBuildingId];
    Alert.alert(
      '确认拆除',
      `确定要拆除 ${building.name} 吗？将回收部分资源。`,
      [
        { text: '取消', style: 'cancel' },
        { 
          text: '确定', 
          style: 'destructive',
          onPress: () => {
            console.log(`拆除建筑 ${building.name}`);
          }
        }
      ]
    );
  }, [selectedBuildingId]);

  const renderBuildingListItem = useCallback(({ item }: { item: BuildingData }) => {
    const isSelected = selectedBuildingId === item.id;
    
    return (
      <TouchableOpacity
        style={[styles.buildingListItem, isSelected && styles.buildingListItemSelected]}
        onPress={() => handleBuildingListItemPress(item.id)}
        activeOpacity={0.7}
      >
        <View style={styles.buildingListItemContent}>
          <FontAwesome6 name={item.icon} size={24} color={item.color} />
          <View style={styles.buildingListItemInfo}>
            <Text style={styles.buildingListItemName}>{item.name}</Text>
            <Text style={styles.buildingListItemDescription}>{item.description}</Text>
            <Text style={styles.buildingListItemLevel}>
              {item.level > 0 ? `Lv.${item.level}` : '未建造'}
            </Text>
          </View>
          <View style={styles.buildingListItemStatus}>
            <Text style={[
              styles.buildingListItemStatusText,
              item.status === 'can-upgrade' && styles.statusCanUpgrade,
              item.status === 'can-build' && styles.statusCanBuild,
              item.status === 'under-construction' && styles.statusUnderConstruction
            ]}>
              {item.status === 'can-upgrade' ? '可升级' :
               item.status === 'can-build' ? '可建造' :
               item.status === 'under-construction' ? '升级中' : '正常运行'}
            </Text>
          </View>
        </View>
      </TouchableOpacity>
    );
  }, [selectedBuildingId, handleBuildingListItemPress]);

  const renderGridCell = useCallback(({ item }: { item: GridCell }) => {
    const building = item.buildingId ? buildingDatabase[item.buildingId] : null;
    const isSelected = selectedBuildingId === item.buildingId;
    
    if (!building) {
      return (
        <TouchableOpacity
          style={styles.gridCellEmpty}
          onPress={() => handleGridCellPress(item)}
          activeOpacity={0.7}
        >
          <FontAwesome6 name="plus" size={20} color="#6B7280" />
        </TouchableOpacity>
      );
    }

    return (
      <TouchableOpacity
        style={[
          styles.gridCell,
          isSelected && styles.gridCellSelected,
          building.status === 'under-construction' && styles.gridCellUnderConstruction
        ]}
        onPress={() => handleGridCellPress(item)}
        activeOpacity={0.7}
      >
        <View style={styles.gridCellContent}>
          <FontAwesome6 name={building.icon} size={24} color={building.color} />
          <Text style={styles.gridCellBuildingName}>{building.name}</Text>
          <Text style={styles.gridCellBuildingLevel}>
            {building.status === 'under-construction' 
              ? `Lv.${building.level} → Lv.${building.level + 1}`
              : `Lv.${building.level}`
            }
          </Text>
          {building.status === 'under-construction' && (
            <>
              <View style={styles.constructionProgressBar}>
                <View style={styles.constructionProgressFill} />
              </View>
              <Text style={styles.constructionRemainingTime}>
                还需 {building.remainingTime}
              </Text>
            </>
          )}
        </View>
      </TouchableOpacity>
    );
  }, [selectedBuildingId, isLayoutMode, handleGridCellPress]);

  const selectedBuilding = buildingDatabase[selectedBuildingId];

  return (
    <SafeAreaView style={styles.container}>
      {/* 顶部导航栏 */}
      <LinearGradient
        colors={['rgba(59, 130, 246, 0.1)', 'rgba(139, 92, 246, 0.1)']}
        style={styles.header}
      >
        <View style={styles.headerContent}>
          <TouchableOpacity
            style={styles.backButton}
            onPress={handleBackPress}
            activeOpacity={0.7}
          >
            <FontAwesome6 name="arrow-left" size={18} color="#F8FAFC" />
            <Text style={styles.backButtonText}>返回</Text>
          </TouchableOpacity>
          
          <View style={styles.baseInfo}>
            <Text style={styles.baseTitle}>基地建设</Text>
            <Text style={styles.baseLevelInfo}>基地Lv.8 | 可用建造位: 2/9</Text>
          </View>
          
          <TouchableOpacity
            style={[styles.layoutModeButton, isLayoutMode && styles.layoutModeButtonActive]}
            onPress={handleLayoutModeToggle}
            activeOpacity={0.7}
          >
            <FontAwesome6 
              name={isLayoutMode ? "check" : "move"} 
              size={12} 
              color={isLayoutMode ? "#FFFFFF" : "#CBD5E1"} 
            />
            <Text style={[styles.layoutModeButtonText, isLayoutMode && styles.layoutModeButtonTextActive]}>
              {isLayoutMode ? '完成' : '布局'}
            </Text>
          </TouchableOpacity>
        </View>
      </LinearGradient>

      {/* 主内容区 */}
      <View style={styles.mainContent}>
        {/* 左侧建筑列表面板 */}
        <View style={styles.buildingPanel}>
          {/* 建筑类型标签 */}
          <View style={styles.buildingTabs}>
            {[
              { key: 'resource' as BuildingTabType, label: '资源建筑' },
              { key: 'military' as BuildingTabType, label: '军事建筑' },
              { key: 'defense' as BuildingTabType, label: '防御建筑' },
              { key: 'function' as BuildingTabType, label: '功能建筑' }
            ].map((tab) => (
              <TouchableOpacity
                key={tab.key}
                style={[
                  styles.buildingTab,
                  selectedTab === tab.key ? styles.buildingTabActive : styles.buildingTabInactive
                ]}
                onPress={() => handleTabPress(tab.key)}
                activeOpacity={0.7}
              >
                <Text style={[
                  styles.buildingTabText,
                  selectedTab === tab.key ? styles.buildingTabTextActive : styles.buildingTabTextInactive
                ]}>
                  {tab.label}
                </Text>
              </TouchableOpacity>
            ))}
          </View>

          {/* 建筑列表 */}
          <FlatList
            data={getBuildingsByType(selectedTab)}
            renderItem={renderBuildingListItem}
            keyExtractor={(item) => item.id}
            style={styles.buildingList}
            showsVerticalScrollIndicator={false}
            contentContainerStyle={styles.buildingListContent}
          />
        </View>

        {/* 中部基地布局区 */}
        <View style={styles.baseLayoutArea}>
          <FlatList
            data={baseGrid}
            renderItem={renderGridCell}
            keyExtractor={(item) => item.id}
            numColumns={3}
            style={styles.baseGrid}
            showsVerticalScrollIndicator={false}
            contentContainerStyle={styles.baseGridContent}
            columnWrapperStyle={styles.baseGridRow}
          />
        </View>
      </View>

      {/* 底部建筑详情面板 */}
      <LinearGradient
        colors={['rgba(30, 41, 59, 0.95)', 'rgba(15, 23, 42, 0.95)']}
        style={styles.buildingDetailPanel}
      >
        {selectedBuilding && (
          <View style={styles.buildingDetailContent}>
            {/* 建筑基本信息 */}
            <View style={styles.buildingBasicInfo}>
              <View style={[styles.buildingIcon, { backgroundColor: selectedBuilding.color }]}>
                <FontAwesome6 name={selectedBuilding.icon} size={32} color="#FFFFFF" />
              </View>
              <View style={styles.buildingDetails}>
                <Text style={styles.buildingName}>{selectedBuilding.name}</Text>
                <Text style={styles.buildingLevel}>Lv.{selectedBuilding.level}</Text>
                <Text style={styles.buildingDescription}>{selectedBuilding.description}</Text>
              </View>
              <View style={styles.buildingStatus}>
                <Text style={[
                  styles.buildingStatusText,
                  selectedBuilding.status === 'can-upgrade' && styles.statusCanUpgrade,
                  selectedBuilding.status === 'can-build' && styles.statusCanBuild,
                  selectedBuilding.status === 'under-construction' && styles.statusUnderConstruction
                ]}>
                  {selectedBuilding.status === 'can-upgrade' ? '正常运行' :
                   selectedBuilding.status === 'can-build' ? '可建造' :
                   selectedBuilding.status === 'under-construction' ? '升级中' : '正常运行'}
                </Text>
                <Text style={styles.buildingStatusSubtext}>
                  {selectedBuilding.status === 'can-upgrade' ? '可升级' :
                   selectedBuilding.status === 'can-build' ? '需要建造位' :
                   selectedBuilding.status === 'under-construction' ? `还需 ${selectedBuilding.remainingTime}` : ''}
                </Text>
              </View>
            </View>

            {/* 建筑属性 */}
            <View style={styles.buildingAttributes}>
              {selectedBuilding.attributes.map((attr, index) => (
                <View key={index} style={styles.attributeItem}>
                  <Text style={styles.attributeLabel}>{attr.label}</Text>
                  <Text style={styles.attributeValue}>{attr.value}</Text>
                </View>
              ))}
            </View>

            {/* 升级信息 */}
            {selectedBuilding.status === 'can-upgrade' && selectedBuilding.upgradeCost && (
              <View style={styles.upgradeInfo}>
                <View style={styles.upgradeHeader}>
                  <Text style={styles.upgradeTitle}>升级到 Lv.{selectedBuilding.level + 1}</Text>
                  <Text style={styles.upgradeTime}>需要 {selectedBuilding.upgradeTime}</Text>
                </View>
                
                {/* 升级资源需求 */}
                <View style={styles.upgradeCost}>
                  {selectedBuilding.upgradeCost.map((cost, index) => (
                    <View key={index} style={styles.upgradeCostItem}>
                      <FontAwesome6 name={cost.icon} size={14} color={
                        cost.icon === 'mountain' ? '#06B6D4' :
                        cost.icon === 'bolt' ? '#F59E0B' : '#10B981'
                      } />
                      <Text style={styles.upgradeCostText}>
                        {cost.resource}: {cost.required.toLocaleString()}
                      </Text>
                      <Text style={styles.upgradeCostCurrent}>
                        {cost.current.toLocaleString()}
                      </Text>
                    </View>
                  ))}
                </View>

                {/* 升级效果 */}
                {selectedBuilding.upgradeEffects && (
                  <View style={styles.upgradeEffects}>
                    {selectedBuilding.upgradeEffects.map((effect, index) => (
                      <View key={index} style={styles.upgradeEffectItem}>
                        <FontAwesome6 name="plus" size={10} color="#10B981" />
                        <Text style={styles.upgradeEffectText}>{effect}</Text>
                      </View>
                    ))}
                  </View>
                )}

                {/* 操作按钮 */}
                <View style={styles.actionButtons}>
                  <TouchableOpacity
                    style={[
                      styles.upgradeButton,
                      !selectedBuilding.canAffordUpgrade && styles.upgradeButtonDisabled
                    ]}
                    onPress={handleUpgradePress}
                    activeOpacity={0.7}
                    disabled={!selectedBuilding.canAffordUpgrade}
                  >
                    <FontAwesome6 name="arrow-up" size={14} color="#FFFFFF" />
                    <Text style={styles.upgradeButtonText}>
                      {selectedBuilding.canAffordUpgrade ? '升级' : '资源不足'}
                    </Text>
                  </TouchableOpacity>
                  <TouchableOpacity
                    style={styles.moveButton}
                    onPress={handleMovePress}
                    activeOpacity={0.7}
                  >
                    <FontAwesome5 name="arrows-alt" size={16} color="#F8FAFC" />
                  </TouchableOpacity>
                  <TouchableOpacity
                    style={styles.demolishButton}
                    onPress={handleDemolishPress}
                    activeOpacity={0.7}
                  >
                    <FontAwesome6 name="trash" size={16} color="#FFFFFF" />
                  </TouchableOpacity>
                </View>
              </View>
            )}
          </View>
        )}
      </LinearGradient>
    </SafeAreaView>
  );
};

export default BaseBuildScreen;


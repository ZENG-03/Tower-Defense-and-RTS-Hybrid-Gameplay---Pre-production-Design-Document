

import React, { useState, useEffect } from 'react';
import { View, Text, TouchableOpacity, ScrollView, Alert, } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useRouter, useLocalSearchParams } from 'expo-router';
import { FontAwesome6 } from '@expo/vector-icons';
import { LinearGradient } from 'expo-linear-gradient';
import styles from './styles';
import TowerModel from './components/TowerModel';

interface TowerData {
  name: string;
  description: string;
  attack: string;
  speed: string;
  range: string;
  effect: string;
  cost: number;
  icon: string;
  color: string;
}

interface DeployedTower {
  type: string;
  level: number;
}

interface GameState {
  selectedTowerType: string | null;
  selectedPosition: string | null;
  deployedTowers: Record<string, DeployedTower>;
  energy: number;
  maxTowers: number;
}

const CombatPrepScreen = () => {
  const router = useRouter();
  const params = useLocalSearchParams();
  const battleAreaId = params.battleAreaId as string || 'default';

  // 战斗区域数据
  const battleAreas = {
    'canyon': { name: '峡谷防御战', difficulty: '中等' },
    'desert': { name: '沙漠要塞', difficulty: '困难' },
    'forest': { name: '森林守卫', difficulty: '简单' },
    'default': { name: '峡谷防御战', difficulty: '中等' }
  };

  const currentArea = battleAreas[battleAreaId as keyof typeof battleAreas] || battleAreas['default'];

  // 防御塔数据
  const towerData: Record<string, TowerData> = {
    'attack': {
      name: '攻击塔',
      description: '基础攻击塔，提供稳定的单体伤害',
      attack: '15-25',
      speed: '1.0s',
      range: '中等',
      effect: '单体伤害',
      cost: 100,
      icon: 'crosshairs',
      color: '#EF4444'
    },
    'slow': {
      name: '减速塔',
      description: '降低敌人移动速度，配合其他塔效果更佳',
      attack: '5-10',
      speed: '0.8s',
      range: '中等',
      effect: '减速30%',
      cost: 150,
      icon: 'snowflake',
      color: '#06B6D4'
    },
    'area': {
      name: '范围塔',
      description: '对范围内多个敌人造成伤害',
      attack: '10-18',
      speed: '1.5s',
      range: '大',
      effect: '范围伤害',
      cost: 200,
      icon: 'explosion',
      color: '#8B5CF6'
    },
    'laser': {
      name: '激光塔',
      description: '穿透性激光攻击，可同时伤害多个敌人',
      attack: '20-35',
      speed: '2.0s',
      range: '大',
      effect: '穿透伤害',
      cost: 250,
      icon: 'bolt',
      color: '#3B82F6'
    }
  };

  // 游戏状态
  const [gameState, setGameState] = useState<GameState>({
    selectedTowerType: null,
    selectedPosition: null,
    deployedTowers: {},
    energy: 500,
    maxTowers: 12
  });

  // 防御网格布局
  const defenseGrid = [
    ['empty', 'empty', 'path', 'path', 'empty', 'empty', 'empty', 'empty'],
    ['empty', 'path', 'path', 'path', 'path', 'empty', 'empty', 'empty'],
    ['empty', 'empty', 'empty', 'path', 'path', 'empty', 'empty', 'empty'],
    ['empty', 'empty', 'empty', 'empty', 'empty', 'empty', 'empty', 'empty'],
    ['empty', 'empty', 'empty', 'empty', 'empty', 'empty', 'empty', 'empty'],
  ];

  // 处理返回按钮
  const handleBackPress = () => {
    if (router.canGoBack()) {
      router.back();
    }
  };

  // 处理防御塔选择
  const handleTowerSelect = (towerType: string) => {
    setGameState(prev => ({
      ...prev,
      selectedTowerType: towerType,
      selectedPosition: null
    }));
  };

  // 处理防御点选择
  const handleDefensePointSelect = (position: string) => {
    setGameState(prev => ({
      ...prev,
      selectedPosition: position
    }));
  };

  // 建造防御塔
  const handleBuildTower = () => {
    if (!gameState.selectedTowerType || !gameState.selectedPosition) return;

    const tower = towerData[gameState.selectedTowerType];
    if (gameState.energy < tower.cost) {
      Alert.alert('能量不足', '没有足够的能量建造防御塔！');
      return;
    }

    if (Object.keys(gameState.deployedTowers).length >= gameState.maxTowers) {
      Alert.alert('达到上限', '已达到最大防御塔数量！');
      return;
    }

    setGameState(prev => ({
      ...prev,
      energy: prev.energy - tower.cost,
      deployedTowers: {
        ...prev.deployedTowers,
        [prev.selectedPosition!]: {
          type: prev.selectedTowerType,
          level: 1
        }
      },
      selectedTowerType: null,
      selectedPosition: null
    }));
  };

  // 升级防御塔
  const handleUpgradeTower = () => {
    if (!gameState.selectedPosition || !gameState.deployedTowers[gameState.selectedPosition]) return;

    const selectedPosition = gameState.selectedPosition;
    const tower = gameState.deployedTowers[selectedPosition];
    const towerInfo = towerData[tower.type];
    const upgradeCost = Math.floor(towerInfo.cost * (tower.level + 1) * 0.75);

    if (gameState.energy < upgradeCost) {
      Alert.alert('能量不足', '没有足够的能量升级防御塔！');
      return;
    }

    setGameState(prev => ({
      ...prev,
      energy: prev.energy - upgradeCost,
      deployedTowers: {
        ...prev.deployedTowers,
        [selectedPosition]: {
          ...prev.deployedTowers[selectedPosition]!,
          level: prev.deployedTowers[selectedPosition]!.level + 1
        }
      }
    }));
  };

  // 出售防御塔
  const handleSellTower = () => {
    if (!gameState.selectedPosition || !gameState.deployedTowers[gameState.selectedPosition]) return;

    const tower = gameState.deployedTowers[gameState.selectedPosition];
    const towerInfo = towerData[tower.type];
    const sellPrice = Math.floor(towerInfo.cost * tower.level * 0.5);

    setGameState(prev => ({
      ...prev,
      energy: prev.energy + sellPrice,
      deployedTowers: Object.fromEntries(
        Object.entries(prev.deployedTowers).filter(([key]) => key !== prev.selectedPosition)
      ),
      selectedPosition: null
    }));
  };

  // 开始战斗
  const handleStartBattle = () => {
    if (Object.keys(gameState.deployedTowers).length === 0) {
      Alert.alert(
        '确认开始',
        '尚未部署任何防御塔，确定要开始战斗吗？',
        [
          { text: '取消', style: 'cancel' },
          { 
            text: '确定', 
            onPress: () => router.push(`/p-combat?battleAreaId=${battleAreaId}`)
          }
        ]
      );
      return;
    }

    router.push(`/p-combat?battleAreaId=${battleAreaId}`);
  };

  // 检查建造按钮是否可用
  const isBuildButtonEnabled = () => {
    return gameState.selectedTowerType && 
           gameState.selectedPosition && 
           !gameState.deployedTowers[gameState.selectedPosition] &&
           gameState.energy >= (towerData[gameState.selectedTowerType]?.cost || 0) &&
           Object.keys(gameState.deployedTowers).length < gameState.maxTowers;
  };

  // 检查升级/出售按钮是否可用
  const isActionButtonEnabled = () => {
    return gameState.selectedPosition && 
           gameState.deployedTowers[gameState.selectedPosition];
  };

  // 获取选中的塔信息
  const getSelectedTowerInfo = () => {
    if (gameState.selectedPosition && gameState.deployedTowers[gameState.selectedPosition]) {
      return towerData[gameState.deployedTowers[gameState.selectedPosition].type];
    }
    return gameState.selectedTowerType ? towerData[gameState.selectedTowerType] : null;
  };

  // 渲染防御塔列表项
  const renderTowerListItem = (towerType: string, tower: TowerData) => {
    const isSelected = gameState.selectedTowerType === towerType;
    
    return (
      <TouchableOpacity
        key={towerType}
        style={[styles.towerListItem, isSelected && styles.towerListItemSelected]}
        onPress={() => handleTowerSelect(towerType)}
        activeOpacity={0.7}
      >
        <View style={[styles.towerIcon, { backgroundColor: tower.color }]}>
          <FontAwesome6 name={tower.icon as any} size={20} color="#FFFFFF" />
        </View>
        <View style={styles.towerInfo}>
          <Text style={styles.towerName}>{tower.name}</Text>
          <Text style={styles.towerDescription}>{tower.attack === '5-10' ? '减速: 30%' : tower.attack === '10-18' ? '范围伤害' : tower.attack === '20-35' ? '穿透伤害' : '攻击力: 15-25'}</Text>
          <Text style={styles.towerCost}>造价: {tower.cost}能量</Text>
        </View>
      </TouchableOpacity>
    );
  };

  // 渲染防御点
  const renderDefensePoint = (row: number, col: number, type: string) => {
    const position = `${row},${col}`;
    const isSelected = gameState.selectedPosition === position;
    const deployedTower = gameState.deployedTowers[position];
    
    if (type === 'path') {
      return (
        <View key={position} style={styles.pathMarker}>
          <FontAwesome6 
            name={col < 3 ? 'arrow-right' : col > 3 ? 'arrow-left' : 'arrow-down'} 
            size={12} 
            color="#FFFFFF" 
          />
        </View>
      );
    }

    if (deployedTower) {
      const tower = towerData[deployedTower.type];
      return (
          <TouchableOpacity
            key={position}
            style={[styles.defensePoint, styles.defensePointOccupied, isSelected && styles.defensePointSelected]}
            onPress={() => handleDefensePointSelect(position)}
            activeOpacity={0.7}
          >
            <TowerModel type={tower.type} level={deployedTower.level} />
            {deployedTower.level > 1 && (
              <Text style={styles.towerLevel}>{deployedTower.level}</Text>
            )}
          </TouchableOpacity>
      );
    }

    return (
      <TouchableOpacity
        key={position}
        style={[styles.defensePoint, isSelected && styles.defensePointSelected]}
        onPress={() => handleDefensePointSelect(position)}
        activeOpacity={0.7}
      />
    );
  };

  // 渲染防御网格
  const renderDefenseGrid = () => {
    return (
      <View style={styles.defenseGrid}>
        {defenseGrid.map((row, rowIndex) => (
          <View key={rowIndex} style={styles.gridRow}>
            {row.map((cell, colIndex) => renderDefensePoint(rowIndex, colIndex, cell))}
          </View>
        ))}
        {/* 起点和终点 */}
        <View style={styles.gridRow}>
          <View style={styles.startPoint}>
            <FontAwesome6 name="flag" size={12} color="#FFFFFF" />
          </View>
          <View style={styles.endPoint}>
            <FontAwesome6 name="house" size={12} color="#FFFFFF" />
          </View>
          {[...Array(6)].map((_, index) => (
            <View key={`empty-${index}`} style={styles.defensePoint} />
          ))}
        </View>
      </View>
    );
  };

  // 渲染塔详情
  const renderTowerDetail = () => {
    const tower = getSelectedTowerInfo();
    
    if (!tower) {
      return (
        <View style={styles.towerDetailContent}>
          <View style={styles.towerDetailIcon}>
            <FontAwesome6 name="question" size={24} color="#FFFFFF" />
          </View>
          <Text style={styles.towerDetailName}>选择防御塔</Text>
          <Text style={styles.towerDetailDescription}>点击左侧防御塔查看详情</Text>
          <View style={styles.towerStats}>
            <View style={styles.statRow}>
              <Text style={styles.statLabel}>攻击力:</Text>
              <Text style={styles.statValue}>-</Text>
            </View>
            <View style={styles.statRow}>
              <Text style={styles.statLabel}>攻击速度:</Text>
              <Text style={styles.statValue}>-</Text>
            </View>
            <View style={styles.statRow}>
              <Text style={styles.statLabel}>攻击范围:</Text>
              <Text style={styles.statValue}>-</Text>
            </View>
            <View style={styles.statRow}>
              <Text style={styles.statLabel}>特殊效果:</Text>
              <Text style={styles.statValue}>-</Text>
            </View>
            <View style={styles.statRow}>
              <Text style={styles.statLabel}>造价:</Text>
              <Text style={styles.statValueCost}>-</Text>
            </View>
          </View>
        </View>
      );
    }

    return (
      <View style={styles.towerDetailContent}>
        <View style={[styles.towerDetailIcon, { backgroundColor: tower.color }]}>
          <FontAwesome6 name={tower.icon as any} size={24} color="#FFFFFF" />
        </View>
        <Text style={styles.towerDetailName}>{tower.name}</Text>
        <Text style={styles.towerDetailDescription}>{tower.description}</Text>
        <View style={styles.towerStats}>
          <View style={styles.statRow}>
            <Text style={styles.statLabel}>攻击力:</Text>
            <Text style={styles.statValue}>{tower.attack}</Text>
          </View>
          <View style={styles.statRow}>
            <Text style={styles.statLabel}>攻击速度:</Text>
            <Text style={styles.statValue}>{tower.speed}</Text>
          </View>
          <View style={styles.statRow}>
            <Text style={styles.statLabel}>攻击范围:</Text>
            <Text style={styles.statValue}>{tower.range}</Text>
          </View>
          <View style={styles.statRow}>
            <Text style={styles.statLabel}>特殊效果:</Text>
            <Text style={styles.statValue}>{tower.effect}</Text>
          </View>
          <View style={styles.statRow}>
            <Text style={styles.statLabel}>造价:</Text>
            <Text style={styles.statValueCost}>{tower.cost}</Text>
          </View>
        </View>
      </View>
    );
  };

  // 渲染已部署塔列表
  const renderDeployedTowers = () => {
    const towerCounts: Record<string, number> = {};
    Object.values(gameState.deployedTowers).forEach(tower => {
      towerCounts[tower.type] = (towerCounts[tower.type] || 0) + 1;
    });

    const count = Object.keys(gameState.deployedTowers).length;

    if (count === 0) {
      return (
        <View style={styles.deployedTowersContainer}>
          <Text style={styles.deployedTowersTitle}>已部署 ({count}/{gameState.maxTowers})</Text>
          <Text style={styles.deployedTowersEmpty}>暂无防御塔</Text>
        </View>
      );
    }

    return (
      <View style={styles.deployedTowersContainer}>
        <Text style={styles.deployedTowersTitle}>已部署 ({count}/{gameState.maxTowers})</Text>
        <View style={styles.deployedTowersList}>
          {Object.entries(towerCounts).map(([type, count]) => (
            <Text key={type} style={styles.deployedTowerItem}>
              {towerData[type].name}: {count}
            </Text>
          ))}
        </View>
      </View>
    );
  };

  return (
    <SafeAreaView style={styles.container}>
      <LinearGradient
        colors={['#1E40AF', '#3B82F6', '#8B5CF6']}
        style={styles.backgroundGradient}
      >
        {/* 顶部导航栏 */}
        <View style={styles.header}>
          <TouchableOpacity 
            style={styles.backButton} 
            onPress={handleBackPress}
            activeOpacity={0.7}
          >
            <FontAwesome6 name="arrow-left" size={18} color="#F8FAFC" />
            <Text style={styles.backButtonText}>返回</Text>
          </TouchableOpacity>
          
          <View style={styles.battleInfo}>
            <Text style={styles.battleAreaName}>{currentArea.name}</Text>
            <Text style={styles.battleDifficulty}>难度：{currentArea.difficulty}</Text>
          </View>
          
          <View style={styles.resourceContainer}>
            <View style={styles.energyCard}>
              <Text style={styles.energyLabel}>能量</Text>
              <Text style={styles.energyAmount}>{gameState.energy}</Text>
            </View>
          </View>
        </View>

        {/* 主内容区 */}
        <View style={styles.mainContent}>
          {/* 左侧防御塔列表 */}
          <View style={styles.towerListPanel}>
            <View style={styles.panelHeader}>
              <Text style={styles.panelTitle}>防御塔</Text>
              <FontAwesome6 name="shield-halved" size={18} color="#3B82F6" />
            </View>
            
            <ScrollView style={styles.towerList} showsVerticalScrollIndicator={false}>
              {Object.entries(towerData).map(([type, tower]) => renderTowerListItem(type, tower))}
            </ScrollView>
          </View>
          
          {/* 中间防御区域 */}
          <View style={styles.defenseArea}>
            <View style={styles.defenseAreaHeader}>
              <Text style={styles.defenseAreaTitle}>防御布局</Text>
              <Text style={styles.enemyInfo}>敌人波次: 10波</Text>
            </View>
            
            <ScrollView style={styles.defenseGridContainer} showsVerticalScrollIndicator={false}>
              {renderDefenseGrid()}
            </ScrollView>
          </View>
          
          {/* 右侧防御塔详情 */}
          <View style={styles.towerDetailPanel}>
            <View style={styles.panelHeader}>
              <Text style={styles.panelTitle}>塔详情</Text>
              <FontAwesome6 name="circle-info" size={18} color="#3B82F6" />
            </View>
            
            <ScrollView style={styles.towerDetailScroll} showsVerticalScrollIndicator={false}>
              {renderTowerDetail()}
              
              {/* 操作按钮 */}
              <View style={styles.towerActions}>
                <TouchableOpacity
                  style={[styles.actionButton, styles.buildButton, !isBuildButtonEnabled() && styles.actionButtonDisabled]}
                  onPress={handleBuildTower}
                  disabled={!isBuildButtonEnabled()}
                  activeOpacity={0.7}
                >
                  <FontAwesome6 name="hammer" size={14} color="#FFFFFF" />
                  <Text style={styles.actionButtonText}>建造防御塔</Text>
                </TouchableOpacity>
                
                <TouchableOpacity
                  style={[styles.actionButton, styles.upgradeButton, !isActionButtonEnabled() && styles.actionButtonDisabled]}
                  onPress={handleUpgradeTower}
                  disabled={!isActionButtonEnabled()}
                  activeOpacity={0.7}
                >
                  <FontAwesome6 name="arrow-up" size={14} color="#FFFFFF" />
                  <Text style={styles.actionButtonText}>升级防御塔</Text>
                </TouchableOpacity>
                
                <TouchableOpacity
                  style={[styles.actionButton, styles.sellButton, !isActionButtonEnabled() && styles.actionButtonDisabled]}
                  onPress={handleSellTower}
                  disabled={!isActionButtonEnabled()}
                  activeOpacity={0.7}
                >
                  <FontAwesome6 name="trash" size={14} color="#FFFFFF" />
                  <Text style={styles.actionButtonText}>出售防御塔</Text>
                </TouchableOpacity>
              </View>
              
              {/* 已部署防御塔列表 */}
              {renderDeployedTowers()}
            </ScrollView>
          </View>
        </View>
        
        {/* 底部战斗控制区 */}
        <View style={styles.battleControls}>
          <Text style={styles.battleInfoSummary}>敌人: 10波 | 基地生命值: 100</Text>
          <TouchableOpacity
            style={styles.startBattleButton}
            onPress={handleStartBattle}
            activeOpacity={0.8}
          >
            <FontAwesome6 name="play" size={16} color="#FFFFFF" />
            <Text style={styles.startBattleButtonText}>开始战斗</Text>
          </TouchableOpacity>
        </View>
      </LinearGradient>
    </SafeAreaView>
  );
};

export default CombatPrepScreen;


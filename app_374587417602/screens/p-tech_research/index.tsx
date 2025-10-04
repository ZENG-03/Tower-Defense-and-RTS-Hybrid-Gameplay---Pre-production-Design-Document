

import React, { useState, useCallback } from 'react';
import { View, Text, TouchableOpacity, ScrollView, FlatList, Alert, } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useRouter } from 'expo-router';
import { FontAwesome6 } from '@expo/vector-icons';
import { LinearGradient } from 'expo-linear-gradient';
import styles from './styles';
import TechNode from './components/TechNode';
import TechDetail from './components/TechDetail';
import ResearchQueue from './components/ResearchQueue';

interface TechData {
  id: string;
  name: string;
  description: string;
  category: 'resource' | 'military' | 'defense' | 'special';
  status: 'unlocked' | 'researching' | 'researchable' | 'locked';
  prerequisites: string[];
  cost: {
    metal: number;
    energy: number;
    techPoints: number;
  };
  time: string;
  icon: string;
  effect: string;
}

interface TechRow {
  title: string;
  techIds: string[];
}

const TechResearchScreen: React.FC = () => {
  const router = useRouter();

  const [selectedTechId, setSelectedTechId] = useState<string>('advanced-energy');
  const [currentCategory, setCurrentCategory] = useState<string>('all');

  const techData: Record<string, TechData> = {
    'basic-energy': {
      id: 'basic-energy',
      name: '基础能源技术',
      description: '提升能源采集效率，解锁基础能源站升级',
      category: 'resource',
      status: 'unlocked',
      prerequisites: [],
      cost: { metal: 500, energy: 300, techPoints: 50 },
      time: '30分钟',
      icon: 'bolt',
      effect: '能源产量 +20%'
    },
    'basic-metal': {
      id: 'basic-metal',
      name: '基础冶金技术',
      description: '提升金属采集效率，解锁基础矿场升级',
      category: 'resource',
      status: 'unlocked',
      prerequisites: [],
      cost: { metal: 400, energy: 200, techPoints: 40 },
      time: '25分钟',
      icon: 'mountain',
      effect: '金属产量 +20%'
    },
    'basic-construction': {
      id: 'basic-construction',
      name: '基础建造技术',
      description: '提升建筑建造速度，解锁更多建筑类型',
      category: 'special',
      status: 'unlocked',
      prerequisites: [],
      cost: { metal: 600, energy: 400, techPoints: 60 },
      time: '40分钟',
      icon: 'hammer',
      effect: '建造速度 +15%'
    },
    'advanced-energy': {
      id: 'advanced-energy',
      name: '高级能源技术',
      description: '将能源产量提升50%，解锁核能发电站',
      category: 'resource',
      status: 'researching',
      prerequisites: ['basic-energy'],
      cost: { metal: 5000, energy: 3000, techPoints: 200 },
      time: '4小时',
      icon: 'cogs',
      effect: '能源产量 +50%，解锁核能技术'
    },
    'advanced-metal': {
      id: 'advanced-metal',
      name: '高级冶金技术',
      description: '大幅提升金属采集效率，解锁高级矿场',
      category: 'resource',
      status: 'researchable',
      prerequisites: ['basic-metal'],
      cost: { metal: 4500, energy: 2500, techPoints: 180 },
      time: '3小时30分钟',
      icon: 'mountain',
      effect: '金属产量 +40%，解锁高级矿场'
    },
    'military-training': {
      id: 'military-training',
      name: '军事训练技术',
      description: '提升部队训练速度和战斗力',
      category: 'military',
      status: 'researchable',
      prerequisites: ['basic-construction'],
      cost: { metal: 6000, energy: 4000, techPoints: 250 },
      time: '5小时',
      icon: 'shield-alt',
      effect: '部队训练速度 +30%，攻击力 +10%'
    },
    'basic-defense': {
      id: 'basic-defense',
      name: '基础防御技术',
      description: '提升防御塔攻击力和射程',
      category: 'defense',
      status: 'researchable',
      prerequisites: ['basic-construction'],
      cost: { metal: 3500, energy: 2000, techPoints: 150 },
      time: '2小时30分钟',
      icon: 'crosshairs',
      effect: '防御塔攻击力 +25%，射程 +20%'
    },
    'nuclear-energy': {
      id: 'nuclear-energy',
      name: '核能技术',
      description: '终极能源解决方案，提供海量能源',
      category: 'resource',
      status: 'locked',
      prerequisites: ['advanced-energy'],
      cost: { metal: 20000, energy: 15000, techPoints: 800 },
      time: '12小时',
      icon: 'atom',
      effect: '能源产量 +200%，解锁核电站'
    },
    'robotics': {
      id: 'robotics',
      name: '机器人技术',
      description: '自动化生产和战斗单位',
      category: 'special',
      status: 'locked',
      prerequisites: ['advanced-energy', 'advanced-metal'],
      cost: { metal: 25000, energy: 20000, techPoints: 1000 },
      time: '15小时',
      icon: 'robot',
      effect: '全资源产量 +30%，解锁机器人部队'
    },
    'advanced-military': {
      id: 'advanced-military',
      name: '高级军事技术',
      description: '解锁高级武器和战术',
      category: 'military',
      status: 'locked',
      prerequisites: ['military-training'],
      cost: { metal: 30000, energy: 25000, techPoints: 1200 },
      time: '18小时',
      icon: 'rocket',
      effect: '部队战斗力 +50%，解锁高级武器'
    },
    'advanced-defense': {
      id: 'advanced-defense',
      name: '高级防御技术',
      description: '终极防御系统，几乎无法攻破',
      category: 'defense',
      status: 'locked',
      prerequisites: ['basic-defense'],
      cost: { metal: 28000, energy: 22000, techPoints: 1100 },
      time: '16小时',
      icon: 'shield-alt',
      effect: '防御塔攻击力 +100%，解锁能量护盾'
    },
    'quantum-energy': {
      id: 'quantum-energy',
      name: '量子能源技术',
      description: '超越核能的终极能源技术',
      category: 'resource',
      status: 'locked',
      prerequisites: ['nuclear-energy', 'robotics'],
      cost: { metal: 100000, energy: 80000, techPoints: 5000 },
      time: '48小时',
      icon: 'star',
      effect: '能源产量 +500%，无限能源供应'
    },
    'space-colony': {
      id: 'space-colony',
      name: '太空殖民技术',
      description: '征服星辰大海，建立太空殖民地',
      category: 'special',
      status: 'locked',
      prerequisites: ['robotics', 'advanced-military'],
      cost: { metal: 150000, energy: 120000, techPoints: 8000 },
      time: '72小时',
      icon: 'satellite',
      effect: '解锁太空殖民地，获得额外资源来源'
    }
  };

  const techRows: TechRow[] = [
    {
      title: '基础科技',
      techIds: ['basic-energy', 'basic-metal', 'basic-construction']
    },
    {
      title: '中级科技',
      techIds: ['advanced-energy', 'advanced-metal', 'military-training', 'basic-defense']
    },
    {
      title: '高级科技',
      techIds: ['nuclear-energy', 'robotics', 'advanced-military', 'advanced-defense']
    },
    {
      title: '终极科技',
      techIds: ['quantum-energy', 'space-colony']
    }
  ];

  const categories = [
    { id: 'all', name: '全部' },
    { id: 'resource', name: '资源' },
    { id: 'military', name: '军事' },
    { id: 'defense', name: '防御' },
    { id: 'special', name: '特殊' }
  ];

  const handleBackPress = useCallback(() => {
    if (router.canGoBack()) {
      router.back();
    }
  }, [router]);

  const handleTechNodePress = useCallback((techId: string) => {
    setSelectedTechId(techId);
  }, []);

  const handleCategoryPress = useCallback((categoryId: string) => {
    setCurrentCategory(categoryId);
  }, []);

  const handleStartResearch = useCallback((techId: string) => {
    const tech = techData[techId];
    if (!tech || tech.status !== 'researchable') return;

    // 检查资源是否足够（这里简化处理）
    Alert.alert(
      '开始研发',
      `确定要开始研发"${tech.name}"吗？`,
      [
        { text: '取消', style: 'cancel' },
        {
          text: '确定',
          onPress: () => {
            // 更新科技状态
            tech.status = 'researching';
            setSelectedTechId(techId);
            Alert.alert('研发开始', `已开始研发"${tech.name}"`);
          }
        }
      ]
    );
  }, [techData]);

  const handleSpeedUpResearch = useCallback(() => {
    Alert.alert('加速研发', '加速功能需要消耗钻石或加速道具！');
  }, []);

  const getFilteredTechRows = useCallback(() => {
    if (currentCategory === 'all') {
      return techRows;
    }
    return techRows.map(row => ({
      ...row,
      techIds: row.techIds.filter(techId => techData[techId]?.category === currentCategory)
    })).filter(row => row.techIds.length > 0);
  }, [currentCategory, techData]);

  const getCurrentResearchTech = useCallback(() => {
    return Object.values(techData).find(tech => tech.status === 'researching');
  }, [techData]);

  const getUnlockedTechCount = useCallback(() => {
    const unlocked = Object.values(techData).filter(tech => tech.status === 'unlocked').length;
    const total = Object.values(techData).length;
    return { unlocked, total };
  }, [techData]);

  const currentResearchTech = getCurrentResearchTech();
  const { unlocked, total } = getUnlockedTechCount();
  const filteredTechRows = getFilteredTechRows();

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
                <TouchableOpacity
                  style={styles.backButton}
                  onPress={handleBackPress}
                  activeOpacity={0.7}
                >
                  <FontAwesome6 name="arrow-left" size={18} color="#F8FAFC" />
                </TouchableOpacity>
                <View style={styles.headerTitleContainer}>
                  <Text style={styles.pageTitle}>科技研发</Text>
                  <Text style={styles.researchQueueStatus}>研发队列: 1/2</Text>
                </View>
              </View>
              <View style={styles.headerRight}>
                <Text style={styles.unlockedTechCount}>已解锁: {unlocked}/{total}</Text>
                <Text style={styles.researchPoints}>科技点: 1560</Text>
              </View>
            </View>
          </LinearGradient>
        </View>

        {/* 主内容区 */}
        <View style={styles.mainContent}>
          {/* 左侧科技树展示区 */}
          <View style={styles.techTreeSection}>
            <ScrollView
              style={styles.techTreeScrollView}
              contentContainerStyle={styles.techTreeScrollContent}
              showsVerticalScrollIndicator={false}
            >
              {/* 科技分类标签 */}
              <ScrollView
                horizontal
                showsHorizontalScrollIndicator={false}
                style={styles.categoryScrollView}
                contentContainerStyle={styles.categoryScrollContent}
              >
                {categories.map((category) => (
                  <TouchableOpacity
                    key={category.id}
                    style={[
                      styles.categoryButton,
                      currentCategory === category.id && styles.categoryButtonActive
                    ]}
                    onPress={() => handleCategoryPress(category.id)}
                    activeOpacity={0.7}
                  >
                    {currentCategory === category.id ? (
                      <LinearGradient
                        colors={['#3B82F6', '#8B5CF6']}
                        style={styles.categoryButtonGradient}
                        start={{ x: 0, y: 0 }}
                        end={{ x: 1, y: 1 }}
                      >
                        <Text style={styles.categoryButtonTextActive}>{category.name}</Text>
                      </LinearGradient>
                    ) : (
                      <Text style={styles.categoryButtonText}>{category.name}</Text>
                    )}
                  </TouchableOpacity>
                ))}
              </ScrollView>

              {/* 当前研发项目 */}
              {currentResearchTech && (
                <View style={styles.currentResearchContainer}>
                  <LinearGradient
                    colors={['rgba(59, 130, 246, 0.1)', 'rgba(139, 92, 246, 0.1)']}
                    style={styles.currentResearchGradient}
                    start={{ x: 0, y: 0 }}
                    end={{ x: 1, y: 1 }}
                  >
                    <View style={styles.currentResearchHeader}>
                      <Text style={styles.currentResearchTitle}>当前研发</Text>
                      <View style={styles.currentResearchBadge}>
                        <Text style={styles.currentResearchBadgeText}>进行中</Text>
                      </View>
                    </View>
                    <View style={styles.currentResearchContent}>
                      <View style={styles.currentResearchIcon}>
                        <FontAwesome6 name={currentResearchTech.icon} size={20} color="#FFFFFF" />
                      </View>
                      <View style={styles.currentResearchInfo}>
                        <Text style={styles.currentResearchTechName}>{currentResearchTech.name}</Text>
                        <Text style={styles.currentResearchTime}>剩余时间: 2小时 35分钟</Text>
                        <View style={styles.progressBarContainer}>
                          <View style={styles.progressBarBackground}>
                            <View style={[styles.progressBarFill, { width: '35%' }]} />
                          </View>
                        </View>
                      </View>
                      <TouchableOpacity
                        style={styles.speedUpButton}
                        onPress={handleSpeedUpResearch}
                        activeOpacity={0.7}
                      >
                        <FontAwesome6 name="bolt" size={12} color="#FFFFFF" />
                        <Text style={styles.speedUpButtonText}>加速</Text>
                      </TouchableOpacity>
                    </View>
                  </LinearGradient>
                </View>
              )}

              {/* 科技树网格 */}
              <View style={styles.techTreeGrid}>
                {filteredTechRows.map((row, rowIndex) => (
                  <View key={rowIndex} style={styles.techRow}>
                    <Text style={styles.techRowTitle}>{row.title}</Text>
                    <View style={styles.techRowContent}>
                      {row.techIds.map((techId) => (
                        <TechNode
                          key={techId}
                          tech={techData[techId]}
                          isSelected={selectedTechId === techId}
                          onPress={() => handleTechNodePress(techId)}
                        />
                      ))}
                    </View>
                  </View>
                ))}
              </View>
            </ScrollView>
          </View>

          {/* 右侧科技详情面板 */}
          <View style={styles.techDetailPanel}>
            <LinearGradient
              colors={['rgba(30, 41, 59, 0.95)', 'rgba(15, 23, 42, 0.95)']}
              style={styles.techDetailGradient}
              start={{ x: 0, y: 0 }}
              end={{ x: 1, y: 1 }}
            >
              <View style={styles.techDetailHeader}>
                <Text style={styles.techDetailTitle}>科技详情</Text>
              </View>

              <TechDetail
                tech={techData[selectedTechId]}
                onStartResearch={handleStartResearch}
                onSpeedUpResearch={handleSpeedUpResearch}
              />

              <ResearchQueue
                currentResearchTech={currentResearchTech}
              />
            </LinearGradient>
          </View>
        </View>
      </LinearGradient>
    </SafeAreaView>
  );
};

export default TechResearchScreen;


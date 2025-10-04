import React, { useState, useEffect } from 'react';
import { View, Text, ScrollView, TouchableOpacity, RefreshControl, Alert, } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useRouter } from 'expo-router';
import { FontAwesome5, FontAwesome6 } from '@expo/vector-icons';
import { LinearGradient } from 'expo-linear-gradient';
import styles from './styles';
import playerResources from '../../services/playerResources';
import toastService from '../../services/toast';

interface ResourceData {
  id: string;
  name: string;
  description: string;
  current: number;
  max: number;
  production: number;
  icon: string;
  color: string;
  isFull?: boolean;
}

interface SourceData {
  name: string;
  percentage: number;
  description: string;
  color: string;
}

interface ResourceSourceData {
  title: string;
  icon: string;
  color: string;
  sources: SourceData[];
}

const ResourceManagePage: React.FC = () => {
  const router = useRouter();
  const [isRefreshing, setIsRefreshing] = useState(false);
  const [resourceData, setResourceData] = useState<ResourceData[]>([
    {
      id: 'metal',
      name: '金属',
      description: '基础建设材料',
      current: 12547,
      max: 15000,
      production: 240,
      icon: 'mountain',
      color: '#3B82F6',
    },
    {
      id: 'energy',
      name: '能源',
      description: '基地运行动力',
      current: 8234,
      max: 10000,
      production: 180,
      icon: 'bolt',
      color: '#F59E0B',
    },
    {
      id: 'wood',
      name: '木材',
      description: '建筑结构材料',
      current: 15892,
      max: 15000,
      production: 160,
      icon: 'tree',
      color: '#10B981',
      isFull: true,
    },
    {
      id: 'crystal',
      name: '水晶',
      description: '特殊科技材料',
      current: 156,
      max: 500,
      production: 5,
      icon: 'gem',
      color: '#8B5CF6',
    },
  ]);

  const [resourceSourcesData] = useState<ResourceSourceData[]>([
    {
      title: '金属来源分布',
      icon: 'mountain',
      color: '#06B6D4',
      sources: [
        {
          name: '基地矿场',
          percentage: 65,
          description: '金属矿场 Lv.6 (+156/h)',
          color: '#06B6D4',
        },
        {
          name: '大世界采集',
          percentage: 25,
          description: '3个采集小队 (+60/h)',
          color: '#3B82F6',
        },
        {
          name: '任务奖励',
          percentage: 10,
          description: '每日任务和成就 (+24/h)',
          color: '#10B981',
        },
      ],
    },
    {
      title: '能源来源分布',
      icon: 'bolt',
      color: '#F59E0B',
      sources: [
        {
          name: '能源站',
          percentage: 70,
          description: '能源站 Lv.5 (+126/h)',
          color: '#F59E0B',
        },
        {
          name: '大世界采集',
          percentage: 20,
          description: '2个采集小队 (+36/h)',
          color: '#3B82F6',
        },
        {
          name: 'NPC交易',
          percentage: 10,
          description: '商人NPC交易 (+18/h)',
          color: '#8B5CF6',
        },
      ],
    },
  ]);

  const handleBackPress = () => {
    if (router.canGoBack()) {
      router.back();
    }
  };

  const handleResourceCardPress = (resource: ResourceData) => {
    Alert.alert(
      `${resource.name}详情`,
      `当前存储：${resource.current}/${resource.max}\n每小时产量：${resource.production}/h\n${resource.description}`,
      [{ text: '确定' }]
    );
  };

  const handleWarehouseCardPress = () => {
    Alert.alert(
      '仓库详情',
      '中央仓库 Lv.6\n存储容量提升25%\n基础容量：12,000\n加成后容量：15,000',
      [{ text: '确定' }]
    );
  };

  const handleSourceCardPress = (sourceData: ResourceSourceData) => {
    const sourceDetails = sourceData.sources
      .map(source => `${source.name} (${source.percentage}%): ${source.description}`)
      .join('\n');
    
    Alert.alert(
      sourceData.title,
      sourceDetails,
      [{ text: '确定' }]
    );
  };

  const handleRefresh = async () => {
    setIsRefreshing(true);
    try {
      // 模拟数据刷新
      await new Promise(resolve => setTimeout(resolve, 1000));
      const res = await playerResources.loadResources();
      setResourceData(prev => prev.map(r => ({ ...r, current: res[r.id] ?? r.current })));
       // 这里可以添加实际的数据刷新逻辑
     } catch (error) {
       console.error('刷新失败:', error);
     } finally {
       setIsRefreshing(false);
     }
   };

  const calculateProgress = (current: number, max: number): number => {
    return Math.min((current / max) * 100, 100);
  };

  const formatNumber = (num: number): string => {
    return num.toLocaleString();
  };

  const renderResourceCard = (resource: ResourceData) => {
    const progress = calculateProgress(resource.current, resource.max);
    
    return (
      <TouchableOpacity
        key={resource.id}
        style={[styles.resourceCard, { borderColor: `${resource.color}33` }]}
        onPress={() => handleResourceCardPress(resource)}
        activeOpacity={0.8}
      >
        <View style={styles.resourceCardHeader}>
          <View style={styles.resourceCardLeft}>
            <LinearGradient
              colors={resource.id === 'wood' ? ['#10B981', '#059669'] : [resource.color, resource.color]}
              style={styles.resourceIcon}
            >
              <FontAwesome6 name={resource.icon as any} size={20} color="#FFFFFF" />
            </LinearGradient>
            <View>
              <Text style={styles.resourceName}>{resource.name}</Text>
              <Text style={styles.resourceDescription}>{resource.description}</Text>
            </View>
          </View>
          <View style={styles.resourceCardRight}>
            <Text style={styles.resourceCurrent}>{formatNumber(resource.current)}</Text>
            <Text style={styles.resourceMax}>/ {formatNumber(resource.max)}</Text>
          </View>
        </View>

        <View style={styles.progressBarContainer}>
          <View style={styles.progressBarBackground}>
            <LinearGradient
              colors={resource.isFull ? ['#EF4444', '#DC2626'] : ['#3B82F6', '#8B5CF6']}
              style={[
                styles.progressBarFill,
                { width: `${progress}%` },
                resource.isFull && styles.progressBarFull
              ]}
              start={{ x: 0, y: 0 }}
              end={{ x: 1, y: 0 }}
            />
          </View>
        </View>

        <View style={styles.resourceCardFooter}>
          <View style={styles.productionInfo}>
            {resource.isFull ? (
              <>
                <FontAwesome6 name="triangle-exclamation" size={14} color="#EF4444" />
                <Text style={styles.productionTextFull}>存储已满！</Text>
              </>
            ) : (
              <>
                <FontAwesome5 name="plus-circle" size={14} color="#10B981" />
                <Text style={styles.productionText}>产量: +{resource.production}/h</Text>
              </>
            )}
          </View>
          <View style={styles.detailInfo}>
            <FontAwesome6 name="circle-info" size={12} color="#CBD5E1" />
            <Text style={styles.detailText}>点击查看详情</Text>
          </View>
        </View>
      </TouchableOpacity>
    );
  };

  const renderSourceItem = (source: SourceData, index: number) => (
    <View key={index} style={styles.sourceItem}>
      <View style={styles.sourceItemHeader}>
        <Text style={styles.sourceItemName}>{source.name}</Text>
        <Text style={styles.sourceItemPercentage}>{source.percentage}%</Text>
      </View>
      <View style={styles.sourceProgressContainer}>
        <View style={styles.sourceProgressBackground}>
          <View
            style={[
              styles.sourceProgressFill,
              { width: `${source.percentage}%`, backgroundColor: source.color }
            ]}
          />
        </View>
      </View>
      <Text style={styles.sourceItemDescription}>{source.description}</Text>
    </View>
  );

  const renderSourceCard = (sourceData: ResourceSourceData, index: number) => (
    <TouchableOpacity
      key={index}
      style={[styles.sourceCard, { borderColor: `${sourceData.color}33` }]}
      onPress={() => handleSourceCardPress(sourceData)}
      activeOpacity={0.8}
    >
      <View style={styles.sourceCardHeader}>
        <FontAwesome6 name={sourceData.icon as any} size={18} color={sourceData.color} />
        <Text style={styles.sourceCardTitle}>{sourceData.title}</Text>
      </View>
      <View style={styles.sourceList}>
        {sourceData.sources.map((source, sourceIndex) => renderSourceItem(source, sourceIndex))}
      </View>
    </TouchableOpacity>
  );

  // Load player's real resources from storage
  useEffect(() => {
    let mounted = true;
    const load = async () => {
      const res = await playerResources.loadResources();
      if (!mounted) return;
      // map res keys to resourceData items
      const mapped = resourceData.map(r => ({ ...r, current: res[r.id] ?? r.current }));
      setResourceData(mapped);
    };
    load();
    // subscribe to resource changes
    const unsub = playerResources.subscribe((res) => {
      // compute deltas and update resourceData
      setResourceData(prev => {
        const updated = prev.map(r => ({ ...r, current: res[r.id] ?? r.current }));
        return updated;
      });
      // show toast for changed resources
      const changes = Object.entries(res).map(([k,v]) => ({ key: k, val: v }));
      // For simplicity: show a brief toast listing top changed resources
      toastService.showToast('资源已更新');
    });

    return () => { mounted = false; try { unsub(); } catch(e) {} };
  }, []);

  return (
    <SafeAreaView style={styles.container}>
      <LinearGradient
        colors={['#1E40AF', '#3B82F6', '#8B5CF6']}
        style={styles.backgroundGradient}
      >
        {/* 顶部导航栏 */}
        <LinearGradient
          colors={['rgba(59, 130, 246, 0.1)', 'rgba(139, 92, 246, 0.1)']}
          style={styles.header}
        >
          <View style={styles.headerContent}>
            <View style={styles.headerLeft}>
              <TouchableOpacity
                style={styles.backButton}
                onPress={handleBackPress}
                activeOpacity={0.7}
              >
                <FontAwesome6 name="arrow-left" size={16} color="#F8FAFC" />
              </TouchableOpacity>
              <Text style={styles.pageTitle}>资源管理</Text>
            </View>
            <View style={styles.headerRight}>
              <FontAwesome6 name="chart-line" size={14} color="#CBD5E1" />
              <Text style={styles.headerRightText}>资源概览</Text>
            </View>
          </View>
        </LinearGradient>

        {/* 主内容区 */}
        <ScrollView
          style={styles.mainContent}
          contentContainerStyle={styles.mainContentContainer}
          refreshControl={
            <RefreshControl
              refreshing={isRefreshing}
              onRefresh={handleRefresh}
              tintColor="#FFFFFF"
              colors={['#3B82F6']}
            />
          }
          showsVerticalScrollIndicator={false}
        >
          {/* 资源状态 */}
          <View style={styles.section}>
            <Text style={styles.sectionTitle}>资源状态</Text>
            <View style={styles.resourceList}>
              {resourceData.map(renderResourceCard)}
            </View>
          </View>

          {/* 仓库状态 */}
          <View style={styles.section}>
            <Text style={styles.sectionTitle}>仓库状态</Text>
            <TouchableOpacity
              style={styles.warehouseCard}
              onPress={handleWarehouseCardPress}
              activeOpacity={0.8}
            >
              <View style={styles.warehouseCardHeader}>
                <View style={styles.warehouseCardLeft}>
                  <LinearGradient
                    colors={['#10B981', '#059669']}
                    style={styles.warehouseIcon}
                  >
                    <FontAwesome6 name="boxes-stacked" size={20} color="#FFFFFF" />
                  </LinearGradient>
                  <View>
                    <Text style={styles.warehouseName}>中央仓库</Text>
                    <Text style={styles.warehouseDescription}>Lv.6 | 存储容量提升</Text>
                  </View>
                </View>
                <View style={styles.warehouseCardRight}>
                  <Text style={styles.warehouseBonus}>+25%</Text>
                  <Text style={styles.warehouseBonusLabel}>存储加成</Text>
                </View>
              </View>
              <View style={styles.warehouseStats}>
                <View style={styles.warehouseStatItem}>
                  <Text style={styles.warehouseStatLabel}>基础容量</Text>
                  <Text style={styles.warehouseStatValue}>12,000</Text>
                </View>
                <View style={styles.warehouseStatItem}>
                  <Text style={styles.warehouseStatLabel}>加成后容量</Text>
                  <Text style={styles.warehouseStatValue}>15,000</Text>
                </View>
              </View>
            </TouchableOpacity>
          </View>

          {/* 资源来源 */}
          <View style={styles.section}>
            <Text style={styles.sectionTitle}>资源来源</Text>
            <View style={styles.sourceCardList}>
              {resourceSourcesData.map(renderSourceCard)}
            </View>
          </View>

          {/* 资源建议 */}
          <View style={styles.section}>
            <Text style={styles.sectionTitle}>资源建议</Text>
            <View style={styles.suggestionsList}>
              <View style={styles.warningSuggestion}>
                <View style={styles.suggestionContent}>
                  <FontAwesome6 name="triangle-exclamation" size={20} color="#EF4444" />
                  <View style={styles.suggestionTextContainer}>
                    <Text style={styles.suggestionTitle}>木材存储已满</Text>
                    <Text style={styles.suggestionDescription}>
                      建议立即使用木材进行建筑升级或扩大仓库容量，避免资源浪费。
                    </Text>
                  </View>
                </View>
              </View>
              <View style={styles.infoSuggestion}>
                <View style={styles.suggestionContent}>
                  <FontAwesome6 name="lightbulb" size={20} color="#06B6D4" />
                  <View style={styles.suggestionTextContainer}>
                    <Text style={styles.suggestionTitle}>资源平衡建议</Text>
                    <Text style={styles.suggestionDescription}>
                      金属资源充足，可以考虑升级需要大量金属的建筑或科技。
                    </Text>
                  </View>
                </View>
              </View>
            </View>
          </View>
        </ScrollView>
      </LinearGradient>
    </SafeAreaView>
  );
};

export default ResourceManagePage;

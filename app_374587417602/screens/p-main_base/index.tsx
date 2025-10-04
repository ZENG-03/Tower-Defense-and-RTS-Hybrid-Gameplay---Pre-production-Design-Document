

import React, { useState, useEffect } from 'react';
import { View, Text, ScrollView, TouchableOpacity, Image, FlatList, } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useRouter } from 'expo-router';
import { FontAwesome5, FontAwesome6 } from '@expo/vector-icons';
import { LinearGradient } from 'expo-linear-gradient';
import styles from './styles';

interface Building {
  id: string;
  name: string;
  level: number;
  icon: string;
  iconColor: string;
  isUpgrading?: boolean;
  upgradeProgress?: number;
  upgradeTime?: string;
  production?: string;
}

interface Task {
  id: string;
  title: string;
  description: string;
  progress: number;
  status: 'in_progress' | 'completed' | 'available';
  type: 'main' | 'side' | 'daily';
}

interface Resource {
  type: 'metal' | 'energy' | 'wood';
  name: string;
  amount: string;
  production: string;
  color: string;
}

interface NotificationItem {
  id: string;
  icon: string;
  text: string;
  color: string;
}

const MainBaseScreen = () => {
  const router = useRouter();
  
  const [buildings, setBuildings] = useState<Building[]>([
    {
      id: 'command-center',
      name: '指挥中心',
      level: 8,
      icon: 'fort-awesome',
      iconColor: '#10B981',
      isUpgrading: true,
      upgradeProgress: 75,
      upgradeTime: '1:23:45',
    },
    {
      id: 'metal-mine',
      name: '金属矿场',
      level: 6,
      icon: 'mountain',
      iconColor: '#06B6D4',
      production: '+240/h',
    },
    {
      id: 'energy-plant',
      name: '能源站',
      level: 5,
      icon: 'bolt',
      iconColor: '#F59E0B',
      production: '+180/h',
    },
    {
      id: 'barracks',
      name: '兵营',
      level: 4,
      icon: 'shield-alt',
      iconColor: '#EF4444',
    },
    {
      id: 'research-lab',
      name: '科研所',
      level: 3,
      icon: 'flask',
      iconColor: '#8B5CF6',
      isUpgrading: true,
      upgradeProgress: 45,
      upgradeTime: '0:45:22',
    },
    {
      id: 'defense-tower',
      name: '防御塔',
      level: 7,
      icon: 'crosshairs',
      iconColor: '#06B6D4',
    },
    {
      id: 'warehouse',
      name: '仓库',
      level: 6,
      icon: 'boxes-stacked',
      iconColor: '#10B981',
    },
    {
      id: 'airport',
      name: '机场',
      level: 2,
      icon: 'rocket',
      iconColor: '#3B82F6',
    },
    {
      id: 'empty',
      name: '',
      level: 0,
      icon: 'plus',
      iconColor: '#6B7280',
    },
  ]);

  const [tasks] = useState<Task[]>([
    {
      id: 'main-task-1',
      title: '【主线】建立防御',
      description: '升级防御塔至Lv.8',
      progress: 75,
      status: 'in_progress',
      type: 'main',
    },
    {
      id: 'side-task-1',
      title: '【支线】资源采集',
      description: '采集10000金属资源',
      progress: 100,
      status: 'completed',
      type: 'side',
    },
    {
      id: 'daily-task-1',
      title: '【日常】训练部队',
      description: '训练10个士兵单位',
      progress: 40,
      status: 'in_progress',
      type: 'daily',
    },
  ]);

  const [resources] = useState<Resource[]>([
    {
      type: 'metal',
      name: '金属',
      amount: '12.5K',
      production: '+240/h',
      color: '#06B6D4',
    },
    {
      type: 'energy',
      name: '能源',
      amount: '8.2K',
      production: '+180/h',
      color: '#F59E0B',
    },
    {
      type: 'wood',
      name: '木材',
      amount: '15.8K',
      production: '+320/h',
      color: '#10B981',
    },
  ]);

  const [notifications] = useState<NotificationItem[]>([
    {
      id: 'mail',
      icon: 'envelope',
      text: '新邮件 x2',
      color: '#3B82F6',
    },
    {
      id: 'event',
      icon: 'star',
      text: '限时活动进行中',
      color: '#F59E0B',
    },
    {
      id: 'upgrade',
      icon: 'hammer',
      text: '建筑升级完成',
      color: '#10B981',
    },
  ]);

  const [explorationProgress] = useState({
    percentage: 32,
    discovered: 8,
    total: 25,
  });

  const handlePlayerAvatarPress = () => {
    router.push('/p-settings');
  };

  const handleResourcesPress = () => {
    router.push('/p-resource_manage');
  };

  const handleBuildingPress = (buildingId: string) => {
    if (buildingId === 'empty') {
      router.push('/p-base_build');
    } else {
      router.push('/p-base_build');
    }
  };

  const handleTaskPress = (taskId: string) => {
    router.push(`/p-task_list?taskId=${taskId}`);
  };

  const handleExplorationPress = () => {
    router.push('/p-world_map');
  };

  const handleNotificationPress = (notificationId: string) => {
    switch (notificationId) {
      case 'mail':
        console.log('查看新邮件');
        break;
      case 'event':
        console.log('查看限时活动');
        break;
      case 'upgrade':
        console.log('查看升级完成的建筑');
        break;
    }
  };

  const renderBuilding = ({ item }: { item: Building }) => {
    if (item.id === 'empty') {
      return (
        <TouchableOpacity
          style={styles.emptyBuilding}
          onPress={() => handleBuildingPress(item.id)}
          activeOpacity={0.7}
        >
          <FontAwesome6 name={item.icon} size={20} color={item.iconColor} />
        </TouchableOpacity>
      );
    }

    return (
      <TouchableOpacity
        style={styles.buildingCard}
        onPress={() => handleBuildingPress(item.id)}
        activeOpacity={0.7}
      >
        <View style={styles.buildingContent}>
          <FontAwesome6 name={item.icon} size={24} color={item.iconColor} />
          <Text style={styles.buildingName}>{item.name}</Text>
          <Text style={styles.buildingLevel}>Lv.{item.level}</Text>
          {item.production && (
            <Text style={styles.buildingProduction}>{item.production}</Text>
          )}
          {item.isUpgrading && (
            <>
              <View style={styles.progressBarContainer}>
                <View
                  style={[
                    styles.progressBar,
                    {
                      width: `${item.upgradeProgress || 0}%`,
                      backgroundColor: item.iconColor,
                    },
                  ]}
                />
              </View>
              <Text style={styles.upgradeTime}>
                升级中 {item.upgradeTime || ''}
              </Text>
            </>
          )}
        </View>
      </TouchableOpacity>
    );
  };

  const renderTask = ({ item }: { item: Task }) => {
    const getTaskBorderColor = () => {
      switch (item.type) {
        case 'main':
          return '#3B82F6';
        case 'side':
          return '#8B5CF6';
        case 'daily':
          return '#06B6D4';
        default:
          return '#3B82F6';
      }
    };

    const getTaskProgressColor = () => {
      if (item.status === 'completed') return '#10B981';
      switch (item.type) {
        case 'main':
          return '#3B82F6';
        case 'side':
          return '#8B5CF6';
        case 'daily':
          return '#06B6D4';
        default:
          return '#3B82F6';
      }
    };

    const getStatusText = () => {
      if (item.status === 'completed') return '可领取';
      if (item.type === 'daily') return `${Math.round(item.progress * 10 / 40)}`;
      return `${item.progress}%`;
    };

    return (
      <TouchableOpacity
        style={[styles.taskCard, { borderColor: getTaskBorderColor() }]}
        onPress={() => handleTaskPress(item.id)}
        activeOpacity={0.7}
      >
        <View style={styles.taskHeader}>
          <Text style={styles.taskTitle}>{item.title}</Text>
          <Text
            style={[
              styles.taskStatus,
              {
                color: item.status === 'completed' ? '#10B981' : getTaskBorderColor(),
              },
            ]}
          >
            {getStatusText()}
          </Text>
        </View>
        <Text style={styles.taskDescription}>{item.description}</Text>
        <View style={styles.taskProgressContainer}>
          <View
            style={[
              styles.taskProgressBar,
              {
                width: `${item.progress}%`,
                backgroundColor: getTaskProgressColor(),
              },
            ]}
          />
        </View>
      </TouchableOpacity>
    );
  };

  const renderResource = ({ item }: { item: Resource }) => (
    <View style={[styles.resourceCard, { backgroundColor: item.color }]}>
      <Text style={styles.resourceName}>{item.name}</Text>
      <Text style={styles.resourceAmount}>{item.amount}</Text>
      <Text style={styles.resourceProduction}>{item.production}</Text>
    </View>
  );

  const renderNotification = ({ item }: { item: NotificationItem }) => (
    <TouchableOpacity
      style={styles.notificationItem}
      onPress={() => handleNotificationPress(item.id)}
      activeOpacity={0.7}
    >
      <FontAwesome6 name={item.icon} size={14} color={item.color} />
      <Text style={styles.notificationText}>{item.text}</Text>
    </TouchableOpacity>
  );

  return (
    <SafeAreaView style={styles.container}>
      <LinearGradient
        colors={['#1E40AF', '#3B82F6', '#8B5CF6']}
        style={styles.backgroundGradient}
      >
        {/* 顶部玩家信息区 */}
        <View style={styles.playerHeader}>
          <View style={styles.playerInfo}>
            {/* 玩家头像和基本信息 */}
            <View style={styles.playerBasic}>
              <TouchableOpacity
                style={styles.playerAvatarContainer}
                onPress={handlePlayerAvatarPress}
                activeOpacity={0.7}
              >
                <LinearGradient
                  colors={['#10B981', '#059669']}
                  style={styles.playerAvatarGradient}
                >
                  <Image
                    source={{
                      uri: 'https://s.coze.cn/image/2XzMBh_pszQ/',
                    }}
                    style={styles.playerAvatar}
                  />
                </LinearGradient>
              </TouchableOpacity>
              <View style={styles.playerDetails}>
                <Text style={styles.playerName}>指挥官001</Text>
                <Text style={styles.playerLevel}>Lv.15 | 基地Lv.8</Text>
              </View>
            </View>

            {/* 资源显示区 */}
            <TouchableOpacity
              style={styles.resourcesDisplay}
              onPress={handleResourcesPress}
              activeOpacity={0.7}
            >
              <FlatList
                data={resources}
                renderItem={renderResource}
                keyExtractor={(item) => item.type}
                horizontal
                showsHorizontalScrollIndicator={false}
                contentContainerStyle={styles.resourcesList}
              />
            </TouchableOpacity>
          </View>
        </View>

        {/* 主内容区 */}
        <View style={styles.mainContent}>
          {/* 基地视图区 */}
          <View style={styles.baseView}>
            <Text style={styles.baseTitle}>指挥中心</Text>
            <FlatList
              data={buildings}
              renderItem={renderBuilding}
              keyExtractor={(item) => item.id}
              numColumns={3}
              contentContainerStyle={styles.buildingsGrid}
              columnWrapperStyle={styles.buildingsRow}
              scrollEnabled={false}
            />
          </View>

          {/* 任务追踪面板 */}
          <View style={styles.taskPanel}>
            <View style={styles.taskPanelHeader}>
              <Text style={styles.taskPanelTitle}>任务追踪</Text>
              <FontAwesome5 name="tasks" size={18} color="#3B82F6" />
            </View>
            <FlatList
              data={tasks}
              renderItem={renderTask}
              keyExtractor={(item) => item.id}
              contentContainerStyle={styles.tasksList}
              scrollEnabled={false}
            />

            {/* 探索进度 */}
            <TouchableOpacity
              style={styles.explorationProgress}
              onPress={handleExplorationPress}
              activeOpacity={0.7}
            >
              <View style={styles.explorationHeader}>
                <Text style={styles.explorationTitle}>世界探索</Text>
                <Text style={styles.explorationPercentage}>
                  {explorationProgress.percentage}%
                </Text>
              </View>
              <View style={styles.explorationProgressContainer}>
                <View
                  style={[
                    styles.explorationProgressBar,
                    {
                      width: `${explorationProgress.percentage}%`,
                    },
                  ]}
                />
              </View>
              <Text style={styles.explorationDetails}>
                已发现 {explorationProgress.discovered}/{explorationProgress.total}{' '}
                个区域
              </Text>
            </TouchableOpacity>
          </View>
        </View>

        {/* 通知提示区 */}
        <View style={styles.notificationArea}>
          <FlatList
            data={notifications}
            renderItem={renderNotification}
            keyExtractor={(item) => item.id}
            horizontal
            showsHorizontalScrollIndicator={false}
            contentContainerStyle={styles.notificationScroll}
          />
        </View>
      </LinearGradient>
    </SafeAreaView>
  );
};

export default MainBaseScreen;


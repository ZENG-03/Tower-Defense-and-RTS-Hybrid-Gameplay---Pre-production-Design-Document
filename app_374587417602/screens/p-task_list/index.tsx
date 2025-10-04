

import React, { useState } from 'react';
import { View, Text, ScrollView, TouchableOpacity, Modal } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useRouter } from 'expo-router';
import { FontAwesome6 } from '@expo/vector-icons';
import { LinearGradient } from 'expo-linear-gradient';
import TaskCard from './components/TaskCard';
import TaskDetailModal from './components/TaskDetailModal';
import styles from './styles';

type TaskType = 'main' | 'side' | 'daily' | 'achievement';

interface TaskObjective {
  name: string;
  progress: number;
  target: number;
}

interface TaskReward {
  name: string;
  amount: number;
  type: 'metal' | 'energy' | 'experience' | 'tech' | 'item';
}

interface Task {
  id: string;
  name: string;
  description: string;
  type: TaskType;
  status: 'available' | 'in-progress' | 'completed' | 'reward';
  progress?: number;
  objectives: TaskObjective[];
  rewards: TaskReward[];
}

const TaskListScreen = () => {
  const router = useRouter();
  const [selectedTaskType, setSelectedTaskType] = useState<TaskType>('main');
  const [isTaskDetailModalVisible, setIsTaskDetailModalVisible] = useState(false);
  const [selectedTaskForDetail, setSelectedTaskForDetail] = useState<Task | null>(null);

  const mockTasks: Task[] = [
    {
      id: 'main-1',
      name: '建立防御体系',
      description: '升级防御塔至Lv.8，建立完善的基地防御体系，抵御敌人的进攻。',
      type: 'main',
      status: 'in-progress',
      progress: 75,
      objectives: [
        { name: '升级防御塔', progress: 6, target: 8 }
      ],
      rewards: [
        { name: '金属', amount: 2000, type: 'metal' },
        { name: '能源', amount: 1500, type: 'energy' }
      ]
    },
    {
      id: 'main-2',
      name: '探索未知区域',
      description: '前往迷雾森林区域进行探索，寻找古代文明的遗迹和资源。',
      type: 'main',
      status: 'available',
      objectives: [
        { name: '探索迷雾森林', progress: 0, target: 1 }
      ],
      rewards: [
        { name: '经验', amount: 500, type: 'experience' },
        { name: '科技点', amount: 50, type: 'tech' }
      ]
    },
    {
      id: 'side-1',
      name: '资源采集挑战',
      description: '在大世界中采集10000单位的金属资源，为基地建设提供充足的材料。',
      type: 'side',
      status: 'reward',
      progress: 100,
      objectives: [
        { name: '采集金属资源', progress: 10000, target: 10000 }
      ],
      rewards: [
        { name: '金属', amount: 5000, type: 'metal' },
        { name: '加速卡', amount: 3, type: 'item' }
      ]
    },
    {
      id: 'side-2',
      name: 'NPC友好度',
      description: '与商人NPC完成5次交易，提升友好度等级，解锁特殊商品。',
      type: 'side',
      status: 'in-progress',
      progress: 40,
      objectives: [
        { name: '与商人交易', progress: 2, target: 5 }
      ],
      rewards: [
        { name: '稀有蓝图', amount: 1, type: 'item' },
        { name: '金币', amount: 100, type: 'metal' }
      ]
    },
    {
      id: 'daily-1',
      name: '部队训练',
      description: '在兵营中训练10个士兵单位，增强基地的防御力量。',
      type: 'daily',
      status: 'in-progress',
      progress: 40,
      objectives: [
        { name: '训练士兵', progress: 4, target: 10 }
      ],
      rewards: [
        { name: '木材', amount: 2000, type: 'metal' },
        { name: '经验', amount: 200, type: 'experience' }
      ]
    },
    {
      id: 'daily-2',
      name: '科技研发',
      description: '启动并完成1项科技研发项目，提升基地的科技水平。',
      type: 'daily',
      status: 'available',
      objectives: [
        { name: '完成科技研发', progress: 0, target: 1 }
      ],
      rewards: [
        { name: '能源', amount: 3000, type: 'energy' },
        { name: '科技点', amount: 30, type: 'tech' }
      ]
    },
    {
      id: 'achievement-1',
      name: '建筑大师',
      description: '将基地内所有建筑升级至Lv.5以上，展现你的建设能力。',
      type: 'achievement',
      status: 'completed',
      progress: 100,
      objectives: [
        { name: '升级所有建筑', progress: 8, target: 8 }
      ],
      rewards: [
        { name: '特殊称号', amount: 1, type: 'item' },
        { name: '金属', amount: 10000, type: 'metal' }
      ]
    },
    {
      id: 'achievement-2',
      name: '探索先锋',
      description: '探索大世界中25个不同的区域，成为真正的探索先锋。',
      type: 'achievement',
      status: 'in-progress',
      progress: 32,
      objectives: [
        { name: '探索区域', progress: 8, target: 25 }
      ],
      rewards: [
        { name: '传说装备', amount: 1, type: 'item' },
        { name: '钻石', amount: 500, type: 'metal' }
      ]
    }
  ];

  const getFilteredTasks = () => {
    return mockTasks.filter(task => task.type === selectedTaskType);
  };

  const getTaskTypeLabel = (type: TaskType) => {
    switch (type) {
      case 'main': return '主线任务';
      case 'side': return '支线任务';
      case 'daily': return '日常任务';
      case 'achievement': return '成就任务';
      default: return '';
    }
  };

  const handleBackPress = () => {
    if (router.canGoBack()) {
      router.back();
    }
  };

  const handleTaskTypePress = (type: TaskType) => {
    setSelectedTaskType(type);
  };

  const handleTaskPress = (task: Task) => {
    setSelectedTaskForDetail(task);
    setIsTaskDetailModalVisible(true);
  };

  const handleTaskAction = (action: 'accept' | 'claim' | 'view', taskId: string) => {
    switch (action) {
      case 'accept':
        console.log('接受任务:', taskId);
        break;
      case 'claim':
        console.log('领取奖励:', taskId);
        break;
      case 'view':
        const task = mockTasks.find(t => t.id === taskId);
        if (task) {
          setSelectedTaskForDetail(task);
          setIsTaskDetailModalVisible(true);
        }
        break;
    }
  };

  const handleCloseTaskDetail = () => {
    setIsTaskDetailModalVisible(false);
    setSelectedTaskForDetail(null);
  };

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
                <Text style={styles.pageTitle}>任务列表</Text>
              </View>
              <Text style={styles.taskCount}>12个任务</Text>
            </View>
          </LinearGradient>
        </View>

        {/* 任务类型切换标签 */}
        <View style={styles.tabContainer}>
          <ScrollView horizontal showsHorizontalScrollIndicator={false} style={styles.tabScrollView}>
            {(['main', 'side', 'daily', 'achievement'] as TaskType[]).map((type) => (
              <TouchableOpacity
                key={type}
                style={[
                  styles.tab,
                  selectedTaskType === type ? styles.tabActive : styles.tabInactive
                ]}
                onPress={() => handleTaskTypePress(type)}
              >
                {selectedTaskType === type ? (
                  <LinearGradient
                    colors={['#3B82F6', '#8B5CF6']}
                    style={styles.tabActiveGradient}
                    start={{ x: 0, y: 0 }}
                    end={{ x: 1, y: 1 }}
                  >
                    <Text style={styles.tabActiveText}>{getTaskTypeLabel(type)}</Text>
                  </LinearGradient>
                ) : (
                  <Text style={styles.tabInactiveText}>{getTaskTypeLabel(type)}</Text>
                )}
              </TouchableOpacity>
            ))}
          </ScrollView>
        </View>

        {/* 任务列表内容区 */}
        <ScrollView style={styles.content} showsVerticalScrollIndicator={false}>
          <View style={styles.taskList}>
            {getFilteredTasks().map((task) => (
              <TaskCard
                key={task.id}
                task={task}
                onPress={() => handleTaskPress(task)}
                onAction={handleTaskAction}
              />
            ))}
          </View>
        </ScrollView>

        {/* 任务详情弹窗 */}
        <TaskDetailModal
          visible={isTaskDetailModalVisible}
          task={selectedTaskForDetail}
          onClose={handleCloseTaskDetail}
        />
      </LinearGradient>
    </SafeAreaView>
  );
};

export default TaskListScreen;


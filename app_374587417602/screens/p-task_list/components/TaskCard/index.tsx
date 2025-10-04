

import React from 'react';
import { View, Text, TouchableOpacity } from 'react-native';
import { FontAwesome6 } from '@expo/vector-icons';
import { LinearGradient } from 'expo-linear-gradient';
import styles from './styles';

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
  type: 'main' | 'side' | 'daily' | 'achievement';
  status: 'available' | 'in-progress' | 'completed' | 'reward';
  progress?: number;
  objectives: TaskObjective[];
  rewards: TaskReward[];
}

interface TaskCardProps {
  task: Task;
  onPress: () => void;
  onAction: (action: 'accept' | 'claim' | 'view', taskId: string) => void;
}

const TaskCard: React.FC<TaskCardProps> = ({ task, onPress, onAction }) => {
  const getTaskIcon = () => {
    switch (task.type) {
      case 'main': return 'flag';
      case 'side': return 'star';
      case 'daily': return 'calendar-day';
      case 'achievement': return 'trophy';
      default: return 'flag';
    }
  };

  const getTaskIconColor = () => {
    switch (task.type) {
      case 'main': return '#3B82F6';
      case 'side': return '#8B5CF6';
      case 'daily': return '#06B6D4';
      case 'achievement': return '#F59E0B';
      default: return '#3B82F6';
    }
  };

  const getTaskTypeLabel = () => {
    switch (task.type) {
      case 'main': return '主线';
      case 'side': return '支线';
      case 'daily': return '日常';
      case 'achievement': return '成就';
      default: return '';
    }
  };

  const getTaskTypeLabelColor = () => {
    switch (task.type) {
      case 'main': return '#3B82F6';
      case 'side': return '#8B5CF6';
      case 'daily': return '#06B6D4';
      case 'achievement': return '#F59E0B';
      default: return '#3B82F6';
    }
  };

  const getStatusText = () => {
    switch (task.status) {
      case 'available': return '可接受';
      case 'in-progress': return task.progress ? `${task.progress}%` : '进行中';
      case 'completed': return '已完成';
      case 'reward': return '可领取';
      default: return '';
    }
  };

  const getStatusTextColor = () => {
    switch (task.status) {
      case 'available': return '#3B82F6';
      case 'in-progress': return '#06B6D4';
      case 'completed': return '#10B981';
      case 'reward': return '#10B981';
      default: return '#CBD5E1';
    }
  };

  const getActionButtonText = () => {
    switch (task.status) {
      case 'available': return '接受任务';
      case 'in-progress': return '查看详情';
      case 'reward': return '领取奖励';
      case 'completed': return '奖励已领取';
      default: return '';
    }
  };

  const getActionButtonColor = () => {
    switch (task.status) {
      case 'available': return '#3B82F6';
      case 'in-progress': return '#06B6D4';
      case 'reward': return '#10B981';
      default: return '#6B7280';
    }
  };

  const getActionType = (): 'accept' | 'claim' | 'view' => {
    switch (task.status) {
      case 'available': return 'accept';
      case 'reward': return 'claim';
      default: return 'view';
    }
  };

  const getCardStyle = () => {
    switch (task.status) {
      case 'available': return styles.cardAvailable;
      case 'in-progress': return styles.cardInProgress;
      case 'completed': return styles.cardCompleted;
      case 'reward': return styles.cardReward;
      default: return styles.cardAvailable;
    }
  };

  const getRewardTextColor = (type: string) => {
    switch (type) {
      case 'metal':
      case 'energy':
      case 'experience':
        return '#10B981';
      case 'tech':
        return '#8B5CF6';
      case 'item':
        return '#F59E0B';
      default:
        return '#10B981';
    }
  };

  const handleActionPress = (event: any) => {
    event.stopPropagation();
    if (task.status !== 'completed') {
      onAction(getActionType(), task.id);
    }
  };

  return (
    <TouchableOpacity style={[styles.card, getCardStyle()]} onPress={onPress} activeOpacity={0.8}>
      {/* 任务标题行 */}
      <View style={styles.titleRow}>
        <View style={styles.titleLeft}>
          <FontAwesome6 name={getTaskIcon()} size={18} color={getTaskIconColor()} />
          <Text style={styles.taskName}>{task.name}</Text>
          <View style={[styles.typeLabel, { backgroundColor: getTaskTypeLabelColor() }]}>
            <Text style={styles.typeLabelText}>{getTaskTypeLabel()}</Text>
          </View>
        </View>
        <Text style={[styles.statusText, { color: getStatusTextColor() }]}>
          {getStatusText()}
        </Text>
      </View>

      {/* 任务描述 */}
      <Text style={styles.description}>{task.description}</Text>

      {/* 任务进度 */}
      {task.objectives.length > 0 && (
        <View style={styles.progressSection}>
          {task.objectives.map((objective, index) => (
            <View key={index} style={styles.objectiveRow}>
              <Text style={styles.objectiveText}>{objective.name}</Text>
              <Text style={styles.objectiveProgress}>{objective.progress}/{objective.target}</Text>
            </View>
          ))}
          {task.progress !== undefined && (
            <View style={styles.progressBarContainer}>
              <View style={styles.progressBarBackground}>
                <LinearGradient
                  colors={['#3B82F6', '#8B5CF6']}
                  style={[styles.progressBarFill, { width: `${task.progress}%` }]}
                  start={{ x: 0, y: 0 }}
                  end={{ x: 1, y: 0 }}
                />
              </View>
            </View>
          )}
        </View>
      )}

      {/* 奖励和操作按钮 */}
      <View style={styles.bottomRow}>
        <View style={styles.rewardsContainer}>
          {task.rewards.map((reward, index) => (
            <View key={index} style={styles.rewardItem}>
              <Text style={[styles.rewardText, { color: getRewardTextColor(reward.type) }]}>
                {reward.name} +{reward.amount}
              </Text>
            </View>
          ))}
        </View>
        
        {task.status !== 'completed' ? (
          <TouchableOpacity
            style={[styles.actionButton, { backgroundColor: getActionButtonColor() }]}
            onPress={handleActionPress}
          >
            <Text style={styles.actionButtonText}>{getActionButtonText()}</Text>
          </TouchableOpacity>
        ) : (
          <Text style={styles.completedText}>奖励已领取</Text>
        )}
      </View>
    </TouchableOpacity>
  );
};

export default TaskCard;


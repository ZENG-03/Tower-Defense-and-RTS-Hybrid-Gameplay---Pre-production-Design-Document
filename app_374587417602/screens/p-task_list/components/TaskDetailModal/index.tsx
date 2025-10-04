

import React from 'react';
import { View, Text, Modal, TouchableOpacity, TouchableWithoutFeedback } from 'react-native';
import { FontAwesome6 } from '@expo/vector-icons';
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

interface TaskDetailModalProps {
  visible: boolean;
  task: Task | null;
  onClose: () => void;
}

const TaskDetailModal: React.FC<TaskDetailModalProps> = ({ visible, task, onClose }) => {
  if (!task) return null;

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

  return (
    <Modal
      visible={visible}
      transparent={true}
      animationType="fade"
      onRequestClose={onClose}
    >
      <TouchableWithoutFeedback onPress={onClose}>
        <View style={styles.overlay}>
          <TouchableWithoutFeedback>
            <View style={styles.modalContainer}>
              {/* 弹窗头部 */}
              <View style={styles.modalHeader}>
                <Text style={styles.modalTitle}>{task.name}</Text>
                <TouchableOpacity style={styles.closeButton} onPress={onClose}>
                  <FontAwesome6 name="xmark" size={16} color="#CBD5E1" />
                </TouchableOpacity>
              </View>

              {/* 弹窗内容 */}
              <View style={styles.modalBody}>
                {/* 任务描述 */}
                <View style={styles.descriptionSection}>
                  <Text style={styles.descriptionText}>{task.description}</Text>
                </View>

                {/* 任务目标 */}
                <View style={styles.objectivesSection}>
                  <Text style={styles.sectionTitle}>任务目标</Text>
                  <View style={styles.objectivesList}>
                    {task.objectives.map((objective, index) => (
                      <View key={index} style={styles.objectiveRow}>
                        <Text style={styles.objectiveName}>{objective.name}</Text>
                        <Text style={styles.objectiveProgress}>
                          {objective.progress}/{objective.target}
                        </Text>
                      </View>
                    ))}
                  </View>
                </View>

                {/* 任务奖励 */}
                <View style={styles.rewardsSection}>
                  <Text style={styles.sectionTitle}>任务奖励</Text>
                  <View style={styles.rewardsList}>
                    {task.rewards.map((reward, index) => (
                      <View key={index} style={styles.rewardItem}>
                        <Text style={[styles.rewardText, { color: getRewardTextColor(reward.type) }]}>
                          {reward.name} +{reward.amount}
                        </Text>
                      </View>
                    ))}
                  </View>
                </View>
              </View>

              {/* 弹窗操作按钮 */}
              <View style={styles.modalActions}>
                <TouchableOpacity style={styles.cancelButton} onPress={onClose}>
                  <Text style={styles.cancelButtonText}>取消</Text>
                </TouchableOpacity>
                <TouchableOpacity style={styles.confirmButton} onPress={onClose}>
                  <Text style={styles.confirmButtonText}>确认</Text>
                </TouchableOpacity>
              </View>
            </View>
          </TouchableWithoutFeedback>
        </View>
      </TouchableWithoutFeedback>
    </Modal>
  );
};

export default TaskDetailModal;


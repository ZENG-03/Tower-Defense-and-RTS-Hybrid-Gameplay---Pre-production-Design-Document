

import React from 'react';
import { View, Text, TouchableOpacity } from 'react-native';
import { FontAwesome6 } from '@expo/vector-icons';
import { LinearGradient } from 'expo-linear-gradient';
import styles from './styles';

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

interface TechDetailProps {
  tech?: TechData;
  onStartResearch: (techId: string) => void;
  onSpeedUpResearch: () => void;
}

const TechDetail: React.FC<TechDetailProps> = ({
  tech,
  onStartResearch,
  onSpeedUpResearch,
}) => {
  if (!tech) {
    return (
      <View style={styles.placeholderContainer}>
        <Text style={styles.placeholderText}>请选择一个科技</Text>
      </View>
    );
  }

  const getStatusBadge = () => {
    switch (tech.status) {
      case 'unlocked':
        return (
          <View style={styles.statusBadgeSuccess}>
            <Text style={styles.statusBadgeText}>已解锁</Text>
          </View>
        );
      case 'researching':
        return (
          <View style={styles.statusBadgeWarning}>
            <Text style={styles.statusBadgeText}>研发中</Text>
          </View>
        );
      case 'researchable':
        return (
          <View style={styles.statusBadgePrimary}>
            <Text style={styles.statusBadgeText}>可研发</Text>
          </View>
        );
      case 'locked':
        return (
          <View style={styles.statusBadgeGray}>
            <Text style={styles.statusBadgeText}>未解锁</Text>
          </View>
        );
      default:
        return null;
    }
  };

  const getStatusColor = () => {
    switch (tech.status) {
      case 'unlocked':
        return '#10B981';
      case 'researching':
        return '#F59E0B';
      case 'researchable':
        return '#3B82F6';
      case 'locked':
        return '#6B7280';
      default:
        return '#6B7280';
    }
  };

  const getActionButtons = () => {
    switch (tech.status) {
      case 'unlocked':
        return (
          <View style={styles.actionButtonsContainer}>
            <Text style={styles.unlockedText}>科技已解锁</Text>
          </View>
        );
      case 'researching':
        return (
          <View style={styles.actionButtonsContainer}>
            <TouchableOpacity
              style={styles.researchButtonDisabled}
              disabled={true}
            >
              <FontAwesome6 name="play" size={12} color="#FFFFFF" />
              <Text style={styles.researchButtonText}>研发中</Text>
            </TouchableOpacity>
            <TouchableOpacity
              style={styles.speedUpButton}
              onPress={onSpeedUpResearch}
              activeOpacity={0.7}
            >
              <FontAwesome6 name="bolt" size={12} color="#FFFFFF" />
              <Text style={styles.speedUpButtonText}>加速</Text>
            </TouchableOpacity>
          </View>
        );
      case 'researchable':
        return (
          <View style={styles.actionButtonsContainer}>
            <TouchableOpacity
              style={styles.researchButton}
              onPress={() => onStartResearch(tech.id)}
              activeOpacity={0.7}
            >
              <FontAwesome6 name="play" size={12} color="#FFFFFF" />
              <Text style={styles.researchButtonText}>开始研发</Text>
            </TouchableOpacity>
          </View>
        );
      case 'locked':
        return (
          <View style={styles.actionButtonsContainer}>
            <Text style={styles.lockedText}>前置科技未满足</Text>
          </View>
        );
      default:
        return null;
    }
  };

  const statusColor = getStatusColor();

  return (
    <View style={styles.container}>
      <LinearGradient
        colors={['rgba(59, 130, 246, 0.1)', 'rgba(139, 92, 246, 0.1)']}
        style={styles.gradient}
        start={{ x: 0, y: 0 }}
        end={{ x: 1, y: 1 }}
      >
        <View style={styles.header}>
          <View style={[styles.iconContainer, { backgroundColor: statusColor }]}>
            <FontAwesome6 name={tech.icon} size={24} color="#FFFFFF" />
          </View>
          <Text style={styles.techName}>{tech.name}</Text>
          {getStatusBadge()}
        </View>

        <View style={styles.content}>
          <View style={styles.section}>
            <Text style={styles.sectionTitle}>效果</Text>
            <Text style={styles.sectionText}>{tech.effect}</Text>
          </View>

          <View style={styles.section}>
            <Text style={styles.sectionTitle}>前置科技</Text>
            <View style={styles.prerequisitesContainer}>
              {tech.prerequisites.length > 0 ? (
                tech.prerequisites.map((prereqId, index) => (
                  <View key={index} style={styles.prerequisiteBadge}>
                    <Text style={styles.prerequisiteText}>
                      {prereqId === 'basic-energy' && '基础能源技术'}
                      {prereqId === 'basic-metal' && '基础冶金技术'}
                      {prereqId === 'basic-construction' && '基础建造技术'}
                      {prereqId === 'advanced-energy' && '高级能源技术'}
                      {prereqId === 'advanced-metal' && '高级冶金技术'}
                      {prereqId === 'military-training' && '军事训练技术'}
                      {prereqId === 'basic-defense' && '基础防御技术'}
                      {prereqId === 'nuclear-energy' && '核能技术'}
                      {prereqId === 'robotics' && '机器人技术'}
                      {prereqId === 'advanced-military' && '高级军事技术'}
                      {prereqId === 'advanced-defense' && '高级防御技术'}
                    </Text>
                  </View>
                ))
              ) : (
                <Text style={styles.noPrerequisitesText}>无前置科技</Text>
              )}
            </View>
          </View>

          <View style={styles.section}>
            <Text style={styles.sectionTitle}>研发成本</Text>
            <View style={styles.costContainer}>
              <View style={styles.costRow}>
                <Text style={styles.costLabel}>金属:</Text>
                <Text style={styles.costValue}>{tech.cost.metal.toLocaleString()}</Text>
              </View>
              <View style={styles.costRow}>
                <Text style={styles.costLabel}>能源:</Text>
                <Text style={styles.costValue}>{tech.cost.energy.toLocaleString()}</Text>
              </View>
              <View style={styles.costRow}>
                <Text style={styles.costLabel}>科技点:</Text>
                <Text style={styles.costValue}>{tech.cost.techPoints.toLocaleString()}</Text>
              </View>
              <View style={styles.costRow}>
                <Text style={styles.costLabel}>时间:</Text>
                <Text style={styles.costValue}>{tech.time}</Text>
              </View>
            </View>
          </View>

          {getActionButtons()}
        </View>
      </LinearGradient>
    </View>
  );
};

export default TechDetail;


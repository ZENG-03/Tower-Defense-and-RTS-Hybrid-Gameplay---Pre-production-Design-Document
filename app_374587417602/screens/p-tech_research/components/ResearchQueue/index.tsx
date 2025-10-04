

import React from 'react';
import { View, Text } from 'react-native';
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

interface ResearchQueueProps {
  currentResearchTech?: TechData;
}

const ResearchQueue: React.FC<ResearchQueueProps> = ({ currentResearchTech }) => {
  return (
    <View style={styles.container}>
      <LinearGradient
        colors={['rgba(59, 130, 246, 0.1)', 'rgba(139, 92, 246, 0.1)']}
        style={styles.gradient}
        start={{ x: 0, y: 0 }}
        end={{ x: 1, y: 1 }}
      >
        <Text style={styles.title}>研发队列</Text>
        <View style={styles.queueContainer}>
          {/* 第一个队列位置 */}
          <View style={styles.queueItem}>
            <View style={styles.queueItemNumberActive}>
              <Text style={styles.queueItemNumberText}>1</Text>
            </View>
            <View style={styles.queueItemContent}>
              <Text style={styles.queueItemTechName}>
                {currentResearchTech ? currentResearchTech.name : '等待中...'}
              </Text>
              <Text style={styles.queueItemTime}>
                {currentResearchTech ? '剩余: 2小时 35分钟' : '点击科技开始研发'}
              </Text>
            </View>
          </View>

          {/* 第二个队列位置 */}
          <View style={[styles.queueItem, styles.queueItemInactive]}>
            <View style={styles.queueItemNumberInactive}>
              <Text style={styles.queueItemNumberText}>2</Text>
            </View>
            <View style={styles.queueItemContent}>
              <Text style={styles.queueItemTechName}>等待中...</Text>
              <Text style={styles.queueItemTime}>点击科技开始研发</Text>
            </View>
          </View>
        </View>
      </LinearGradient>
    </View>
  );
};

export default ResearchQueue;


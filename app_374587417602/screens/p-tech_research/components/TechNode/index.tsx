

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

interface TechNodeProps {
  tech: TechData;
  isSelected: boolean;
  onPress: () => void;
}

const TechNode: React.FC<TechNodeProps> = ({ tech, isSelected, onPress }) => {
  const getNodeStyle = () => {
    switch (tech.status) {
      case 'unlocked':
        return styles.techNodeUnlocked;
      case 'researching':
        return styles.techNodeResearching;
      case 'researchable':
        return styles.techNodeResearchable;
      case 'locked':
        return styles.techNodeLocked;
      default:
        return styles.techNodeLocked;
    }
  };

  const getNodeGradientColors = (): [string, string] => {
    switch (tech.status) {
      case 'unlocked':
        return ['#10B981', '#059669'];
      case 'researching':
        return ['#F59E0B', '#D97706'];
      case 'researchable':
        return ['#3B82F6', '#1E40AF'];
      case 'locked':
        return ['#64748B', '#475569'];
      default:
        return ['#64748B', '#475569'];
    }
  };

  const getNodeOpacity = () => {
    return tech.status === 'locked' ? 0.6 : 1;
  };

  const nodeStyle = getNodeStyle();
  const gradientColors = getNodeGradientColors();
  const nodeOpacity = getNodeOpacity();

  return (
    <TouchableOpacity
      style={[styles.techNode, nodeStyle, isSelected && styles.techNodeSelected]}
      onPress={onPress}
      activeOpacity={0.7}
    >
      <LinearGradient
        colors={gradientColors}
        style={[styles.techNodeGradient, { opacity: nodeOpacity }]}
        start={{ x: 0, y: 0 }}
        end={{ x: 1, y: 1 }}
      >
        <FontAwesome6 name={tech.icon} size={20} color="#FFFFFF" style={styles.techNodeIcon} />
        <Text style={styles.techNodeText} numberOfLines={2}>
          {tech.name}
        </Text>
      </LinearGradient>
    </TouchableOpacity>
  );
};

export default TechNode;


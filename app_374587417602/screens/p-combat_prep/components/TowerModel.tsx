import React from 'react';
import { View, StyleSheet } from 'react-native';
import { LinearGradient } from 'expo-linear-gradient';

interface TowerModelProps {
  type: 'attack' | 'slow' | 'area' | 'laser';
  level: number;
}

const TowerModel: React.FC<TowerModelProps> = ({ type, level }) => {
  // 根据塔类型获取颜色
  const getTowerColors = () => {
    switch (type) {
      case 'attack':
        return ['#EF4444', '#DC2626'];
      case 'slow':
        return ['#06B6D4', '#0891B2'];
      case 'area':
        return ['#8B5CF6', '#7C3AED'];
      case 'laser':
        return ['#3B82F6', '#2563EB'];
      default:
        return ['#6B7280', '#4B5563'];
    }
  };

  // 根据等级获取大小
  const getTowerSize = () => {
    return 40 + (level - 1) * 4;
  };

  const size = getTowerSize();
  const colors = getTowerColors();

  return (
    <View style={[styles.container, { width: size, height: size }]}>
      <LinearGradient
        colors={colors}
        style={styles.towerBase}
        start={{ x: 0, y: 0 }}
        end={{ x: 1, y: 1 }}
      >
        <View style={styles.towerPlatform} />
        <View style={styles.towerStructure} />
        {level > 1 && (
          <View style={styles.towerUpgradeIndicator} />
        )}
      </LinearGradient>
    </View>
  );
};

const styles = StyleSheet.create({
  container: {
    alignItems: 'center',
    justifyContent: 'center',
  },
  towerBase: {
    width: '100%',
    height: '100%',
    borderRadius: 8,
    alignItems: 'center',
    justifyContent: 'center',
    padding: 4,
  },
  towerPlatform: {
    width: '80%',
    height: '30%',
    backgroundColor: 'rgba(255, 255, 255, 0.2)',
    borderRadius: 4,
  },
  towerStructure: {
    width: '60%',
    height: '50%',
    backgroundColor: 'rgba(255, 255, 255, 0.3)',
    borderRadius: 4,
    marginTop: 2,
  },
  towerUpgradeIndicator: {
    position: 'absolute',
    top: 2,
    right: 2,
    width: 12,
    height: 12,
    backgroundColor: '#F59E0B',
    borderRadius: 6,
  },
});

export default TowerModel;
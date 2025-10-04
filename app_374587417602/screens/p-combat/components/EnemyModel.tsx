import React from 'react';
import { View, StyleSheet } from 'react-native';
import { LinearGradient } from 'expo-linear-gradient';

interface EnemyModelProps {
  type: 'normal' | 'elite';
  health: number;
  maxHealth: number;
}

const EnemyModel: React.FC<EnemyModelProps> = ({ type, health, maxHealth }) => {
  // 根据敌人类型获取颜色
  const getEnemyColors = () => {
    return type === 'elite' 
      ? ['#F59E0B', '#D97706'] 
      : ['#EF4444', '#DC2626'];
  };

  // 根据敌人类型获取大小
  const getEnemySize = () => {
    return type === 'elite' ? 48 : 40;
  };

  const size = getEnemySize();
  const colors = getEnemyColors();
  const healthPercentage = (health / maxHealth) * 100;

  return (
    <View style={[styles.container, { width: size, height: size }]}>
      <LinearGradient
        colors={colors}
        style={styles.enemyBody}
        start={{ x: 0, y: 0 }}
        end={{ x: 1, y: 1 }}
      >
        <View style={styles.enemyHead} />
        <View style={styles.enemyTorso} />
        {type === 'elite' && (
          <View style={styles.eliteIndicator} />
        )}
      </LinearGradient>
      <View style={styles.healthBarContainer}>
        <View style={styles.healthBarBackground}>
          <View 
            style={[
              styles.healthBar, 
              { width: `${healthPercentage}%` }
            ]} 
          />
        </View>
      </View>
    </View>
  );
};

const styles = StyleSheet.create({
  container: {
    alignItems: 'center',
    justifyContent: 'center',
  },
  enemyBody: {
    width: '100%',
    height: '100%',
    borderRadius: 8,
    alignItems: 'center',
    justifyContent: 'center',
    padding: 4,
  },
  enemyHead: {
    width: '40%',
    height: '30%',
    backgroundColor: 'rgba(255, 255, 255, 0.2)',
    borderRadius: 4,
  },
  enemyTorso: {
    width: '60%',
    height: '50%',
    backgroundColor: 'rgba(255, 255, 255, 0.3)',
    borderRadius: 4,
    marginTop: 2,
  },
  eliteIndicator: {
    position: 'absolute',
    top: 2,
    right: 2,
    width: 12,
    height: 12,
    backgroundColor: '#FFFFFF',
    borderRadius: 6,
  },
  healthBarContainer: {
    position: 'absolute',
    top: -8,
    left: '50%',
    marginLeft: -16,
    width: 32,
    height: 4,
  },
  healthBarBackground: {
    width: '100%',
    height: '100%',
    backgroundColor: '#6B7280',
    borderRadius: 2,
    overflow: 'hidden',
  },
  healthBar: {
    height: '100%',
    backgroundColor: '#10B981',
    borderRadius: 2,
  },
});

export default EnemyModel;
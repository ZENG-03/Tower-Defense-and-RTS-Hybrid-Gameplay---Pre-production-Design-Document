

import React, { useState, useEffect, useRef } from 'react';
import { View, Text, TouchableOpacity, Modal, Alert, Dimensions, Platform, } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useRouter, useLocalSearchParams } from 'expo-router';
import { FontAwesome5, FontAwesome6 } from '@expo/vector-icons';
import Animated, { useSharedValue, useAnimatedStyle, withRepeat, withTiming, withSequence, interpolate, } from 'react-native-reanimated';
import styles from './styles';
import EnemyModel from './components/EnemyModel';

const { width: screenWidth, height: screenHeight } = Dimensions.get('window');

interface Tower {
  id: string;
  type: 'attack' | 'slow' | 'splash';
  level: number;
  position: { x: number; y: number };
}

interface Enemy {
  id: string;
  type: 'normal' | 'elite';
  health: number;
  maxHealth: number;
  position: { x: number; y: number };
}

interface TowerZone {
  id: string;
  position: { x: number; y: number };
}

const CombatScreen: React.FC = () => {
  const router = useRouter();
  const params = useLocalSearchParams();
  const combatAreaId = params.combatAreaId as string || 'default';

  // 战斗状态
  const [isPaused, setIsPaused] = useState(false);
  const [currentWave, setCurrentWave] = useState(3);
  const [totalWaves] = useState(10);
  const [enemiesRemaining, setEnemiesRemaining] = useState(12);
  const [baseHealth, setBaseHealth] = useState(750);
  const [maxHealth] = useState(1000);
  const [combatEnergy, setCombatEnergy] = useState(245);
  const [combatCrystal, setCombatCrystal] = useState(12);
  const [gameSpeed, setGameSpeed] = useState(1);
  const [selectedTowerType, setSelectedTowerType] = useState<'attack' | 'slow' | 'splash' | null>(null);
  const [showVictory, setShowVictory] = useState(false);
  const [showDefeat, setShowDefeat] = useState(false);

  // 游戏对象
  const [deployedTowers, setDeployedTowers] = useState<Tower[]>([
    {
      id: 'tower-attack-1',
      type: 'attack',
      level: 1,
      position: { x: 16, y: 64 },
    },
    {
      id: 'tower-slow-1',
      type: 'slow',
      level: 1,
      position: { x: screenWidth - 64, y: 128 },
    },
  ]);

  const [enemies, setEnemies] = useState<Enemy[]>([
    {
      id: 'enemy-1',
      type: 'normal',
      health: 100,
      maxHealth: 100,
      position: { x: 0, y: screenHeight / 2 - 20 },
    },
    {
      id: 'enemy-2',
      type: 'elite',
      health: 200,
      maxHealth: 200,
      position: { x: 0, y: screenHeight / 2 - 24 },
    },
  ]);

  const towerZones: TowerZone[] = [
    { id: 'left-1', position: { x: 16, y: 64 } },
    { id: 'left-2', position: { x: 16, y: 128 } },
    { id: 'left-3', position: { x: 16, y: 192 } },
    { id: 'right-1', position: { x: screenWidth - 64, y: 64 } },
    { id: 'right-2', position: { x: screenWidth - 64, y: 128 } },
    { id: 'right-3', position: { x: screenWidth - 64, y: 192 } },
  ];

  // 动画值
  const enemyMoveAnimation = useSharedValue(0);
  const towerAttackAnimation = useSharedValue(0);
  const bulletAnimation = useSharedValue(0);

  // 过滤可用的部署区域
  const availableZones = towerZones.filter(zone => 
    !deployedTowers.some(tower => 
      tower.position.x === zone.position.x && tower.position.y === zone.position.y
    )
  );

  // 敌人移动动画
  useEffect(() => {
    if (!isPaused) {
      enemyMoveAnimation.value = withRepeat(
        withTiming(1, { duration: 3000 / gameSpeed }),
        -1,
        false
      );
    }
  }, [isPaused, gameSpeed]);

  // 塔攻击动画
  useEffect(() => {
    if (!isPaused) {
      towerAttackAnimation.value = withRepeat(
        withSequence(
          withTiming(1, { duration: 750 }),
          withTiming(0, { duration: 750 })
        ),
        -1,
        false
      );
    }
  }, [isPaused]);

  // 模拟攻击
  useEffect(() => {
    if (!isPaused) {
      const attackInterval = setInterval(() => {
        if (enemies.length > 0) {
          // 创建子弹动画
          bulletAnimation.value = withSequence(
            withTiming(1, { duration: 500 }),
            withTiming(0, { duration: 0 })
          );

          // 减少敌人生命值
          setEnemies(prevEnemies => {
            if (prevEnemies.length === 0) return [];
            
            const randomIndex = Math.floor(Math.random() * prevEnemies.length);
            const updatedEnemies = [...prevEnemies];
            const targetEnemy = updatedEnemies[randomIndex];
            
            const newHealth = Math.max(0, targetEnemy.health - 20);
            targetEnemy.health = newHealth;
            
            if (newHealth <= 0) {
              // 敌人死亡
              updatedEnemies.splice(randomIndex, 1);
              setEnemiesRemaining(prev => prev - 1);
              setCombatEnergy(prev => prev + 15);
              if (Math.random() < 0.3) {
                setCombatCrystal(prev => prev + 1);
              }
              
              // 检查胜利条件
              if (updatedEnemies.length === 0 && currentWave >= totalWaves) {
                setTimeout(() => {
                  setShowVictory(true);
                }, 1000);
              }
            }
            
            return updatedEnemies;
          });
        }
      }, 2000);

      return () => clearInterval(attackInterval);
    }
  }, [isPaused, enemies.length, currentWave, totalWaves]);

  // 敌人到达基地
  useEffect(() => {
    if (!isPaused) {
      const baseCheckInterval = setInterval(() => {
        setEnemies(prevEnemies => {
          const enemiesReachedBase = prevEnemies.filter(enemy => 
            enemy.position.x >= screenWidth - 100
          );
          
          if (enemiesReachedBase.length > 0) {
            const damage = enemiesReachedBase.reduce((total, enemy) => {
              return total + (enemy.type === 'normal' ? 100 : 200);
            }, 0);
            
            setBaseHealth(prev => {
              const newHealth = prev - damage;
              if (newHealth <= 0) {
                setShowDefeat(true);
                return 0;
              }
              return newHealth;
            });
            
            return prevEnemies.filter(enemy => 
              enemy.position.x < screenWidth - 100
            );
          }
          
          return prevEnemies;
        });
      }, 1000);

      return () => clearInterval(baseCheckInterval);
    }
  }, [isPaused]);

  // 敌人动画样式
  const enemyAnimatedStyle = useAnimatedStyle(() => {
    const translateX = interpolate(
      enemyMoveAnimation.value,
      [0, 1],
      [-100, screenWidth + 100]
    );
    
    const opacity = interpolate(
      enemyMoveAnimation.value,
      [0, 0.1, 0.9, 1],
      [0, 1, 1, 0]
    );

    return {
      transform: [{ translateX }],
      opacity,
    };
  });

  // 塔攻击动画样式
  const towerAttackAnimatedStyle = useAnimatedStyle(() => {
    const scale = interpolate(
      towerAttackAnimation.value,
      [0, 0.5, 1],
      [1, 1.05, 1]
    );

    return {
      transform: [{ scale }],
    };
  });

  // 子弹动画样式
  const bulletAnimatedStyle = useAnimatedStyle(() => {
    const translateX = interpolate(
      bulletAnimation.value,
      [0, 1],
      [0, 100]
    );

    return {
      transform: [{ translateX }],
    };
  });

  // 处理暂停
  const handlePause = () => {
    setIsPaused(true);
  };

  // 处理继续
  const handleResume = () => {
    setIsPaused(false);
  };

  // 处理重新开始
  const handleRestart = () => {
    setCurrentWave(1);
    setEnemiesRemaining(20);
    setBaseHealth(maxHealth);
    setCombatEnergy(100);
    setCombatCrystal(5);
    setIsPaused(false);
  };

  // 处理退出
  const handleExit = () => {
    router.push('/p-combat_prep?combatAreaId=' + combatAreaId);
  };

  // 处理加速
  const handleSpeedUp = () => {
    setGameSpeed(prev => prev === 1 ? 2 : 1);
  };

  // 处理塔选择
  const handleTowerSelect = (type: 'attack' | 'slow' | 'splash') => {
    setSelectedTowerType(prev => prev === type ? null : type);
  };

  // 处理塔部署
  const handleTowerDeploy = (zoneId: string) => {
    if (!selectedTowerType) {
      Alert.alert('提示', '请先选择防御塔类型');
      return;
    }

    const zone = towerZones.find(z => z.id === zoneId);
    if (!zone) return;

    const towerCosts = { attack: 50, slow: 75, splash: 100 };
    const cost = towerCosts[selectedTowerType];

    if (combatEnergy < cost) {
      Alert.alert('提示', '能量不足！');
      return;
    }

    // 部署塔
    const newTower: Tower = {
      id: `tower-${selectedTowerType}-${Date.now()}`,
      type: selectedTowerType,
      level: 1,
      position: zone.position,
    };

    setDeployedTowers(prev => [...prev, newTower]);
    setCombatEnergy(prev => prev - cost);
    setSelectedTowerType(null);
  };

  // 处理塔升级
  const handleTowerUpgrade = (towerId: string) => {
    const tower = deployedTowers.find(t => t.id === towerId);
    if (!tower) return;

    const upgradeCost = tower.level * 75;
    if (combatEnergy < upgradeCost) {
      Alert.alert('提示', '能量不足，无法升级！');
      return;
    }

    Alert.alert(
      '升级确认',
      `升级${getTowerName(tower.type)}到Lv.${tower.level + 1}？消耗${upgradeCost}能量`,
      [
        { text: '取消', style: 'cancel' },
        {
          text: '确认',
          onPress: () => {
            setDeployedTowers(prev =>
              prev.map(t =>
                t.id === towerId
                  ? { ...t, level: t.level + 1 }
                  : t
              )
            );
            setCombatEnergy(prev => prev - upgradeCost);
          },
        },
      ]
    );
  };

  // 处理胜利继续
  const handleVictoryContinue = () => {
    router.push('/p-main_base');
  };

  // 处理失败重试
  const handleDefeatRetry = () => {
    setShowDefeat(false);
    handleRestart();
  };

  // 处理失败返回
  const handleDefeatBack = () => {
    router.push('/p-combat_prep?combatAreaId=' + combatAreaId);
  };

  // 获取塔名称
  const getTowerName = (type: string): string => {
    const names = { attack: '攻击塔', slow: '减速塔', splash: '范围塔' };
    return names[type as keyof typeof names] || '未知塔';
  };

  // 获取塔图标
  const getTowerIcon = (type: string): string => {
    const icons = { attack: 'crosshairs', slow: 'snowflake', splash: 'bomb' };
    return icons[type as keyof typeof icons] || 'question';
  };

  // 获取塔颜色
  const getTowerColor = (type: string): string => {
    const colors = { attack: '#10B981', slow: '#06B6D4', splash: '#EF4444' };
    return colors[type as keyof typeof colors] || '#6B7280';
  };

  // 获取敌人图标
  const getEnemyIcon = (type: string): string => {
    return type === 'elite' ? 'dragon' : 'skull';
  };

  // 获取敌人颜色
  const getEnemyColor = (type: string): string => {
    return type === 'elite' ? '#F59E0B' : '#EF4444';
  };

  const healthPercentage = (baseHealth / maxHealth) * 100;

  return (
    <SafeAreaView style={styles.container}>
      {/* 顶部状态栏 */}
      <View style={styles.header}>
        <View style={styles.waveInfo}>
          <View style={styles.waveItem}>
            <Text style={styles.waveLabel}>当前波次</Text>
            <Text style={styles.waveValue}>{currentWave}/{totalWaves}</Text>
          </View>
          <View style={styles.waveItem}>
            <Text style={styles.waveLabel}>剩余敌人</Text>
            <Text style={styles.enemiesValue}>{enemiesRemaining}</Text>
          </View>
        </View>

        <View style={styles.baseHealth}>
          <Text style={styles.waveLabel}>基地生命</Text>
          <View style={styles.healthContainer}>
            <View style={styles.healthBarBackground}>
              <View 
                style={[
                  styles.healthBar, 
                  { width: `${healthPercentage}%` }
                ]} 
              />
            </View>
            <Text style={styles.healthText}>{baseHealth}/{maxHealth}</Text>
          </View>
        </View>

        <TouchableOpacity style={styles.pauseButton} onPress={handlePause}>
          <FontAwesome6 name="pause" size={16} color="#F8FAFC" />
        </TouchableOpacity>
      </View>

      {/* 战斗场景 */}
      <View style={styles.battlefield}>
        {/* 战斗背景 */}
        <View style={styles.battlefieldBackground}>
          <View style={styles.terrainDecoration1} />
          <View style={styles.terrainDecoration2} />
          <View style={styles.terrainDecoration3} />
          <View style={styles.terrainDecoration4} />
        </View>

        {/* 敌人进攻路径 */}
        <View style={styles.enemyPath}>
          <View style={styles.enemyPathGradient} />
        </View>

        {/* 部署区域 */}
        {availableZones.map(zone => (
          <TouchableOpacity
            key={zone.id}
            style={[
              styles.towerZone,
              {
                left: zone.position.x,
                top: zone.position.y,
              },
            ]}
            onPress={() => handleTowerDeploy(zone.id)}
          />
        ))}

        {/* 已部署的塔 */}
        {deployedTowers.map(tower => (
          <Animated.View
            key={tower.id}
            style={[
              styles.deployedTower,
              {
                left: tower.position.x,
                top: tower.position.y,
                backgroundColor: getTowerColor(tower.type),
              },
              towerAttackAnimatedStyle,
            ]}
          >
            <TouchableOpacity
              style={styles.towerTouchable}
              onPress={() => handleTowerUpgrade(tower.id)}
            >
              <FontAwesome6 
                name={getTowerIcon(tower.type)} 
                size={18} 
                color="#FFFFFF" 
              />
            </TouchableOpacity>
            <View 
              style={[
                styles.towerRangeIndicator,
                { backgroundColor: getTowerColor(tower.type) }
              ]} 
            />
          </Animated.View>
        ))}

        {/* 敌人 */}
        {enemies.map((enemy, index) => (
          <Animated.View
            key={enemy.id}
            style={[
              styles.enemy,
              {
                top: enemy.position.y,
                backgroundColor: getEnemyColor(enemy.type),
                width: enemy.type === 'elite' ? 48 : 40,
                height: enemy.type === 'elite' ? 48 : 40,
              },
              enemyAnimatedStyle,
            ]}
          >
            <FontAwesome6 
              name={getEnemyIcon(enemy.type)} 
              size={enemy.type === 'elite' ? 18 : 14} 
              color="#FFFFFF" 
            />
            <View style={styles.enemyHealthContainer}>
              <View style={styles.enemyHealthBarBackground}>
                <View 
                  style={[
                    styles.enemyHealthBar,
                    { width: `${(enemy.health / enemy.maxHealth) * 100}%` }
                  ]} 
                />
              </View>
            </View>
          </Animated.View>
        ))}

        {/* 基地 */}
        <View style={styles.base}>
          <FontAwesome6 name="fort-awesome" size={24} color="#FFFFFF" />
        </View>

        {/* 子弹 */}
        {bulletAnimation.value > 0 && (
          <Animated.View
            key={enemy.id}
            style={[
              styles.enemy,
              {
                top: enemy.position.y,
              },
              enemyAnimatedStyle,
            ]}
          >
            <EnemyModel 
              type={enemy.type} 
              health={enemy.health} 
              maxHealth={enemy.maxHealth} 
            />
          </Animated.View>
              styles.shortcutButton,
              styles.attackTowerButton,
              selectedTowerType === 'attack' && styles.selectedShortcut,
            ]}
            onPress={() => handleTowerSelect('attack')}
          >
            <FontAwesome6 name="crosshairs" size={16} color="#FFFFFF" />
            <View style={styles.costIndicator}>
              <Text style={styles.costText}>50</Text>
            </View>
          </TouchableOpacity>

          <TouchableOpacity
            style={[
              styles.shortcutButton,
              styles.slowTowerButton,
              selectedTowerType === 'slow' && styles.selectedShortcut,
            ]}
            onPress={() => handleTowerSelect('slow')}
          >
            <FontAwesome6 name="snowflake" size={16} color="#FFFFFF" />
            <View style={styles.costIndicator}>
              <Text style={styles.costText}>75</Text>
            </View>
          </TouchableOpacity>

          <TouchableOpacity
            style={[
              styles.shortcutButton,
              styles.splashTowerButton,
              selectedTowerType === 'splash' && styles.selectedShortcut,
            ]}
            onPress={() => handleTowerSelect('splash')}
          >
            <FontAwesome6 name="bomb" size={16} color="#FFFFFF" />
            <View style={styles.costIndicator}>
              <Text style={styles.costText}>100</Text>
            </View>
          </TouchableOpacity>
        </View>

        <TouchableOpacity style={styles.speedButton} onPress={handleSpeedUp}>
          <FontAwesome5 name="tachometer-alt" size={16} color="#FFFFFF" />
          <View style={styles.speedIndicator}>
            <Text style={styles.speedText}>{gameSpeed}x</Text>
          </View>
        </TouchableOpacity>
      </View>

      {/* 暂停菜单 */}
      <Modal
        visible={isPaused}
        transparent={true}
        animationType="fade"
        onRequestClose={handleResume}
      >
        <View style={styles.modalOverlay}>
          <View style={styles.modalContent}>
            <Text style={styles.modalTitle}>战斗暂停</Text>
            <View style={styles.modalButtons}>
              <TouchableOpacity style={styles.resumeButton} onPress={handleResume}>
                <FontAwesome6 name="play" size={16} color="#FFFFFF" />
                <Text style={styles.modalButtonText}>继续战斗</Text>
              </TouchableOpacity>
              <TouchableOpacity style={styles.restartButton} onPress={handleRestart}>
                <FontAwesome5 name="redo" size={16} color="#FFFFFF" />
                <Text style={styles.modalButtonText}>重新开始</Text>
              </TouchableOpacity>
              <TouchableOpacity style={styles.exitButton} onPress={handleExit}>
                <FontAwesome5 name="sign-out-alt" size={16} color="#FFFFFF" />
                <Text style={styles.modalButtonText}>退出战斗</Text>
              </TouchableOpacity>
            </View>
          </View>
        </View>
      </Modal>

      {/* 胜利弹窗 */}
      <Modal
        visible={showVictory}
        transparent={true}
        animationType="fade"
      >
        <View style={styles.modalOverlay}>
          <View style={styles.modalContent}>
            <FontAwesome6 name="trophy" size={60} color="#F59E0B" style={styles.victoryIcon} />
            <Text style={styles.modalTitle}>战斗胜利！</Text>
            <Text style={styles.victorySubtitle}>恭喜您成功抵御了所有敌人的进攻</Text>
            
            <View style={styles.rewardContainer}>
              <Text style={styles.rewardLabel}>获得奖励</Text>
              <View style={styles.rewardGrid}>
                <View style={styles.rewardItem}>
                  <FontAwesome6 name="coins" size={18} color="#F59E0B" />
                  <Text style={styles.rewardValue}>+500</Text>
                  <Text style={styles.rewardName}>金属</Text>
                </View>
                <View style={styles.rewardItem}>
                  <FontAwesome6 name="bolt" size={18} color="#06B6D4" />
                  <Text style={styles.rewardValue}>+300</Text>
                  <Text style={styles.rewardName}>能源</Text>
                </View>
                <View style={styles.rewardItem}>
                  <FontAwesome6 name="gem" size={18} color="#8B5CF6" />
                  <Text style={styles.rewardValue}>+10</Text>
                  <Text style={styles.rewardName}>水晶</Text>
                </View>
              </View>
            </View>
            
            <TouchableOpacity style={styles.continueButton} onPress={handleVictoryContinue}>
              <FontAwesome5 name="home" size={16} color="#FFFFFF" />
              <Text style={styles.modalButtonText}>返回基地</Text>
            </TouchableOpacity>
          </View>
        </View>
      </Modal>

      {/* 失败弹窗 */}
      <Modal
        visible={showDefeat}
        transparent={true}
        animationType="fade"
      >
        <View style={styles.modalOverlay}>
          <View style={styles.modalContent}>
            <FontAwesome6 name="skull-crossbones" size={60} color="#EF4444" style={styles.defeatIcon} />
            <Text style={styles.modalTitle}>战斗失败</Text>
            <Text style={styles.defeatSubtitle}>基地被敌人摧毁，重新挑战吧</Text>
            
            <View style={styles.modalButtons}>
              <TouchableOpacity style={styles.retryButton} onPress={handleDefeatRetry}>
                <FontAwesome5 name="redo" size={16} color="#FFFFFF" />
                <Text style={styles.modalButtonText}>重新挑战</Text>
              </TouchableOpacity>
              <TouchableOpacity style={styles.backButton} onPress={handleDefeatBack}>
                <FontAwesome5 name="sign-out-alt" size={16} color="#FFFFFF" />
                <Text style={styles.modalButtonText}>退出战斗</Text>
              </TouchableOpacity>
            </View>
          </View>
        </View>
      </Modal>
    </SafeAreaView>
  );
};

export default CombatScreen;


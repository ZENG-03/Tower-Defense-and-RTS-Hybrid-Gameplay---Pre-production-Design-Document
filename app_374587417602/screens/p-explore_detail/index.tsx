import React, { useState, useRef, useEffect } from 'react';
import { View, Text, TouchableOpacity, Modal, Alert, Dimensions, PanResponder, } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useRouter, useLocalSearchParams } from 'expo-router';
import { FontAwesome6 } from '@expo/vector-icons';
import { LinearGradient } from 'expo-linear-gradient';
import Animated, { useSharedValue, useAnimatedStyle, withRepeat, withTiming, withSequence, } from 'react-native-reanimated';

import TerrainGrid from './components/TerrainGrid';
import InteractionPoint from './components/InteractionPoint';
import Joystick from './components/Joystick';
import CollectionPopup from './components/CollectionPopup';
import EventPopup from './components/EventPopup';
import InteractionHint from './components/InteractionHint';
import styles from './styles';
import MapModel from './components/MapModel';
import worldDescriptor from '../../data/world_example_descriptor.json';
import expeditionsService from '../../services/expeditions';

const { width: screenWidth, height: screenHeight } = Dimensions.get('window');

interface RegionData {
  name: string;
  exploration: number;
  coords: string;
}

interface InteractionPointData {
  id: string;
  type: 'npc' | 'resource' | 'event';
  x: number;
  y: number;
  icon: string;
  label: string;
  color: string;
}

const ExploreDetailScreen: React.FC = () => {
  const router = useRouter();
  const params = useLocalSearchParams();
  const nodeIdParam = (params.nodeId as string) || (params.regionId as string) || null;

  // 状态管理
  const [regionData, setRegionData] = useState<RegionData>({
    name: '翡翠森林',
    exploration: 68,
    coords: '(12, 8)'
  });
  
  const [isCollectionPopupVisible, setIsCollectionPopupVisible] = useState(false);
  const [isEventPopupVisible, setIsEventPopupVisible] = useState(false);
  const [isInteractionHintVisible, setIsInteractionHintVisible] = useState(false);
  const [interactionHintMessage, setInteractionHintMessage] = useState('');
  const [currentEventData, setCurrentEventData] = useState<any>(null);
  const [currentCollectionData, setCurrentCollectionData] = useState<any>(null);
  const [selectedNode, setSelectedNode] = useState<any>(null);
  const [activeExpedition, setActiveExpedition] = useState<any>(null);
  const [countdownSec, setCountdownSec] = useState<number | null>(null);

  // 动画值
  const playerPulseScale = useSharedValue(1);
  
  // 交互点数据
  const interactionPoints: InteractionPointData[] = [
    {
      id: 'elder',
      type: 'npc',
      x: 128,
      y: 80,
      icon: 'user-tie',
      label: '森林长老',
      color: '#8B5CF6'
    },
    {
      id: 'wood',
      type: 'resource',
      x: screenWidth - 96,
      y: 128,
      icon: 'tree',
      label: '木材资源',
      color: '#10B981'
    },
    {
      id: 'metal',
      type: 'resource',
      x: 80,
      y: screenHeight - 200,
      icon: 'mountain',
      label: '金属矿脉',
      color: '#06B6D4'
    },
    {
      id: 'mystery',
      type: 'event',
      x: screenWidth - 128,
      y: 192,
      icon: 'question',
      label: '神秘事件',
      color: '#F59E0B'
    }
  ];

  // 玩家脉冲动画
  React.useEffect(() => {
    playerPulseScale.value = withRepeat(
      withSequence(
        withTiming(1.1, { duration: 1000 }),
        withTiming(1, { duration: 1000 })
      ),
      -1,
      false
    );
  }, []);

  // 页面加载提示
  React.useEffect(() => {
    const timer = setTimeout(() => {
      showInteractionHint('点击地图上的图标进行交互');
    }, 1000);
    
    return () => clearTimeout(timer);
  }, []);

  // load node info from local world descriptor if nodeId param provided
  useEffect(() => {
    if (!nodeIdParam) return;
    const nodes = (worldDescriptor as any).nodes || [];
    const node = nodes.find((n: any) => n.nodeId === nodeIdParam || n.nodeId === nodeIdParam.replace('%20',' '));
    if (node) {
      // map node to interaction points and selectedNode
      setSelectedNode(node);
      // if resource node, configure collection point
      if (node.nodeType && node.nodeType.toLowerCase() === 'resource') {
        setCurrentCollectionData({ resourceId: node.nodeId, resourceName: Object.keys(node.resourceYield || {})[0] || '资源', icon: 'mountain', color: '#06B6D4', node });
      }
    }
  }, [nodeIdParam]);

  // check expeditions and maintain countdown
  useEffect(() => {
    let timer: any = null;
    const tick = async () => {
      const all = await expeditionsService.getAllExpeditions();
      const ongoing = all.find(e => e.status === 'ongoing');
      if (ongoing) {
        setActiveExpedition(ongoing);
        const sec = Math.max(0, Math.ceil((ongoing.endAt - Date.now()) / 1000));
        setCountdownSec(sec);
        if (sec <= 0) {
          await expeditionsService.completeExpedition(ongoing.id, { reward: 'sample' });
          setActiveExpedition(null);
          setCountdownSec(null);
        }
      } else {
        setActiveExpedition(null);
        setCountdownSec(null);
      }
    };
    tick();
    timer = setInterval(tick, 1000);
    return () => clearInterval(timer);
  }, []);

  // 玩家脉冲动画样式
  const playerAnimatedStyle = useAnimatedStyle(() => {
    return {
      transform: [{ scale: playerPulseScale.value }],
    };
  });

  // 处理返回按钮
  const handleBackPress = () => {
    if (router.canGoBack()) {
      router.back();
    } else {
      router.push('/p-world_map');
    }
  };

  // 处理返回基地
  const handleReturnBase = () => {
    router.push('/p-main_base');
  };

  // 处理背包快捷按钮
  const handleBackpackPress = () => {
    router.push('/p-inventory');
  };

  // 处理技能按钮
  const handleSkillsPress = () => {
    Alert.alert('提示', '技能系统暂未实现');
  };

  // 处理扫描区域
  const handleScanArea = () => {
    showInteractionHint('扫描完成，发现3个兴趣点');
  };

  // 处理NPC交互
  const handleNPCInteraction = (npcId: string) => {
    router.push(`/p-npc_interact?npcId=${npcId}`);
  };

  // 处理资源采集
  const handleResourceCollection = (resourceId: string, resourceName: string, icon: string, color: string) => {
    setCurrentCollectionData({
      resourceId,
      resourceName,
      icon,
      color
    });
    setIsCollectionPopupVisible(true);
  };

  const handleDispatchExpedition = async (nodeId: string) => {
    // check concurrency before attempting dispatch
    try {
      const all = await expeditionsService.getAllExpeditions();
      const ongoingCount = all.filter(e => e.status === 'ongoing').length;
      const maxConcurrent = typeof (expeditionsService as any).getMaxConcurrentExpeditions === 'function'
        ? (expeditionsService as any).getMaxConcurrentExpeditions()
        : 3;
      if (ongoingCount >= maxConcurrent) {
        Alert.alert('无法派遣', `当前正在进行的探险已达上限 (${maxConcurrent})，请稍后再试。`);
        return;
      }

      // simple prototype: 30 seconds expedition
      const exp = await expeditionsService.createExpedition(nodeId, 30);
      setActiveExpedition(exp);
      setCountdownSec(Math.ceil((exp.endAt - Date.now()) / 1000));
      showInteractionHint('探险队已派遣，倒计时开始');
    } catch (e) {
      console.warn('dispatch failed', e);
      Alert.alert('派遣失败', e instanceof Error ? e.message : '无法派遣探险队');
    }
  };

  // 处理事件触发
  const handleEventTrigger = (eventId: string) => {
    const eventData = {
      'mystery': {
        title: '神秘祭坛',
        description: '你发现了一个古老的祭坛，上面刻着奇怪的符文。是否要进行调查？'
      }
    };
    
    setCurrentEventData(eventData[eventId as keyof typeof eventData] || eventData['mystery']);
    setIsEventPopupVisible(true);
  };

  // 处理事件确认
  const handleEventConfirm = () => {
    setIsEventPopupVisible(false);
    showInteractionHint('你获得了神秘奖励！');
  };

  // 处理事件取消
  const handleEventCancel = () => {
    setIsEventPopupVisible(false);
  };

  // 显示交互提示
  const showInteractionHint = (message: string) => {
    setInteractionHintMessage(message);
    setIsInteractionHintVisible(true);
    
    setTimeout(() => {
      setIsInteractionHintVisible(false);
    }, 3000);
  };

  // 处理摇杆移动
  const handleJoystickMove = (deltaX: number, deltaY: number) => {
    // 这里可以添加玩家位置更新的逻辑
    console.log('玩家移动中...', deltaX, deltaY);
  };

  return (
    <SafeAreaView style={styles.container}>
      {/* 顶部导航栏 */}
      <LinearGradient
        colors={['rgba(59, 130, 246, 0.1)', 'rgba(139, 92, 246, 0.1)']}
        style={styles.header}
      >
        <View style={styles.headerContent}>
          {/* 返回按钮和区域名称 */}
          <View style={styles.headerLeft}>
            <TouchableOpacity
              style={styles.backButton}
              onPress={handleBackPress}
              activeOpacity={0.7}
            >
              <FontAwesome6 name="arrow-left" size={18} color="#F8FAFC" />
            </TouchableOpacity>
            <View style={styles.regionInfo}>
              <Text style={styles.regionName}>{regionData.name}</Text>
              <Text style={styles.playerCoords}>坐标: {regionData.coords}</Text>
            </View>
          </View>
          
          {/* 探索状态 */}
          <View style={styles.explorationStatus}>
            <Text style={styles.explorationLabel}>探索度</Text>
            <Text style={styles.explorationValue}>{regionData.exploration}%</Text>
          </View>
        </View>
      </LinearGradient>

      {/* 探索场景区域 */}
      <View style={styles.explorationScene}>
        {/* 场景背景 */}
        <LinearGradient
          colors={['#059669', '#10B981', '#06B6D4']}
          style={styles.sceneBackground}
        >
          {/* 地图模型 */}
          <MapModel exploration={regionData.exploration} />
          
          {/* 交互点标记 */}
          {interactionPoints.map((point) => (
            <InteractionPoint
              key={point.id}
              data={point}
              onNPCInteraction={handleNPCInteraction}
              onResourceCollection={handleResourceCollection}
              onEventTrigger={handleEventTrigger}
            />
          ))}
          {/* 如果通过 nodeId 跳转并且找到 selectedNode，渲染一个快速派遣按钮 */}
          {selectedNode && (
            <View style={{ position: 'absolute', right: 20, top: 20 }}>
              <TouchableOpacity
                style={{ backgroundColor: '#1D4ED8', padding: 10, borderRadius: 8 }}
                onPress={() => handleDispatchExpedition(selectedNode.nodeId)}
              >
                <Text style={{ color: '#fff' }}>派遣探险队至 {selectedNode.nodeId}</Text>
              </TouchableOpacity>
            </View>
          )}

          {/* 显示进行中的探险倒计时 */}
          {activeExpedition && countdownSec !== null && (
            <View style={{ position: 'absolute', left: 20, top: 20, backgroundColor: 'rgba(0,0,0,0.5)', padding: 8, borderRadius: 6 }}>
              <Text style={{ color: '#fff' }}>探险中: {activeExpedition.nodeId}</Text>
              <Text style={{ color: '#fff' }}>剩余: {countdownSec}s</Text>
            </View>
          )}

          {/* 玩家位置 */}
          <Animated.View style={[styles.playerPosition, playerAnimatedStyle]}>
            <LinearGradient
              colors={['#3B82F6', '#1D4ED8']}
              style={styles.playerIcon}
            >
              <FontAwesome6 name="user" size={20} color="#FFFFFF" />
            </LinearGradient>
            <View style={styles.playerLabel}>
              <Text style={styles.playerLabelText}>指挥官</Text>
            </View>
          </Animated.View>
        </LinearGradient>
      </View>

      {/* 底部操作区 */}
      <LinearGradient
        colors={['rgba(15, 23, 42, 0.95)', 'rgba(30, 41, 59, 0.95)']}
        style={styles.bottomControls}
      >
        <View style={styles.controlsContainer}>
          {/* 移动摇杆 */}
          <Joystick onMove={handleJoystickMove} />
          
          {/* 快捷操作按钮 */}
          <View style={styles.actionButtons}>
            <TouchableOpacity
              style={[styles.actionButton, styles.backpackButton]}
              onPress={handleBackpackPress}
              activeOpacity={0.7}
            >
              <FontAwesome6 name="suitcase" size={18} color="#FFFFFF" />
            </TouchableOpacity>
            <TouchableOpacity
              style={[styles.actionButton, styles.skillsButton]}
              onPress={handleSkillsPress}
              activeOpacity={0.7}
            >
              <FontAwesome6 name="wand-magic-sparkles" size={18} color="#FFFFFF" />
            </TouchableOpacity>
            <TouchableOpacity
              style={[styles.actionButton, styles.scanButton]}
              onPress={handleScanArea}
              activeOpacity={0.7}
            >
              <FontAwesome6 name="magnifying-glass" size={18} color="#FFFFFF" />
            </TouchableOpacity>
          </View>
          
          {/* 返回基地按钮 */}
          <TouchableOpacity
            style={styles.returnBaseButton}
            onPress={handleReturnBase}
            activeOpacity={0.7}
          >
            <FontAwesome6 name="house" size={16} color="#FFFFFF" />
            <Text style={styles.returnBaseText}>返回基地</Text>
          </TouchableOpacity>
        </View>
      </LinearGradient>

      {/* 资源采集进度弹窗 */}
      <CollectionPopup
        visible={isCollectionPopupVisible}
        data={currentCollectionData}
        onClose={() => setIsCollectionPopupVisible(false)}
      />

      {/* 事件处理弹窗 */}
      <EventPopup
        visible={isEventPopupVisible}
        data={currentEventData}
        onConfirm={handleEventConfirm}
        onCancel={handleEventCancel}
      />

      {/* 信息提示框 */}
      <InteractionHint
        visible={isInteractionHintVisible}
        message={interactionHintMessage}
        onClose={() => setIsInteractionHintVisible(false)}
      />

      {/* 若 selectedNode 为 resource，也提供派遣按钮于底部 */}
      {selectedNode && selectedNode.nodeType && selectedNode.nodeType.toLowerCase() === 'resource' && (
        <View style={{ position: 'absolute', bottom: 120, left: 20 }}>
          <TouchableOpacity
            style={{ backgroundColor: '#059669', padding: 10, borderRadius: 8 }}
            onPress={() => handleDispatchExpedition(selectedNode.nodeId)}
          >
            <Text style={{ color: '#fff' }}>派遣采集队（30s）</Text>
          </TouchableOpacity>
        </View>
      )}
    </SafeAreaView>
  );
};

export default ExploreDetailScreen;

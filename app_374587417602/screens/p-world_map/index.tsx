import React, { useState, useEffect } from 'react';
import { View, Text, TouchableOpacity, Modal, ScrollView, Dimensions, Alert, } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useRouter } from 'expo-router';
import { FontAwesome6 } from '@expo/vector-icons';
import { LinearGradient } from 'expo-linear-gradient';
import Animated, { useSharedValue, useAnimatedStyle, withSpring, } from 'react-native-reanimated';
import { GestureDetector, Gesture } from 'react-native-gesture-handler';
import styles from './styles';
import worldApi from '../../services/worldApi';
import configService from '../../services/configService';

const { width: screenWidth, height: screenHeight } = Dimensions.get('window');

interface RegionData {
  id: string;
  name: string;
  type: string;
  icon: string;
  description: string;
  explored: boolean;
  pois: Array<{
    type: string;
    id: string;
    name: string;
    icon: string;
  }>;
  position: {
    top: string;
    left: string;
    width: string;
    height: string;
  };
}

interface POIData {
  id: string;
  type: string;
  name: string;
  icon: string;
  difficulty?: number;
  position: {
    top: string;
    left: string;
  };
  size?: number;
}

const WorldMapScreen = () => {
  const router = useRouter();
  const [selectedRegion, setSelectedRegion] = useState<string | null>(null);
  const [selectedLocation, setSelectedLocation] = useState<string | null>(null);
  const [isRegionInfoVisible, setIsRegionInfoVisible] = useState(false);
  const [isQuickTravelVisible, setIsQuickTravelVisible] = useState(false);
  const [mapScale, setMapScale] = useState(1);

  const translateX = useSharedValue(0);
  const translateY = useSharedValue(0);

  const [regionData, setRegionData] = useState<RegionData[]>([]);
  const [poiData, setPoiData] = useState<POIData[]>([]);

  const [useRemote, setUseRemote] = useState<boolean>(false);

  // filter toggles for POI types
  const [visibleTypes, setVisibleTypes] = useState<Record<string, boolean>>({ resource: true, npc: true, event: true, enemy: true, hidden: false });

  useEffect(() => {
    let mounted = true;
    const load = async () => {
      // load config to determine useRemote
      const cfg = await configService.loadConfig();
      setUseRemote(!!cfg.useRemote);
      const world = await worldApi.loadWorld('demo', cfg.useRemote);
      if (!mounted) return;
      // build simple region list from world.regions
      const regions = (world.regions || []).map((r: any) => ({
        id: r.regionId,
        name: r.name,
        type: 'region',
        icon: 'map',
        description: '',
        explored: true,
        pois: [],
        position: { top: '10%', left: '10%', width: '120px', height: '80px' }
      }));
      setRegionData(regions);

      // map nodes to POI positions using node.position
      const nodes = (world.nodes || []);
      // find max coords to normalize
      let maxX = 1, maxY = 1;
      for (const n of nodes) {
        if (n.position?.x && n.position.x > maxX) maxX = n.position.x;
        if (n.position?.y && n.position.y > maxY) maxY = n.position.y;
      }

      const pois = nodes.map((n: any) => {
        const normX = Math.min(100, Math.max(0, Math.round((n.position?.x || 0) / maxX * 100)));
        const normY = Math.min(100, Math.max(0, Math.round((n.position?.y || 0) / maxY * 100)));
        const difficulty = Number(n.difficulty) || 1;
        const size = Math.min(36, 12 + difficulty * 4);

        return {
          id: n.nodeId,
          type: (n.nodeType || 'resource').toLowerCase(),
          name: n.nodeId,
          icon: getPOIIcon((n.nodeType || 'resource').toLowerCase()),
          difficulty,
          position: { left: `${Math.max(1, normX - 1)}%`, top: `${Math.max(1, normY - 1)}%` },
          size,
        } as POIData;
      });
      setPoiData(pois);
    };
    load();
    return () => { mounted = false; };
  }, []);

  const panGesture = Gesture.Pan()
    .onUpdate((event) => {
      translateX.value = event.translationX;
      translateY.value = event.translationY;
    })
    .onEnd(() => {
      translateX.value = withSpring(0);
      translateY.value = withSpring(0);
    });

  const animatedMapStyle = useAnimatedStyle(() => {
    return {
      transform: [
        { translateX: translateX.value },
        { translateY: translateY.value },
        { scale: mapScale }
      ],
    };
  });

  const handleBackPress = () => {
    if (router.canGoBack()) {
      router.back();
    }
  };

  const handleRegionPress = (regionId: string) => {
    setSelectedRegion(regionId);
    setIsRegionInfoVisible(true);
  };

  const handlePOIPress = (poiType: string, poiId: string) => {
    // 导航到探索详情页或 NPC 交互页；使用 nodeId/nodeType 作为查询参数
    try {
      if (poiType === 'npc') {
        router.push(`/p-npc_interact?npcId=${encodeURIComponent(poiId)}`);
      } else {
        // 将 POI id 当作 nodeId 传递给探索详情页，页面会根据 nodeId 加载数据
        router.push(`/p-explore_detail?nodeId=${encodeURIComponent(poiId)}`);
      }
    } catch (e) {
      Alert.alert('导航错误', '无法打开该地点详情');
    }
  };

  const handleExploreRegion = () => {
    if (selectedRegion) {
      setIsRegionInfoVisible(false);
      router.push(`/p-explore_detail?regionId=${selectedRegion}`);
    }
  };

  const handleQuickTravelPress = () => {
    setIsQuickTravelVisible(true);
  };

  const handleTravelLocationSelect = (location: string) => {
    setSelectedLocation(location);
  };

  const handleConfirmTravel = () => {
    if (selectedLocation === 'base') {
      setIsQuickTravelVisible(false);
      router.push('/p-main_base');
    } else if (selectedLocation) {
      setIsQuickTravelVisible(false);
      router.push(`/p-explore_detail?regionId=${selectedLocation}`);
    }
  };

  const handleZoomIn = () => {
    setMapScale(prev => Math.min(prev + 0.2, 3));
  };

  const handleZoomOut = () => {
    setMapScale(prev => Math.max(prev - 0.2, 0.5));
  };

  const handleCenterMap = () => {
    setMapScale(1);
    translateX.value = 0;
    translateY.value = 0;
  };

  const getCurrentRegionData = () => {
    return regionData.find(region => region.id === selectedRegion);
  };

  const getPOIColor = (poiType: string): [string, string] => {
    switch (poiType) {
      case 'npc': return ['#8B5CF6', '#A855F7'];
      case 'resource': return ['#06B6D4', '#0891B2'];
      case 'event': return ['#F59E0B', '#D97706'];
      case 'enemy': return ['#EF4444', '#DC2626'];
      case 'hidden': return ['#10B981', '#059669'];
      default: return ['#6B7280', '#9CA3AF'];
    }
  };

  const getPOIIcon = (poiType: string) => {
    switch (poiType) {
      case 'npc': return 'user';
      case 'resource': return 'tree';
      case 'event': return 'sparkles';
      case 'enemy': return 'skull';
      case 'mine': return 'mountain';
      case 'harbor': return 'anchor';
      case 'hidden': return 'eye-slash';
      case 'shipwreck': return 'ship';
      case 'ruin': return 'landmark';
      case 'ancientsite': return 'monument';
      default: return 'map-marker';
    }
  };

  const toggleRemote = async () => {
    const next = !useRemote;
    setUseRemote(next);
    await configService.saveConfig({ useRemote: next, mockServerBaseUrl: (await configService.loadConfig()).mockServerBaseUrl });
    // reload world
    const world = await worldApi.loadWorld('demo', next);
    // rebuild regions/pois from world
    const regions = (world.regions || []).map((r: any) => ({
      id: r.regionId,
      name: r.name,
      type: 'region',
      icon: 'map',
      description: '',
      explored: true,
      pois: [],
      position: { top: '10%', left: '10%', width: '120px', height: '80px' }
    }));
    setRegionData(regions);
    const nodes = (world.nodes || []);
    let maxX = 1, maxY = 1;
    for (const n of nodes) {
      if (n.position?.x && n.position.x > maxX) maxX = n.position.x;
      if (n.position?.y && n.position.y > maxY) maxY = n.position.y;
    }
    const pois = nodes.map((n: any) => {
      const normX = Math.min(100, Math.max(0, Math.round((n.position?.x || 0) / maxX * 100)));
      const normY = Math.min(100, Math.max(0, Math.round((n.position?.y || 0) / maxY * 100)));
      const difficulty = Number(n.difficulty) || 1;
      const size = Math.min(36, 12 + difficulty * 4);

      return {
        id: n.nodeId,
        type: (n.nodeType || 'resource').toLowerCase(),
        name: n.nodeId,
        icon: getPOIIcon((n.nodeType || 'resource').toLowerCase()),
        difficulty,
        position: { left: `${Math.max(1, normX - 1)}%`, top: `${Math.max(1, normY - 1)}%` },
        size,
      } as POIData;
    });
    setPoiData(pois);
  };

  const toggleTypeVisibility = (type: string) => {
    setVisibleTypes(prev => ({ ...prev, [type]: !prev[type] }));
  };

  return (
    <SafeAreaView style={styles.container}>
      {/* 顶部导航栏 */}
      <LinearGradient
        colors={['rgba(59, 130, 246, 0.1)', 'rgba(139, 92, 246, 0.1)']}
        style={styles.header}
      >
        <View style={styles.headerContent}>
          <View style={styles.headerLeft}>
            <TouchableOpacity style={styles.backButton} onPress={handleBackPress}>
              <FontAwesome6 name="arrow-left" size={16} color="#F8FAFC" />
            </TouchableOpacity>
            <View style={styles.titleContainer}>
              <Text style={styles.pageTitle}>大世界地图</Text>
              <Text style={styles.explorationProgress}>探索进度: 32%</Text>
            </View>
          </View>
          <View style={{ flexDirection: 'row', alignItems: 'center' }}>
            <View style={{ flexDirection: 'row', alignItems: 'center', marginRight: 8 }}>
              {/* quick small type filters */}
              <TouchableOpacity onPress={() => toggleTypeVisibility('resource')} style={[styles.quickTravelButton, { marginRight: 6, backgroundColor: visibleTypes.resource ? 'rgba(6,182,212,0.2)' : 'rgba(107,114,128,0.12)' }]}>
                <FontAwesome6 name="tree" size={12} color="#F8FAFC" />
              </TouchableOpacity>
              <TouchableOpacity onPress={() => toggleTypeVisibility('enemy')} style={[styles.quickTravelButton, { marginRight: 6, backgroundColor: visibleTypes.enemy ? 'rgba(239,68,68,0.2)' : 'rgba(107,114,128,0.12)' }]}>
                <FontAwesome6 name="skull" size={12} color="#F8FAFC" />
              </TouchableOpacity>
              <TouchableOpacity onPress={() => toggleTypeVisibility('npc')} style={[styles.quickTravelButton, { marginRight: 6, backgroundColor: visibleTypes.npc ? 'rgba(139,92,246,0.2)' : 'rgba(107,114,128,0.12)' }]}>
                <FontAwesome6 name="user" size={12} color="#F8FAFC" />
              </TouchableOpacity>
            </View>
            <TouchableOpacity style={styles.quickTravelButton} onPress={handleQuickTravelPress}>
              <FontAwesome6 name="rocket" size={12} color="#F8FAFC" />
              <Text style={styles.quickTravelText}>快速移动</Text>
            </TouchableOpacity>
            <TouchableOpacity style={[styles.quickTravelButton, { marginLeft: 8 }]} onPress={toggleRemote}>
              <FontAwesome6 name="cloud" size={12} color="#F8FAFC" />
              <Text style={styles.quickTravelText}>{useRemote ? '远端' : '本地'}</Text>
            </TouchableOpacity>
          </View>
        </View>
      </LinearGradient>

      {/* 主内容区 */}
      <View style={styles.mainContent}>
        <GestureDetector gesture={panGesture}>
          <Animated.View style={[styles.mapContainer, animatedMapStyle]}>
            {/* 地图网格背景 */}
            <View style={styles.mapGrid} />

            {/* 玩家位置标记 */}
            <View style={styles.playerPosition}>
              <FontAwesome6 name="user" size={14} color="#FFFFFF" />
            </View>

            {/* 区域渲染 */}
            {regionData.map((region) => (
              <TouchableOpacity
                key={region.id}
                style={[
                  styles.mapRegion,
                  region.explored ? styles.regionExplored : styles.regionUnknown,
                  {
                    top: region.position.top,
                    left: region.position.left,
                    width: region.position.width,
                    height: region.position.height,
                  }
                ]}
                onPress={() => handleRegionPress(region.id)}
              >
                <View style={styles.regionContent}>
                  <FontAwesome6 
                    name={region.icon as any} 
                    size={18} 
                    color="#FFFFFF" 
                    style={styles.regionIcon}
                  />
                  <Text style={styles.regionName}>{region.name}</Text>
                </View>
              </TouchableOpacity>
            ))}

            {/* 兴趣点标记 (使用 filter) */}
            {poiData.filter(p => visibleTypes[p.type] ?? true).map((poi) => (
              <TouchableOpacity
                key={poi.id}
                style={[
                  styles.poiMarker,
                  {
                    top: poi.position.top,
                    left: poi.position.left,
                    width: poi.size || 20,
                    height: poi.size || 20,
                    marginLeft: -((poi.size || 20) / 2),
                    marginTop: -((poi.size || 20) / 2),
                  }
                ]}
                onPress={() => handlePOIPress(poi.type, poi.id)}
              >
                <LinearGradient
                  colors={getPOIColor(poi.type)}
                  style={[styles.poiGradient, { width: '100%', height: '100%', borderRadius: (poi.size || 20) / 2 }]}
                >
                  <FontAwesome6 name={poi.icon as any} size={Math.max(10, (poi.size || 20) - 8)} color="#FFFFFF" />
                </LinearGradient>
              </TouchableOpacity>
            ))}
          </Animated.View>
        </GestureDetector>

        {/* 地图控制按钮 */}
        <View style={styles.mapControls}>
          <TouchableOpacity style={styles.controlButton} onPress={handleZoomIn}>
            <FontAwesome6 name="plus" size={14} color="#F8FAFC" />
          </TouchableOpacity>
          <TouchableOpacity style={styles.controlButton} onPress={handleZoomOut}>
            <FontAwesome6 name="minus" size={14} color="#F8FAFC" />
          </TouchableOpacity>
          <TouchableOpacity style={styles.controlButton} onPress={handleCenterMap}>
            <FontAwesome6 name="crosshairs" size={14} color="#F8FAFC" />
          </TouchableOpacity>
        </View>
      </View>

      {/* 区域信息面板 */}
      <Modal
        visible={isRegionInfoVisible}
        transparent={true}
        animationType="slide"
        onRequestClose={() => setIsRegionInfoVisible(false)}
      >
        <View style={styles.modalOverlay}>
          <View style={styles.regionInfoPanel}>
            <View style={styles.panelHeader}>
              <Text style={styles.panelRegionName}>
                {getCurrentRegionData()?.name || ''}
              </Text>
              <TouchableOpacity
                onPress={() => setIsRegionInfoVisible(false)}
                style={styles.closeButton}
              >
                <FontAwesome6 name="xmark" size={16} color="#CBD5E1" />
              </TouchableOpacity>
            </View>

            <View style={styles.panelContent}>
              <View style={styles.panelRegionType}>
                <FontAwesome6 
                  name={getCurrentRegionData()?.icon as any} 
                  size={14} 
                  color="#CBD5E1" 
                />
                <Text style={styles.panelRegionTypeText}>
                  {getCurrentRegionData()?.type || ''}
                </Text>
              </View>

              <View style={styles.panelRegionStatus}>
                <FontAwesome6 name="eye" size={14} color="#CBD5E1" />
                <Text style={styles.panelRegionStatusText}>
                  状态: {getCurrentRegionData()?.explored ? '已探索' : '未探索'}
                </Text>
              </View>

              <Text style={styles.panelRegionDescription}>
                {getCurrentRegionData()?.description || ''}
              </Text>

              <View style={styles.panelRegionPOIs}>
                <Text style={styles.panelPOIsTitle}>兴趣点:</Text>
                <View style={styles.panelPOIList}>
                  {(() => {
                    const currentRegion = getCurrentRegionData();
                    return currentRegion && currentRegion.pois && currentRegion.pois.length > 0 ? (
                      currentRegion.pois.map((poi) => (
                        <View key={poi.id} style={styles.poiTag}>
                          <FontAwesome6 name={poi.icon as any} size={10} color="#CBD5E1" />
                          <Text style={styles.poiTagText}>{poi.name}</Text>
                        </View>
                      ))
                    ) : (
                      <Text style={styles.noPOIText}>暂无兴趣点</Text>
                    );

                  })()}
                </View>
              </View>

              <TouchableOpacity
                style={[
                  styles.exploreButton,
                  getCurrentRegionData()?.explored ? styles.exploreButtonExplored : styles.exploreButtonUnexplored
                ]}
                onPress={handleExploreRegion}
              >
                <Text style={styles.exploreButtonText}>
                  {getCurrentRegionData()?.explored ? '进入区域' : '开始探索'}
                </Text>
              </TouchableOpacity>
            </View>
          </View>
        </View>
      </Modal>

      {/* 快速移动面板 */}
      <Modal
        visible={isQuickTravelVisible}
        transparent={true}
        animationType="fade"
        onRequestClose={() => setIsQuickTravelVisible(false)}
      >
        <View style={styles.modalOverlay}>
          <View style={styles.quickTravelPanel}>
            <View style={styles.quickTravelHeader}>
              <Text style={styles.quickTravelTitle}>快速移动</Text>
              <Text style={styles.quickTravelSubtitle}>选择目标位置</Text>
            </View>

            <ScrollView style={styles.travelLocations}>
              <TouchableOpacity
                style={[
                  styles.travelLocationButton,
                  selectedLocation === 'base' && styles.travelLocationButtonSelected
                ]}
                onPress={() => handleTravelLocationSelect('base')}
              >
                <View style={styles.travelLocationContent}>
                  <FontAwesome6 name="house" size={16} color="#3B82F6" />
                  <View style={styles.travelLocationInfo}>
                    <Text style={styles.travelLocationName}>指挥中心</Text>
                    <Text style={styles.travelLocationDesc}>返回基地</Text>
                  </View>
                </View>
                <FontAwesome6 name="chevron-right" size={12} color="#CBD5E1" />
              </TouchableOpacity>

              {regionData.filter(region => region.explored).map((region) => (
                <TouchableOpacity
                  key={region.id}
                  style={[
                    styles.travelLocationButton,
                    selectedLocation === region.id && styles.travelLocationButtonSelected
                  ]}
                  onPress={() => handleTravelLocationSelect(region.id)}
                >
                  <View style={styles.travelLocationContent}>
                    <FontAwesome6 name={region.icon as any} size={16} color="#06B6D4" />
                    <View style={styles.travelLocationInfo}>
                      <Text style={styles.travelLocationName}>{region.name}</Text>
                      <Text style={styles.travelLocationDesc}>已探索区域</Text>
                    </View>
                  </View>
                  <FontAwesome6 name="chevron-right" size={12} color="#CBD5E1" />
                </TouchableOpacity>
              ))}
            </ScrollView>

            <View style={styles.quickTravelActions}>
              <TouchableOpacity
                style={styles.cancelButton}
                onPress={() => {
                  setIsQuickTravelVisible(false);
                  setSelectedLocation(null);
                }}
              >
                <Text style={styles.cancelButtonText}>取消</Text>
              </TouchableOpacity>
              <TouchableOpacity
                style={[
                  styles.confirmButton,
                  !selectedLocation && styles.confirmButtonDisabled
                ]}
                onPress={handleConfirmTravel}
                disabled={!selectedLocation}
              >
                <Text style={styles.confirmButtonText}>确认移动</Text>
              </TouchableOpacity>
            </View>
          </View>
        </View>
      </Modal>
    </SafeAreaView>
  );
};

export default WorldMapScreen;


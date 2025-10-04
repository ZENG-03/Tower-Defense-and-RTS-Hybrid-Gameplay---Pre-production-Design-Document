

import { StyleSheet, Dimensions, Platform } from 'react-native';

const { width: screenWidth, height: screenHeight } = Dimensions.get('window');

export default StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: '#0F172A',
  },
  
  // 顶部导航栏
  header: {
    borderBottomWidth: 1,
    borderBottomColor: '#334155',
    paddingHorizontal: 16,
    paddingVertical: 12,
  },
  headerContent: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
  },
  headerLeft: {
    flexDirection: 'row',
    alignItems: 'center',
    flex: 1,
  },
  backButton: {
    width: 40,
    height: 40,
    borderRadius: 20,
    backgroundColor: '#1E293B',
    borderWidth: 1,
    borderColor: '#334155',
    alignItems: 'center',
    justifyContent: 'center',
    marginRight: 12,
  },
  titleContainer: {
    flex: 1,
  },
  pageTitle: {
    color: '#F8FAFC',
    fontSize: 18,
    fontWeight: 'bold',
  },
  explorationProgress: {
    color: '#CBD5E1',
    fontSize: 14,
    marginTop: 2,
  },
  quickTravelButton: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: 'rgba(59, 130, 246, 0.2)',
    borderWidth: 1,
    borderColor: 'rgba(59, 130, 246, 0.4)',
    borderRadius: 8,
    paddingHorizontal: 16,
    paddingVertical: 8,
  },
  quickTravelText: {
    color: '#F8FAFC',
    fontSize: 14,
    fontWeight: '500',
    marginLeft: 8,
  },
  
  // 主内容区
  mainContent: {
    flex: 1,
    position: 'relative',
  },
  mapContainer: {
    flex: 1,
    backgroundColor: '#0F172A',
    position: 'relative',
  },
  mapGrid: {
    position: 'absolute',
    top: 0,
    left: 0,
    right: 0,
    bottom: 0,
    backgroundColor: 'transparent',
    opacity: 0.2,
  },
  
  // 玩家位置
  playerPosition: {
    position: 'absolute',
    top: '45%',
    left: '35%',
    width: 32,
    height: 32,
    borderRadius: 16,
    backgroundColor: '#3B82F6',
    borderWidth: 3,
    borderColor: 'rgba(255, 255, 255, 0.8)',
    alignItems: 'center',
    justifyContent: 'center',
    zIndex: 20,
    ...Platform.select({
      ios: {
        shadowColor: '#3B82F6',
        shadowOffset: { width: 0, height: 0 },
        shadowOpacity: 0.7,
        shadowRadius: 10,
      },
      android: {
        elevation: 8,
      },
    }),
  },
  
  // 区域样式
  mapRegion: {
    position: 'absolute',
    borderRadius: 8,
    padding: 8,
    borderWidth: 2,
  },
  regionExplored: {
    backgroundColor: 'rgba(59, 130, 246, 0.3)',
    borderColor: 'rgba(59, 130, 246, 0.6)',
  },
  regionUnknown: {
    backgroundColor: 'rgba(45, 55, 72, 0.6)',
    borderColor: 'rgba(107, 114, 128, 0.4)',
    opacity: 0.7,
  },
  regionContent: {
    flex: 1,
    alignItems: 'center',
    justifyContent: 'center',
  },
  regionIcon: {
    marginBottom: 4,
  },
  regionName: {
    color: '#FFFFFF',
    fontSize: 12,
    fontWeight: '500',
    textAlign: 'center',
  },
  
  // 兴趣点样式
  poiMarker: {
    position: 'absolute',
    width: 24,
    height: 24,
    borderRadius: 12,
    zIndex: 10,
  },
  poiGradient: {
    width: '100%',
    height: '100%',
    borderRadius: 12,
    alignItems: 'center',
    justifyContent: 'center',
  },
  
  // 地图控制按钮
  mapControls: {
    position: 'absolute',
    bottom: 16,
    right: 16,
    flexDirection: 'column',
    gap: 8,
    backgroundColor: 'rgba(15, 23, 42, 0.9)',
    borderRadius: 8,
    padding: 8,
    ...Platform.select({
      ios: {
        shadowColor: '#000',
        shadowOffset: { width: 0, height: 2 },
        shadowOpacity: 0.25,
        shadowRadius: 4,
      },
      android: {
        elevation: 4,
      },
    }),
  },
  controlButton: {
    width: 40,
    height: 40,
    borderRadius: 20,
    borderWidth: 1,
    borderColor: '#334155',
    alignItems: 'center',
    justifyContent: 'center',
    backgroundColor: 'transparent',
  },
  
  // 模态框通用样式
  modalOverlay: {
    flex: 1,
    backgroundColor: 'rgba(0, 0, 0, 0.5)',
    justifyContent: 'flex-end',
  },
  
  // 区域信息面板
  regionInfoPanel: {
    backgroundColor: 'rgba(30, 41, 59, 0.95)',
    borderTopLeftRadius: 16,
    borderTopRightRadius: 16,
    borderWidth: 1,
    borderColor: 'rgba(59, 130, 246, 0.3)',
    paddingBottom: 20,
    maxHeight: screenHeight * 0.8,
  },
  panelHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    paddingHorizontal: 16,
    paddingTop: 16,
    paddingBottom: 12,
    borderBottomWidth: 1,
    borderBottomColor: '#334155',
  },
  panelRegionName: {
    color: '#F8FAFC',
    fontSize: 18,
    fontWeight: 'bold',
    flex: 1,
  },
  closeButton: {
    padding: 4,
  },
  panelContent: {
    paddingHorizontal: 16,
    paddingTop: 16,
  },
  panelRegionType: {
    flexDirection: 'row',
    alignItems: 'center',
    marginBottom: 8,
  },
  panelRegionTypeText: {
    color: '#CBD5E1',
    fontSize: 14,
    marginLeft: 8,
  },
  panelRegionStatus: {
    flexDirection: 'row',
    alignItems: 'center',
    marginBottom: 12,
  },
  panelRegionStatusText: {
    color: '#CBD5E1',
    fontSize: 14,
    marginLeft: 8,
  },
  panelRegionDescription: {
    color: '#CBD5E1',
    fontSize: 14,
    lineHeight: 20,
    marginBottom: 16,
  },
  panelRegionPOIs: {
    marginBottom: 16,
  },
  panelPOIsTitle: {
    color: '#CBD5E1',
    fontSize: 14,
    fontWeight: '500',
    marginBottom: 8,
  },
  panelPOIList: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 8,
  },
  poiTag: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: '#1E293B',
    paddingHorizontal: 8,
    paddingVertical: 4,
    borderRadius: 4,
  },
  poiTagText: {
    color: '#CBD5E1',
    fontSize: 12,
    marginLeft: 4,
  },
  noPOIText: {
    color: '#CBD5E1',
    fontSize: 12,
  },
  exploreButton: {
    paddingVertical: 12,
    borderRadius: 8,
    alignItems: 'center',
    justifyContent: 'center',
  },
  exploreButtonExplored: {
    backgroundColor: '#3B82F6',
  },
  exploreButtonUnexplored: {
    backgroundColor: '#F59E0B',
  },
  exploreButtonText: {
    color: '#FFFFFF',
    fontSize: 16,
    fontWeight: '500',
  },
  
  // 快速移动面板
  quickTravelPanel: {
    backgroundColor: 'rgba(30, 41, 59, 0.95)',
    borderRadius: 16,
    margin: 20,
    padding: 24,
    borderWidth: 1,
    borderColor: 'rgba(59, 130, 246, 0.3)',
    maxHeight: screenHeight * 0.8,
  },
  quickTravelHeader: {
    alignItems: 'center',
    marginBottom: 24,
  },
  quickTravelTitle: {
    color: '#F8FAFC',
    fontSize: 20,
    fontWeight: 'bold',
    marginBottom: 8,
  },
  quickTravelSubtitle: {
    color: '#CBD5E1',
    fontSize: 14,
  },
  travelLocations: {
    marginBottom: 24,
    maxHeight: screenHeight * 0.4,
  },
  travelLocationButton: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    backgroundColor: 'rgba(59, 130, 246, 0.1)',
    borderWidth: 1,
    borderColor: '#334155',
    borderRadius: 8,
    padding: 12,
    marginBottom: 12,
  },
  travelLocationButtonSelected: {
    borderColor: '#3B82F6',
    backgroundColor: 'rgba(59, 130, 246, 0.2)',
  },
  travelLocationContent: {
    flexDirection: 'row',
    alignItems: 'center',
    flex: 1,
  },
  travelLocationInfo: {
    marginLeft: 12,
    flex: 1,
  },
  travelLocationName: {
    color: '#F8FAFC',
    fontSize: 16,
    fontWeight: '500',
  },
  travelLocationDesc: {
    color: '#CBD5E1',
    fontSize: 14,
    marginTop: 2,
  },
  quickTravelActions: {
    flexDirection: 'row',
    gap: 12,
  },
  cancelButton: {
    flex: 1,
    backgroundColor: '#1E293B',
    paddingVertical: 12,
    borderRadius: 8,
    alignItems: 'center',
    justifyContent: 'center',
  },
  cancelButtonText: {
    color: '#F8FAFC',
    fontSize: 16,
    fontWeight: '500',
  },
  confirmButton: {
    flex: 1,
    backgroundColor: '#3B82F6',
    paddingVertical: 12,
    borderRadius: 8,
    alignItems: 'center',
    justifyContent: 'center',
  },
  confirmButtonDisabled: {
    backgroundColor: '#64748B',
    opacity: 0.5,
  },
  confirmButtonText: {
    color: '#FFFFFF',
    fontSize: 16,
    fontWeight: '500',
  },
});


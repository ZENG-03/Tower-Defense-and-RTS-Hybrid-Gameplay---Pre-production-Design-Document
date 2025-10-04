

import { StyleSheet, Dimensions, Platform } from 'react-native';

const { width: screenWidth, height: screenHeight } = Dimensions.get('window');

export default StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: '#0F172A',
  },

  // 顶部状态栏
  header: {
    backgroundColor: '#1E293B',
    borderBottomWidth: 1,
    borderBottomColor: '#334155',
    paddingHorizontal: 16,
    paddingVertical: 12,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
  },

  waveInfo: {
    flexDirection: 'row',
    gap: 16,
  },

  waveItem: {
    alignItems: 'center',
  },

  waveLabel: {
    color: '#CBD5E1',
    fontSize: 12,
    marginBottom: 2,
  },

  waveValue: {
    color: '#3B82F6',
    fontSize: 18,
    fontWeight: 'bold',
  },

  enemiesValue: {
    color: '#EF4444',
    fontSize: 18,
    fontWeight: 'bold',
  },

  baseHealth: {
    alignItems: 'center',
  },

  healthContainer: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
  },

  healthBarBackground: {
    width: 96,
    height: 8,
    backgroundColor: '#6B7280',
    borderRadius: 4,
    overflow: 'hidden',
  },

  healthBar: {
    height: '100%',
    backgroundColor: '#EF4444',
    borderRadius: 4,
  },

  healthText: {
    color: '#EF4444',
    fontSize: 14,
    fontWeight: 'bold',
  },

  pauseButton: {
    width: 40,
    height: 40,
    backgroundColor: '#0F172A',
    borderRadius: 8,
    borderWidth: 1,
    borderColor: '#334155',
    alignItems: 'center',
    justifyContent: 'center',
  },

  // 战斗场景
  battlefield: {
    flex: 1,
    position: 'relative',
    overflow: 'hidden',
  },

  battlefieldBackground: {
    position: 'absolute',
    top: 0,
    left: 0,
    right: 0,
    bottom: 0,
    backgroundColor: '#0F172A',
  },

  terrainDecoration1: {
    position: 'absolute',
    top: 40,
    left: 40,
    width: 16,
    height: 16,
    backgroundColor: '#10B981',
    borderRadius: 8,
    opacity: 0.3,
  },

  terrainDecoration2: {
    position: 'absolute',
    top: 80,
    right: 64,
    width: 24,
    height: 24,
    backgroundColor: '#06B6D4',
    borderRadius: 12,
    opacity: 0.2,
  },

  terrainDecoration3: {
    position: 'absolute',
    bottom: 80,
    left: 80,
    width: 12,
    height: 12,
    backgroundColor: '#F59E0B',
    borderRadius: 6,
    opacity: 0.4,
  },

  terrainDecoration4: {
    position: 'absolute',
    top: 128,
    left: 128,
    width: 20,
    height: 20,
    backgroundColor: '#8B5CF6',
    borderRadius: 10,
    opacity: 0.25,
  },

  enemyPath: {
    position: 'absolute',
    top: '50%',
    left: 0,
    right: 0,
    height: 8,
    backgroundColor: '#6B7280',
    opacity: 0.5,
    marginTop: -4,
  },

  enemyPathGradient: {
    position: 'absolute',
    top: 0,
    left: 0,
    right: 0,
    bottom: 0,
    backgroundColor: 'rgba(239, 68, 68, 0.2)',
  },

  // 部署区域
  towerZone: {
    position: 'absolute',
    width: 48,
    height: 48,
    borderWidth: 2,
    borderColor: '#6B7280',
    borderStyle: 'dashed',
    borderRadius: 8,
    opacity: 0.7,
  },

  // 已部署的塔
  deployedTower: {
    position: 'absolute',
    width: 48,
    height: 48,
    borderRadius: 8,
    ...Platform.select({
      ios: {
        shadowColor: '#10B981',
        shadowOffset: { width: 0, height: 0 },
        shadowOpacity: 0.4,
        shadowRadius: 25,
      },
      android: {
        elevation: 8,
      },
    }),
  },

  towerTouchable: {
    flex: 1,
    alignItems: 'center',
    justifyContent: 'center',
  },

  towerRangeIndicator: {
    position: 'absolute',
    bottom: -24,
    left: '50%',
    marginLeft: -20,
    width: 40,
    height: 4,
    borderRadius: 2,
    opacity: 0.7,
  },

  // 敌人
  enemy: {
    position: 'absolute',
    borderRadius: 8,
    alignItems: 'center',
    justifyContent: 'center',
    ...Platform.select({
      ios: {
        shadowColor: '#EF4444',
        shadowOffset: { width: 0, height: 0 },
        shadowOpacity: 0.4,
        shadowRadius: 15,
      },
      android: {
        elevation: 4,
      },
    }),
  },

  enemyHealthContainer: {
    position: 'absolute',
    top: -8,
    left: '50%',
    marginLeft: -16,
    width: 32,
    height: 4,
  },

  enemyHealthBarBackground: {
    width: '100%',
    height: '100%',
    backgroundColor: '#6B7280',
    borderRadius: 2,
    overflow: 'hidden',
  },

  enemyHealthBar: {
    height: '100%',
    backgroundColor: '#10B981',
    borderRadius: 2,
  },

  // 基地
  base: {
    position: 'absolute',
    right: 16,
    bottom: 16,
    width: 64,
    height: 64,
    backgroundColor: '#3B82F6',
    borderRadius: 12,
    alignItems: 'center',
    justifyContent: 'center',
    ...Platform.select({
      ios: {
        shadowColor: '#3B82F6',
        shadowOffset: { width: 0, height: 0 },
        shadowOpacity: 0.3,
        shadowRadius: 20,
      },
      android: {
        elevation: 8,
      },
    }),
  },

  // 子弹
  bullet: {
    position: 'absolute',
    width: 4,
    height: 4,
    backgroundColor: '#10B981',
    borderRadius: 2,
  },

  // 底部控制栏
  controls: {
    backgroundColor: '#1E293B',
    borderTopWidth: 1,
    borderTopColor: '#334155',
    paddingHorizontal: 16,
    paddingVertical: 12,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
  },

  resources: {
    flexDirection: 'row',
    gap: 12,
  },

  resourceItem: {
    backgroundColor: '#F59E0B',
    borderRadius: 8,
    paddingHorizontal: 12,
    paddingVertical: 8,
    minWidth: 64,
    alignItems: 'center',
  },

  resourceLabel: {
    color: '#FFFFFF',
    fontSize: 12,
    opacity: 0.8,
    marginBottom: 2,
  },

  resourceValue: {
    color: '#FFFFFF',
    fontSize: 14,
    fontWeight: 'bold',
  },

  towerShortcuts: {
    flexDirection: 'row',
    gap: 8,
  },

  shortcutButton: {
    width: 48,
    height: 48,
    borderRadius: 8,
    alignItems: 'center',
    justifyContent: 'center',
    position: 'relative',
  },

  attackTowerButton: {
    backgroundColor: '#10B981',
    borderWidth: 1,
    borderColor: 'rgba(16, 185, 129, 0.3)',
  },

  slowTowerButton: {
    backgroundColor: '#06B6D4',
    borderWidth: 1,
    borderColor: 'rgba(6, 182, 212, 0.3)',
  },

  splashTowerButton: {
    backgroundColor: '#EF4444',
    borderWidth: 1,
    borderColor: 'rgba(239, 68, 68, 0.3)',
  },

  selectedShortcut: {
    borderWidth: 2,
    borderColor: '#FFFFFF',
  },

  costIndicator: {
    position: 'absolute',
    top: -4,
    right: -4,
    width: 16,
    height: 16,
    backgroundColor: '#FFFFFF',
    borderRadius: 8,
    alignItems: 'center',
    justifyContent: 'center',
  },

  costText: {
    color: '#10B981',
    fontSize: 10,
    fontWeight: 'bold',
  },

  speedButton: {
    width: 48,
    height: 48,
    backgroundColor: '#8B5CF6',
    borderRadius: 8,
    borderWidth: 1,
    borderColor: 'rgba(139, 92, 246, 0.3)',
    alignItems: 'center',
    justifyContent: 'center',
    position: 'relative',
  },

  speedIndicator: {
    position: 'absolute',
    top: -4,
    right: -4,
    width: 16,
    height: 16,
    backgroundColor: '#FFFFFF',
    borderRadius: 8,
    alignItems: 'center',
    justifyContent: 'center',
  },

  speedText: {
    color: '#8B5CF6',
    fontSize: 10,
    fontWeight: 'bold',
  },

  // 弹窗样式
  modalOverlay: {
    flex: 1,
    backgroundColor: 'rgba(15, 23, 42, 0.8)',
    alignItems: 'center',
    justifyContent: 'center',
  },

  modalContent: {
    backgroundColor: '#1E293B',
    borderRadius: 12,
    padding: 24,
    margin: 16,
    maxWidth: 320,
    width: '100%',
    borderWidth: 1,
    borderColor: '#334155',
    alignItems: 'center',
  },

  modalTitle: {
    color: '#F8FAFC',
    fontSize: 20,
    fontWeight: 'bold',
    textAlign: 'center',
    marginBottom: 24,
  },

  modalButtons: {
    width: '100%',
    gap: 12,
  },

  resumeButton: {
    width: '100%',
    backgroundColor: '#3B82F6',
    borderRadius: 8,
    paddingVertical: 12,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 8,
  },

  restartButton: {
    width: '100%',
    backgroundColor: '#F59E0B',
    borderRadius: 8,
    paddingVertical: 12,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 8,
  },

  exitButton: {
    width: '100%',
    backgroundColor: '#EF4444',
    borderRadius: 8,
    paddingVertical: 12,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 8,
  },

  modalButtonText: {
    color: '#FFFFFF',
    fontSize: 16,
    fontWeight: '600',
  },

  // 胜利弹窗
  victoryIcon: {
    marginBottom: 16,
  },

  victorySubtitle: {
    color: '#CBD5E1',
    fontSize: 14,
    textAlign: 'center',
    marginBottom: 24,
  },

  rewardContainer: {
    backgroundColor: 'rgba(59, 130, 246, 0.1)',
    borderRadius: 8,
    padding: 16,
    marginBottom: 24,
    width: '100%',
  },

  rewardLabel: {
    color: '#CBD5E1',
    fontSize: 12,
    textAlign: 'center',
    marginBottom: 12,
  },

  rewardGrid: {
    flexDirection: 'row',
    justifyContent: 'space-around',
  },

  rewardItem: {
    alignItems: 'center',
  },

  rewardValue: {
    color: '#F8FAFC',
    fontSize: 16,
    fontWeight: 'bold',
    marginTop: 4,
  },

  rewardName: {
    color: '#CBD5E1',
    fontSize: 12,
    marginTop: 2,
  },

  continueButton: {
    width: '100%',
    backgroundColor: '#3B82F6',
    borderRadius: 8,
    paddingVertical: 12,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 8,
  },

  // 失败弹窗
  defeatIcon: {
    marginBottom: 16,
  },

  defeatSubtitle: {
    color: '#CBD5E1',
    fontSize: 14,
    textAlign: 'center',
    marginBottom: 24,
  },

  retryButton: {
    width: '100%',
    backgroundColor: '#F59E0B',
    borderRadius: 8,
    paddingVertical: 12,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 8,
  },

  backButton: {
    width: '100%',
    backgroundColor: '#EF4444',
    borderRadius: 8,
    paddingVertical: 12,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 8,
  },
});


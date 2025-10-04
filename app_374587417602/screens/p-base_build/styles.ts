

import { StyleSheet, Platform } from 'react-native';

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
  backButton: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
  },
  backButtonText: {
    color: '#F8FAFC',
    fontSize: 16,
    fontWeight: '600',
  },
  baseInfo: {
    alignItems: 'center',
  },
  baseTitle: {
    color: '#F8FAFC',
    fontSize: 18,
    fontWeight: 'bold',
  },
  baseLevelInfo: {
    color: '#CBD5E1',
    fontSize: 14,
    marginTop: 2,
  },
  layoutModeButton: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 4,
    paddingHorizontal: 12,
    paddingVertical: 6,
    backgroundColor: '#1E293B',
    borderWidth: 1,
    borderColor: '#334155',
    borderRadius: 8,
  },
  layoutModeButtonActive: {
    backgroundColor: '#10B981',
    borderColor: '#10B981',
  },
  layoutModeButtonText: {
    color: '#CBD5E1',
    fontSize: 14,
  },
  layoutModeButtonTextActive: {
    color: '#FFFFFF',
  },

  // 主内容区
  mainContent: {
    flex: 1,
    flexDirection: 'row',
  },

  // 左侧建筑列表面板
  buildingPanel: {
    width: 256,
    borderRightWidth: 1,
    borderRightColor: '#334155',
  },
  buildingTabs: {
    flexDirection: 'row',
    borderBottomWidth: 1,
    borderBottomColor: '#334155',
  },
  buildingTab: {
    flex: 1,
    paddingVertical: 12,
    alignItems: 'center',
    borderTopLeftRadius: 8,
    borderTopRightRadius: 8,
  },
  buildingTabActive: {
    backgroundColor: '#3B82F6',
  },
  buildingTabInactive: {
    backgroundColor: 'rgba(51, 65, 85, 0.5)',
  },
  buildingTabText: {
    fontSize: 14,
    fontWeight: '500',
  },
  buildingTabTextActive: {
    color: '#FFFFFF',
  },
  buildingTabTextInactive: {
    color: '#CBD5E1',
  },
  buildingList: {
    flex: 1,
  },
  buildingListContent: {
    padding: 12,
    gap: 8,
  },
  buildingListItem: {
    borderWidth: 1,
    borderColor: '#334155',
    borderRadius: 8,
    padding: 12,
  },
  buildingListItemSelected: {
    backgroundColor: 'rgba(59, 130, 246, 0.2)',
    borderColor: '#3B82F6',
    ...Platform.select({
      ios: {
        shadowColor: '#3B82F6',
        shadowOffset: { width: 0, height: 0 },
        shadowOpacity: 0.3,
        shadowRadius: 8,
      },
      android: {
        elevation: 4,
      },
    }),
  },
  buildingListItemContent: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 12,
  },
  buildingListItemInfo: {
    flex: 1,
  },
  buildingListItemName: {
    color: '#F8FAFC',
    fontSize: 16,
    fontWeight: '600',
  },
  buildingListItemDescription: {
    color: '#CBD5E1',
    fontSize: 12,
    marginTop: 2,
  },
  buildingListItemLevel: {
    color: '#F59E0B',
    fontSize: 12,
    marginTop: 2,
  },
  buildingListItemStatus: {
    alignItems: 'flex-end',
  },
  buildingListItemStatusText: {
    fontSize: 12,
  },
  statusCanUpgrade: {
    color: '#10B981',
  },
  statusCanBuild: {
    color: '#3B82F6',
  },
  statusUnderConstruction: {
    color: '#F59E0B',
  },

  // 中部基地布局区
  baseLayoutArea: {
    flex: 1,
    padding: 16,
  },
  baseGrid: {
    flex: 1,
  },
  baseGridContent: {
    flexGrow: 1,
  },
  baseGridRow: {
    justifyContent: 'space-between',
    marginBottom: 12,
  },
  gridCell: {
    flex: 1,
    marginHorizontal: 4,
    borderWidth: 1,
    borderColor: '#334155',
    borderRadius: 12,
    padding: 12,
    backgroundColor: 'rgba(30, 41, 59, 0.5)',
    ...Platform.select({
      ios: {
        shadowColor: '#000',
        shadowOffset: { width: 0, height: 2 },
        shadowOpacity: 0.1,
        shadowRadius: 4,
      },
      android: {
        elevation: 2,
      },
    }),
  },
  gridCellSelected: {
    borderColor: '#3B82F6',
    borderWidth: 2,
    ...Platform.select({
      ios: {
        shadowColor: '#3B82F6',
        shadowOffset: { width: 0, height: 0 },
        shadowOpacity: 0.4,
        shadowRadius: 12,
      },
      android: {
        elevation: 8,
      },
    }),
  },
  gridCellUnderConstruction: {
    backgroundColor: 'rgba(245, 158, 11, 0.2)',
    borderColor: 'rgba(245, 158, 11, 0.3)',
  },
  gridCellEmpty: {
    flex: 1,
    marginHorizontal: 4,
    borderWidth: 2,
    borderColor: '#64748B',
    borderStyle: 'dashed',
    borderRadius: 12,
    padding: 12,
    backgroundColor: 'rgba(100, 116, 139, 0.1)',
    alignItems: 'center',
    justifyContent: 'center',
  },
  gridCellContent: {
    alignItems: 'center',
  },
  gridCellBuildingName: {
    color: '#F8FAFC',
    fontSize: 14,
    fontWeight: '600',
    marginTop: 8,
    textAlign: 'center',
  },
  gridCellBuildingLevel: {
    color: '#CBD5E1',
    fontSize: 12,
    marginTop: 2,
  },
  constructionProgressBar: {
    width: '100%',
    height: 4,
    backgroundColor: '#6B7280',
    borderRadius: 2,
    marginTop: 8,
    overflow: 'hidden',
  },
  constructionProgressFill: {
    width: '45%',
    height: '100%',
    backgroundColor: '#F59E0B',
    borderRadius: 2,
  },
  constructionRemainingTime: {
    color: '#F59E0B',
    fontSize: 10,
    marginTop: 4,
  },

  // 底部建筑详情面板
  buildingDetailPanel: {
    borderTopWidth: 1,
    borderTopColor: '#334155',
    padding: 16,
  },
  buildingDetailContent: {
    gap: 12,
  },
  buildingBasicInfo: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 16,
  },
  buildingIcon: {
    width: 64,
    height: 64,
    borderRadius: 12,
    alignItems: 'center',
    justifyContent: 'center',
  },
  buildingDetails: {
    flex: 1,
  },
  buildingName: {
    color: '#F8FAFC',
    fontSize: 20,
    fontWeight: 'bold',
  },
  buildingLevel: {
    color: '#CBD5E1',
    fontSize: 14,
    marginTop: 2,
  },
  buildingDescription: {
    color: '#CBD5E1',
    fontSize: 14,
    marginTop: 2,
  },
  buildingStatus: {
    alignItems: 'flex-end',
  },
  buildingStatusText: {
    fontSize: 14,
    fontWeight: '600',
  },
  buildingStatusSubtext: {
    color: '#CBD5E1',
    fontSize: 12,
    marginTop: 2,
  },

  // 建筑属性
  buildingAttributes: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    gap: 16,
  },
  attributeItem: {
    flex: 1,
    alignItems: 'center',
  },
  attributeLabel: {
    color: '#CBD5E1',
    fontSize: 12,
  },
  attributeValue: {
    color: '#F8FAFC',
    fontSize: 16,
    fontWeight: 'bold',
    marginTop: 2,
  },

  // 升级信息
  upgradeInfo: {
    backgroundColor: 'rgba(59, 130, 246, 0.1)',
    borderRadius: 8,
    padding: 12,
    borderWidth: 1,
    borderColor: 'rgba(59, 130, 246, 0.2)',
  },
  upgradeHeader: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginBottom: 8,
  },
  upgradeTitle: {
    color: '#F8FAFC',
    fontSize: 16,
    fontWeight: '600',
  },
  upgradeTime: {
    color: '#F59E0B',
    fontSize: 14,
  },
  upgradeCost: {
    flexDirection: 'row',
    gap: 16,
    marginBottom: 12,
  },
  upgradeCostItem: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 4,
  },
  upgradeCostText: {
    color: '#CBD5E1',
    fontSize: 14,
  },
  upgradeCostCurrent: {
    color: '#10B981',
    fontSize: 14,
    fontWeight: '600',
  },
  upgradeEffects: {
    gap: 4,
    marginBottom: 12,
  },
  upgradeEffectItem: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
  },
  upgradeEffectText: {
    color: '#CBD5E1',
    fontSize: 14,
  },

  // 操作按钮
  actionButtons: {
    flexDirection: 'row',
    gap: 12,
  },
  upgradeButton: {
    flex: 1,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 8,
    backgroundColor: '#10B981',
    paddingVertical: 12,
    borderRadius: 8,
  },
  upgradeButtonDisabled: {
    opacity: 0.5,
  },
  upgradeButtonText: {
    color: '#FFFFFF',
    fontSize: 16,
    fontWeight: '600',
  },
  moveButton: {
    paddingHorizontal: 16,
    paddingVertical: 12,
    backgroundColor: '#1E293B',
    borderWidth: 1,
    borderColor: '#334155',
    borderRadius: 8,
    alignItems: 'center',
    justifyContent: 'center',
  },
  demolishButton: {
    paddingHorizontal: 16,
    paddingVertical: 12,
    backgroundColor: '#EF4444',
    borderRadius: 8,
    alignItems: 'center',
    justifyContent: 'center',
  },
});


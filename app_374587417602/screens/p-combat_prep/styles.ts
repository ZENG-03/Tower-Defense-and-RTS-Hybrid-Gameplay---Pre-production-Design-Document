

import { StyleSheet, Dimensions, Platform } from 'react-native';

const { width, height } = Dimensions.get('window');

export default StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: '#0F172A',
  },
  backgroundGradient: {
    flex: 1,
  },
  header: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    paddingHorizontal: 16,
    paddingVertical: 12,
    backgroundColor: 'rgba(59, 130, 246, 0.1)',
    borderBottomWidth: 1,
    borderBottomColor: '#334155',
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
  battleInfo: {
    alignItems: 'center',
  },
  battleAreaName: {
    color: '#F8FAFC',
    fontSize: 18,
    fontWeight: 'bold',
  },
  battleDifficulty: {
    color: '#CBD5E1',
    fontSize: 14,
  },
  resourceContainer: {
    gap: 8,
  },
  energyCard: {
    backgroundColor: '#F59E0B',
    borderRadius: 8,
    paddingHorizontal: 12,
    paddingVertical: 8,
    minWidth: 64,
  },
  energyLabel: {
    color: '#FFFFFF',
    fontSize: 12,
    opacity: 0.8,
  },
  energyAmount: {
    color: '#FFFFFF',
    fontSize: 14,
    fontWeight: 'bold',
  },
  mainContent: {
    flex: 1,
    flexDirection: 'row',
  },
  towerListPanel: {
    width: 256,
    backgroundColor: '#1E293B',
    borderRightWidth: 1,
    borderRightColor: '#334155',
    padding: 16,
  },
  panelHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    marginBottom: 16,
  },
  panelTitle: {
    color: '#F8FAFC',
    fontSize: 18,
    fontWeight: 'bold',
  },
  towerList: {
    flex: 1,
  },
  towerListItem: {
    backgroundColor: 'rgba(59, 130, 246, 0.1)',
    borderRadius: 8,
    padding: 12,
    marginBottom: 12,
    flexDirection: 'row',
    alignItems: 'center',
    gap: 12,
  },
  towerListItemSelected: {
    borderWidth: 2,
    borderColor: '#3B82F6',
    ...Platform.select({
      ios: {
        shadowColor: '#3B82F6',
        shadowOffset: { width: 0, height: 0 },
        shadowOpacity: 0.4,
        shadowRadius: 8,
      },
      android: {
        elevation: 8,
      },
    }),
  },
  towerIcon: {
    width: 48,
    height: 48,
    borderRadius: 8,
    alignItems: 'center',
    justifyContent: 'center',
  },
  towerInfo: {
    flex: 1,
  },
  towerName: {
    color: '#F8FAFC',
    fontSize: 14,
    fontWeight: '600',
    marginBottom: 2,
  },
  towerDescription: {
    color: '#CBD5E1',
    fontSize: 12,
    marginBottom: 2,
  },
  towerCost: {
    color: '#F59E0B',
    fontSize: 12,
  },
  defenseArea: {
    flex: 1,
    padding: 16,
  },
  defenseAreaHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    marginBottom: 16,
  },
  defenseAreaTitle: {
    color: '#F8FAFC',
    fontSize: 18,
    fontWeight: 'bold',
  },
  enemyInfo: {
    color: '#CBD5E1',
    fontSize: 14,
  },
  defenseGridContainer: {
    flex: 1,
    backgroundColor: '#1E293B',
    borderRadius: 8,
    padding: 16,
  },
  defenseGrid: {
    gap: 8,
  },
  gridRow: {
    flexDirection: 'row',
    gap: 8,
  },
  defensePoint: {
    flex: 1,
    height: 32,
    borderRadius: 4,
    borderWidth: 2,
    borderColor: '#475569',
    alignItems: 'center',
    justifyContent: 'center',
    flexDirection: 'row',
  },
  defensePointOccupied: {
    backgroundColor: '#10B981',
    borderColor: '#10B981',
  },
  defensePointSelected: {
    backgroundColor: '#3B82F6',
    borderColor: '#3B82F6',
    ...Platform.select({
      ios: {
        shadowColor: '#3B82F6',
        shadowOffset: { width: 0, height: 0 },
        shadowOpacity: 0.5,
        shadowRadius: 8,
      },
      android: {
        elevation: 8,
      },
    }),
  },
  pathMarker: {
    flex: 1,
    height: 32,
    borderRadius: 4,
    borderWidth: 2,
    borderColor: '#EF4444',
    backgroundColor: '#EF4444',
    alignItems: 'center',
    justifyContent: 'center',
  },
  startPoint: {
    flex: 1,
    height: 32,
    borderRadius: 4,
    borderWidth: 2,
    borderColor: '#F59E0B',
    backgroundColor: '#F59E0B',
    alignItems: 'center',
    justifyContent: 'center',
  },
  endPoint: {
    flex: 1,
    height: 32,
    borderRadius: 4,
    borderWidth: 2,
    borderColor: '#EF4444',
    backgroundColor: '#EF4444',
    alignItems: 'center',
    justifyContent: 'center',
  },
  towerLevel: {
    color: '#FFFFFF',
    fontSize: 10,
    marginLeft: 4,
    fontWeight: 'bold',
  },
  towerDetailPanel: {
    width: 256,
    backgroundColor: '#1E293B',
    borderLeftWidth: 1,
    borderLeftColor: '#334155',
    padding: 16,
  },
  towerDetailScroll: {
    flex: 1,
  },
  towerDetailContent: {
    backgroundColor: 'rgba(59, 130, 246, 0.1)',
    borderRadius: 8,
    padding: 16,
    marginBottom: 16,
  },
  towerDetailIcon: {
    width: 64,
    height: 64,
    borderRadius: 8,
    backgroundColor: '#475569',
    alignItems: 'center',
    justifyContent: 'center',
    alignSelf: 'center',
    marginBottom: 12,
  },
  towerDetailName: {
    color: '#F8FAFC',
    fontSize: 16,
    fontWeight: '600',
    textAlign: 'center',
    marginBottom: 8,
  },
  towerDetailDescription: {
    color: '#CBD5E1',
    fontSize: 14,
    textAlign: 'center',
    marginBottom: 12,
  },
  towerStats: {
    gap: 8,
  },
  statRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
  },
  statLabel: {
    color: '#CBD5E1',
    fontSize: 14,
  },
  statValue: {
    color: '#F8FAFC',
    fontSize: 14,
  },
  statValueCost: {
    color: '#F59E0B',
    fontSize: 14,
    fontWeight: '600',
  },
  towerActions: {
    gap: 12,
    marginBottom: 24,
  },
  actionButton: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 8,
    paddingVertical: 12,
    borderRadius: 8,
  },
  buildButton: {
    backgroundColor: '#10B981',
  },
  upgradeButton: {
    backgroundColor: '#8B5CF6',
  },
  sellButton: {
    backgroundColor: '#EF4444',
  },
  actionButtonDisabled: {
    opacity: 0.5,
  },
  actionButtonText: {
    color: '#FFFFFF',
    fontSize: 14,
    fontWeight: '600',
  },
  deployedTowersContainer: {
    gap: 12,
  },
  deployedTowersTitle: {
    color: '#F8FAFC',
    fontSize: 14,
    fontWeight: '600',
  },
  deployedTowersEmpty: {
    color: '#CBD5E1',
    fontSize: 12,
    textAlign: 'center',
  },
  deployedTowersList: {
    gap: 8,
  },
  deployedTowerItem: {
    color: '#CBD5E1',
    fontSize: 12,
  },
  battleControls: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    backgroundColor: '#1E293B',
    borderTopWidth: 1,
    borderTopColor: '#334155',
    padding: 16,
  },
  battleInfoSummary: {
    color: '#CBD5E1',
    fontSize: 14,
  },
  startBattleButton: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
    backgroundColor: '#3B82F6',
    paddingVertical: 12,
    paddingHorizontal: 32,
    borderRadius: 8,
    ...Platform.select({
      ios: {
        shadowColor: '#3B82F6',
        shadowOffset: { width: 0, height: 0 },
        shadowOpacity: 0.3,
        shadowRadius: 10,
      },
      android: {
        elevation: 8,
      },
    }),
  },
  startBattleButtonText: {
    color: '#FFFFFF',
    fontSize: 16,
    fontWeight: 'bold',
  },
});


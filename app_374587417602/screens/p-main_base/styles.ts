

import { StyleSheet, Platform } from 'react-native';

export default StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: '#0F172A',
  },
  backgroundGradient: {
    flex: 1,
  },
  playerHeader: {
    backgroundColor: 'rgba(59, 130, 246, 0.1)',
    borderBottomWidth: 1,
    borderBottomColor: '#334155',
    paddingHorizontal: 16,
    paddingVertical: 12,
  },
  playerInfo: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
  },
  playerBasic: {
    flexDirection: 'row',
    alignItems: 'center',
  },
  playerAvatarContainer: {
    marginRight: 12,
  },
  playerAvatarGradient: {
    width: 48,
    height: 48,
    borderRadius: 24,
    padding: 2,
  },
  playerAvatar: {
    width: 44,
    height: 44,
    borderRadius: 22,
  },
  playerDetails: {
    justifyContent: 'center',
  },
  playerName: {
    color: '#F8FAFC',
    fontSize: 18,
    fontWeight: '600',
    marginBottom: 2,
  },
  playerLevel: {
    color: '#CBD5E1',
    fontSize: 14,
  },
  resourcesDisplay: {
    flex: 1,
    marginLeft: 16,
  },
  resourcesList: {
    paddingRight: 16,
  },
  resourceCard: {
    borderRadius: 8,
    paddingHorizontal: 12,
    paddingVertical: 8,
    marginRight: 12,
    minWidth: 80,
    alignItems: 'center',
  },
  resourceName: {
    color: '#FFFFFF',
    fontSize: 12,
    opacity: 0.8,
    marginBottom: 2,
  },
  resourceAmount: {
    color: '#FFFFFF',
    fontSize: 14,
    fontWeight: 'bold',
    marginBottom: 2,
  },
  resourceProduction: {
    color: '#FFFFFF',
    fontSize: 12,
    opacity: 0.6,
  },
  mainContent: {
    flex: 1,
    flexDirection: 'row',
  },
  baseView: {
    flex: 1,
    padding: 16,
  },
  baseTitle: {
    color: '#F8FAFC',
    fontSize: 20,
    fontWeight: 'bold',
    marginBottom: 16,
  },
  buildingsGrid: {
    flexGrow: 1,
  },
  buildingsRow: {
    justifyContent: 'space-between',
    marginBottom: 12,
  },
  buildingCard: {
    backgroundColor: 'rgba(16, 185, 129, 0.2)',
    borderWidth: 1,
    borderColor: 'rgba(16, 185, 129, 0.3)',
    borderRadius: 12,
    padding: 12,
    width: '30%',
    alignItems: 'center',
    ...Platform.select({
      ios: {
        shadowColor: '#10B981',
        shadowOffset: { width: 0, height: 4 },
        shadowOpacity: 0.2,
        shadowRadius: 8,
      },
      android: {
        elevation: 4,
      },
    }),
  },
  buildingContent: {
    alignItems: 'center',
  },
  buildingName: {
    color: '#F8FAFC',
    fontSize: 14,
    fontWeight: '600',
    marginTop: 8,
    textAlign: 'center',
  },
  buildingLevel: {
    color: '#CBD5E1',
    fontSize: 12,
    marginTop: 2,
  },
  buildingProduction: {
    color: '#CBD5E1',
    fontSize: 12,
    marginTop: 2,
  },
  progressBarContainer: {
    width: '100%',
    height: 4,
    backgroundColor: '#6B7280',
    borderRadius: 2,
    marginTop: 8,
    overflow: 'hidden',
  },
  progressBar: {
    height: '100%',
    borderRadius: 2,
  },
  upgradeTime: {
    color: '#F59E0B',
    fontSize: 12,
    marginTop: 4,
  },
  emptyBuilding: {
    borderWidth: 2,
    borderColor: '#6B7280',
    borderStyle: 'dashed',
    borderRadius: 12,
    padding: 12,
    width: '30%',
    alignItems: 'center',
    justifyContent: 'center',
    minHeight: 100,
  },
  taskPanel: {
    width: 256,
    backgroundColor: 'rgba(30, 41, 59, 0.9)',
    borderLeftWidth: 1,
    borderLeftColor: '#334155',
    padding: 16,
  },
  taskPanelHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    marginBottom: 16,
  },
  taskPanelTitle: {
    color: '#F8FAFC',
    fontSize: 18,
    fontWeight: 'bold',
  },
  tasksList: {
    marginBottom: 24,
  },
  taskCard: {
    backgroundColor: 'rgba(59, 130, 246, 0.1)',
    borderWidth: 1,
    borderRadius: 8,
    padding: 12,
    marginBottom: 12,
  },
  taskHeader: {
    flexDirection: 'row',
    alignItems: 'flex-start',
    justifyContent: 'space-between',
    marginBottom: 8,
  },
  taskTitle: {
    color: '#F8FAFC',
    fontSize: 14,
    fontWeight: '600',
    flex: 1,
    marginRight: 8,
  },
  taskStatus: {
    fontSize: 12,
    fontWeight: '500',
  },
  taskDescription: {
    color: '#CBD5E1',
    fontSize: 12,
    marginBottom: 8,
  },
  taskProgressContainer: {
    width: '100%',
    height: 4,
    backgroundColor: '#6B7280',
    borderRadius: 2,
    overflow: 'hidden',
  },
  taskProgressBar: {
    height: '100%',
    borderRadius: 2,
  },
  explorationProgress: {
    backgroundColor: 'rgba(59, 130, 246, 0.1)',
    borderRadius: 8,
    padding: 12,
  },
  explorationHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    marginBottom: 8,
  },
  explorationTitle: {
    color: '#F8FAFC',
    fontSize: 14,
    fontWeight: '600',
  },
  explorationPercentage: {
    color: '#F59E0B',
    fontSize: 12,
  },
  explorationProgressContainer: {
    width: '100%',
    height: 4,
    backgroundColor: '#6B7280',
    borderRadius: 2,
    marginBottom: 8,
    overflow: 'hidden',
  },
  explorationProgressBar: {
    height: '100%',
    backgroundColor: '#F59E0B',
    borderRadius: 2,
  },
  explorationDetails: {
    color: '#CBD5E1',
    fontSize: 12,
  },
  notificationArea: {
    backgroundColor: '#1E293B',
    borderTopWidth: 1,
    borderTopColor: '#334155',
    paddingHorizontal: 16,
    paddingVertical: 8,
  },
  notificationScroll: {
    paddingRight: 16,
  },
  notificationItem: {
    flexDirection: 'row',
    alignItems: 'center',
    paddingHorizontal: 8,
    paddingVertical: 4,
    marginRight: 16,
    borderRadius: 4,
  },
  notificationText: {
    color: '#CBD5E1',
    fontSize: 14,
    marginLeft: 8,
  },
});


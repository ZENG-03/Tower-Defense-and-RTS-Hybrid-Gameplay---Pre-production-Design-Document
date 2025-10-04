

import { StyleSheet, Platform } from 'react-native';

export default StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: '#0F172A',
  },
  backgroundGradient: {
    flex: 1,
  },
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
  pageTitle: {
    fontSize: 20,
    fontWeight: 'bold',
    color: '#F8FAFC',
  },
  headerRight: {
    flexDirection: 'row',
    alignItems: 'center',
  },
  headerRightText: {
    fontSize: 14,
    color: '#CBD5E1',
    marginLeft: 4,
  },
  mainContent: {
    flex: 1,
  },
  mainContentContainer: {
    padding: 16,
    paddingBottom: 32,
  },
  section: {
    marginBottom: 24,
  },
  sectionTitle: {
    fontSize: 18,
    fontWeight: 'bold',
    color: '#F8FAFC',
    marginBottom: 16,
  },
  resourceList: {
    gap: 16,
  },
  resourceCard: {
    backgroundColor: 'rgba(59, 130, 246, 0.1)',
    borderRadius: 12,
    padding: 16,
    borderWidth: 1,
    ...Platform.select({
      ios: {
        shadowColor: '#3B82F6',
        shadowOffset: { width: 0, height: 4 },
        shadowOpacity: 0.15,
        shadowRadius: 20,
      },
      android: {
        elevation: 4,
      },
    }),
  },
  resourceCardHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    marginBottom: 12,
  },
  resourceCardLeft: {
    flexDirection: 'row',
    alignItems: 'center',
    flex: 1,
  },
  resourceIcon: {
    width: 48,
    height: 48,
    borderRadius: 24,
    alignItems: 'center',
    justifyContent: 'center',
    marginRight: 12,
  },
  resourceName: {
    fontSize: 18,
    fontWeight: 'bold',
    color: '#F8FAFC',
  },
  resourceDescription: {
    fontSize: 14,
    color: '#CBD5E1',
    marginTop: 2,
  },
  resourceCardRight: {
    alignItems: 'flex-end',
  },
  resourceCurrent: {
    fontSize: 20,
    fontWeight: 'bold',
    color: '#F8FAFC',
  },
  resourceMax: {
    fontSize: 14,
    color: '#CBD5E1',
    marginTop: 2,
  },
  progressBarContainer: {
    marginBottom: 12,
  },
  progressBarBackground: {
    width: '100%',
    height: 8,
    backgroundColor: '#4B5563',
    borderRadius: 4,
    overflow: 'hidden',
  },
  progressBarFill: {
    height: '100%',
    borderRadius: 4,
  },
  progressBarFull: {
    opacity: 0.8,
  },
  resourceCardFooter: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
  },
  productionInfo: {
    flexDirection: 'row',
    alignItems: 'center',
  },
  productionText: {
    fontSize: 14,
    color: '#CBD5E1',
    marginLeft: 8,
  },
  productionTextFull: {
    fontSize: 14,
    color: '#EF4444',
    marginLeft: 8,
  },
  detailInfo: {
    flexDirection: 'row',
    alignItems: 'center',
  },
  detailText: {
    fontSize: 14,
    color: '#CBD5E1',
    marginLeft: 4,
  },
  warehouseCard: {
    backgroundColor: 'rgba(16, 185, 129, 0.1)',
    borderRadius: 12,
    padding: 16,
    borderWidth: 1,
    borderColor: 'rgba(16, 185, 129, 0.3)',
  },
  warehouseCardHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    marginBottom: 16,
  },
  warehouseCardLeft: {
    flexDirection: 'row',
    alignItems: 'center',
    flex: 1,
  },
  warehouseIcon: {
    width: 48,
    height: 48,
    borderRadius: 24,
    alignItems: 'center',
    justifyContent: 'center',
    marginRight: 12,
  },
  warehouseName: {
    fontSize: 18,
    fontWeight: 'bold',
    color: '#F8FAFC',
  },
  warehouseDescription: {
    fontSize: 14,
    color: '#CBD5E1',
    marginTop: 2,
  },
  warehouseCardRight: {
    alignItems: 'flex-end',
  },
  warehouseBonus: {
    fontSize: 18,
    fontWeight: 'bold',
    color: '#F8FAFC',
  },
  warehouseBonusLabel: {
    fontSize: 14,
    color: '#CBD5E1',
    marginTop: 2,
  },
  warehouseStats: {
    flexDirection: 'row',
    gap: 12,
  },
  warehouseStatItem: {
    flex: 1,
    backgroundColor: '#1E293B',
    borderRadius: 8,
    padding: 12,
    borderWidth: 1,
    borderColor: '#334155',
  },
  warehouseStatLabel: {
    fontSize: 14,
    color: '#CBD5E1',
    marginBottom: 4,
  },
  warehouseStatValue: {
    fontSize: 16,
    fontWeight: 'bold',
    color: '#F8FAFC',
  },
  sourceCardList: {
    gap: 16,
  },
  sourceCard: {
    backgroundColor: 'rgba(59, 130, 246, 0.1)',
    borderRadius: 12,
    padding: 16,
    borderWidth: 1,
  },
  sourceCardHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    marginBottom: 12,
  },
  sourceCardTitle: {
    fontSize: 18,
    fontWeight: 'bold',
    color: '#F8FAFC',
    marginLeft: 8,
  },
  sourceList: {
    gap: 12,
  },
  sourceItem: {
    backgroundColor: 'rgba(16, 185, 129, 0.1)',
    borderRadius: 8,
    padding: 12,
    borderWidth: 1,
    borderColor: 'rgba(16, 185, 129, 0.2)',
  },
  sourceItemHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    marginBottom: 8,
  },
  sourceItemName: {
    fontSize: 16,
    fontWeight: '600',
    color: '#F8FAFC',
  },
  sourceItemPercentage: {
    fontSize: 14,
    color: '#CBD5E1',
  },
  sourceProgressContainer: {
    marginBottom: 4,
  },
  sourceProgressBackground: {
    width: '100%',
    height: 8,
    backgroundColor: '#4B5563',
    borderRadius: 4,
    overflow: 'hidden',
  },
  sourceProgressFill: {
    height: '100%',
    borderRadius: 4,
  },
  sourceItemDescription: {
    fontSize: 12,
    color: '#CBD5E1',
  },
  suggestionsList: {
    gap: 12,
  },
  warningSuggestion: {
    backgroundColor: 'rgba(59, 130, 246, 0.1)',
    borderRadius: 12,
    padding: 16,
    borderWidth: 1,
    borderColor: 'rgba(239, 68, 68, 0.2)',
  },
  infoSuggestion: {
    backgroundColor: 'rgba(59, 130, 246, 0.1)',
    borderRadius: 12,
    padding: 16,
    borderWidth: 1,
    borderColor: 'rgba(6, 182, 212, 0.2)',
  },
  suggestionContent: {
    flexDirection: 'row',
    alignItems: 'flex-start',
  },
  suggestionTextContainer: {
    flex: 1,
    marginLeft: 12,
  },
  suggestionTitle: {
    fontSize: 18,
    fontWeight: 'bold',
    color: '#F8FAFC',
    marginBottom: 4,
  },
  suggestionDescription: {
    fontSize: 14,
    color: '#CBD5E1',
    lineHeight: 20,
  },
});




import { StyleSheet, Dimensions, Platform } from 'react-native';

const { width } = Dimensions.get('window');
const TECH_DETAIL_PANEL_WIDTH = 320;
const TECH_TREE_SECTION_WIDTH = width - TECH_DETAIL_PANEL_WIDTH;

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
  },
  headerGradient: {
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
    alignItems: 'center',
    justifyContent: 'center',
    borderWidth: 1,
    borderColor: '#334155',
    marginRight: 12,
  },
  headerTitleContainer: {
    flex: 1,
  },
  pageTitle: {
    color: '#F8FAFC',
    fontSize: 20,
    fontWeight: 'bold',
    lineHeight: 24,
  },
  researchQueueStatus: {
    color: '#CBD5E1',
    fontSize: 14,
    lineHeight: 18,
    marginTop: 2,
  },
  headerRight: {
    alignItems: 'flex-end',
  },
  unlockedTechCount: {
    color: '#F8FAFC',
    fontSize: 16,
    fontWeight: '600',
    lineHeight: 20,
  },
  researchPoints: {
    color: '#CBD5E1',
    fontSize: 14,
    lineHeight: 18,
    marginTop: 2,
  },
  mainContent: {
    flex: 1,
    flexDirection: 'row',
  },
  techTreeSection: {
    width: TECH_TREE_SECTION_WIDTH,
    flex: 1,
  },
  techTreeScrollView: {
    flex: 1,
  },
  techTreeScrollContent: {
    padding: 16,
  },
  categoryScrollView: {
    marginBottom: 16,
  },
  categoryScrollContent: {
    paddingRight: 16,
  },
  categoryButton: {
    paddingHorizontal: 16,
    paddingVertical: 8,
    borderRadius: 8,
    marginRight: 8,
    backgroundColor: '#1E293B',
    borderWidth: 1,
    borderColor: '#334155',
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
  categoryButtonActive: {
    backgroundColor: 'transparent',
    borderColor: 'transparent',
  },
  categoryButtonGradient: {
    paddingHorizontal: 16,
    paddingVertical: 8,
    borderRadius: 8,
    ...Platform.select({
      ios: {
        shadowColor: '#3B82F6',
        shadowOffset: { width: 0, height: 4 },
        shadowOpacity: 0.4,
        shadowRadius: 8,
      },
      android: {
        elevation: 4,
      },
    }),
  },
  categoryButtonText: {
    color: '#CBD5E1',
    fontSize: 14,
    fontWeight: '500',
    lineHeight: 18,
  },
  categoryButtonTextActive: {
    color: '#FFFFFF',
    fontSize: 14,
    fontWeight: '500',
    lineHeight: 18,
  },
  currentResearchContainer: {
    marginBottom: 16,
    borderRadius: 8,
    overflow: 'hidden',
    borderWidth: 1,
    borderColor: 'rgba(245, 158, 11, 0.2)',
  },
  currentResearchGradient: {
    padding: 16,
  },
  currentResearchHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    marginBottom: 8,
  },
  currentResearchTitle: {
    color: '#F8FAFC',
    fontSize: 18,
    fontWeight: 'bold',
    lineHeight: 22,
  },
  currentResearchBadge: {
    backgroundColor: '#F59E0B',
    paddingHorizontal: 8,
    paddingVertical: 4,
    borderRadius: 12,
  },
  currentResearchBadgeText: {
    color: '#FFFFFF',
    fontSize: 12,
    fontWeight: '500',
    lineHeight: 16,
  },
  currentResearchContent: {
    flexDirection: 'row',
    alignItems: 'center',
  },
  currentResearchIcon: {
    width: 48,
    height: 48,
    borderRadius: 8,
    backgroundColor: '#F59E0B',
    alignItems: 'center',
    justifyContent: 'center',
    marginRight: 12,
  },
  currentResearchInfo: {
    flex: 1,
  },
  currentResearchTechName: {
    color: '#F8FAFC',
    fontSize: 16,
    fontWeight: '600',
    lineHeight: 20,
  },
  currentResearchTime: {
    color: '#CBD5E1',
    fontSize: 14,
    lineHeight: 18,
    marginTop: 2,
  },
  progressBarContainer: {
    marginTop: 8,
  },
  progressBarBackground: {
    width: '100%',
    height: 8,
    backgroundColor: '#475569',
    borderRadius: 4,
    overflow: 'hidden',
  },
  progressBarFill: {
    height: '100%',
    backgroundColor: '#F59E0B',
    borderRadius: 4,
  },
  speedUpButton: {
    backgroundColor: '#8B5CF6',
    paddingHorizontal: 12,
    paddingVertical: 6,
    borderRadius: 8,
    flexDirection: 'row',
    alignItems: 'center',
    marginLeft: 8,
  },
  speedUpButtonText: {
    color: '#FFFFFF',
    fontSize: 14,
    fontWeight: '500',
    lineHeight: 18,
    marginLeft: 4,
  },
  techTreeGrid: {
    gap: 24,
  },
  techRow: {
    gap: 16,
  },
  techRowTitle: {
    color: '#F8FAFC',
    fontSize: 18,
    fontWeight: '600',
    lineHeight: 22,
  },
  techRowContent: {
    flexDirection: 'row',
    justifyContent: 'center',
    gap: 24,
    flexWrap: 'wrap',
  },
  techDetailPanel: {
    width: TECH_DETAIL_PANEL_WIDTH,
    borderLeftWidth: 1,
    borderLeftColor: '#334155',
  },
  techDetailGradient: {
    flex: 1,
    padding: 16,
  },
  techDetailHeader: {
    marginBottom: 16,
  },
  techDetailTitle: {
    color: '#F8FAFC',
    fontSize: 18,
    fontWeight: 'bold',
    lineHeight: 22,
  },
});


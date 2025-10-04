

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
  pageTitle: {
    color: '#F8FAFC',
    fontSize: 20,
    fontWeight: 'bold',
  },
  taskCount: {
    color: '#CBD5E1',
    fontSize: 14,
  },
  tabContainer: {
    backgroundColor: '#1E293B',
    borderBottomWidth: 1,
    borderBottomColor: '#334155',
    paddingVertical: 12,
  },
  tabScrollView: {
    paddingHorizontal: 16,
  },
  tab: {
    marginRight: 8,
    borderRadius: 8,
    overflow: 'hidden',
  },
  tabActive: {
    ...Platform.select({
      ios: {
        shadowColor: '#3B82F6',
        shadowOffset: { width: 0, height: 4 },
        shadowOpacity: 0.4,
        shadowRadius: 8,
      },
      android: {
        elevation: 8,
      },
    }),
  },
  tabInactive: {
    backgroundColor: 'rgba(30, 41, 59, 0.5)',
  },
  tabActiveGradient: {
    paddingHorizontal: 16,
    paddingVertical: 8,
  },
  tabActiveText: {
    color: '#FFFFFF',
    fontSize: 14,
    fontWeight: '600',
  },
  tabInactiveText: {
    color: '#CBD5E1',
    fontSize: 14,
    fontWeight: '600',
    paddingHorizontal: 16,
    paddingVertical: 8,
  },
  content: {
    flex: 1,
  },
  taskList: {
    padding: 16,
  },
});


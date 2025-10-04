

import { StyleSheet } from 'react-native';

export default StyleSheet.create({
  container: {
    borderRadius: 8,
    overflow: 'hidden',
  },
  gradient: {
    padding: 16,
  },
  title: {
    color: '#F8FAFC',
    fontSize: 18,
    fontWeight: 'bold',
    lineHeight: 22,
    marginBottom: 12,
  },
  queueContainer: {
    gap: 8,
  },
  queueItem: {
    flexDirection: 'row',
    alignItems: 'center',
    backgroundColor: '#1E293B',
    padding: 8,
    borderRadius: 6,
    gap: 12,
  },
  queueItemInactive: {
    opacity: 0.6,
  },
  queueItemNumberActive: {
    width: 32,
    height: 32,
    borderRadius: 4,
    backgroundColor: '#F59E0B',
    alignItems: 'center',
    justifyContent: 'center',
  },
  queueItemNumberInactive: {
    width: 32,
    height: 32,
    borderRadius: 4,
    backgroundColor: '#6B7280',
    alignItems: 'center',
    justifyContent: 'center',
  },
  queueItemNumberText: {
    color: '#FFFFFF',
    fontSize: 12,
    fontWeight: 'bold',
    lineHeight: 16,
  },
  queueItemContent: {
    flex: 1,
    gap: 2,
  },
  queueItemTechName: {
    color: '#F8FAFC',
    fontSize: 14,
    fontWeight: '500',
    lineHeight: 18,
  },
  queueItemTime: {
    color: '#CBD5E1',
    fontSize: 12,
    lineHeight: 16,
  },
});


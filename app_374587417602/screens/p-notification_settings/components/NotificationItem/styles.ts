

import { StyleSheet, Platform } from 'react-native';

export default StyleSheet.create({
  container: {
    borderRadius: 12,
    borderWidth: 1,
    borderColor: 'rgba(59, 130, 246, 0.2)',
    padding: 16,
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
  disabledContainer: {
    opacity: 0.6,
    borderColor: 'rgba(59, 130, 246, 0.1)',
  },
  content: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
  },
  leftSection: {
    flexDirection: 'row',
    alignItems: 'center',
    flex: 1,
  },
  iconContainer: {
    width: 40,
    height: 40,
    borderRadius: 8,
    alignItems: 'center',
    justifyContent: 'center',
    marginRight: 12,
  },
  textContainer: {
    flex: 1,
  },
  title: {
    color: '#F8FAFC',
    fontSize: 16,
    fontWeight: '600',
    marginBottom: 4,
  },
  description: {
    color: '#CBD5E1',
    fontSize: 14,
    lineHeight: 18,
  },
  disabledText: {
    color: '#94A3B8',
  },
  disabledDescription: {
    color: '#64748B',
  },
  switchContainer: {
    marginLeft: 12,
  },
});


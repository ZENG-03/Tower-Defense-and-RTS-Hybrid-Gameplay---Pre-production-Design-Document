

import { StyleSheet, Platform } from 'react-native';

export default StyleSheet.create({
  container: {
    flex: 1,
    backgroundColor: '#0F172A',
  },
  backgroundGradient: {
    flex: 1,
  },
  
  // NPC信息头部
  npcHeader: {
    backgroundColor: 'rgba(59, 130, 246, 0.1)',
    borderBottomWidth: 1,
    borderBottomColor: '#334155',
    paddingHorizontal: 16,
    paddingVertical: 12,
  },
  npcInfo: {
    flexDirection: 'row',
    alignItems: 'center',
  },
  npcAvatarContainer: {
    width: 64,
    height: 64,
    borderRadius: 32,
    padding: 4,
    marginRight: 16,
  },
  npcAvatar: {
    width: 56,
    height: 56,
    borderRadius: 28,
  },
  npcDetails: {
    flex: 1,
  },
  npcName: {
    color: '#F8FAFC',
    fontSize: 20,
    fontWeight: 'bold',
    marginBottom: 4,
  },
  npcTitle: {
    color: '#CBD5E1',
    fontSize: 14,
    marginBottom: 8,
  },
  
  // 好感度
  favorabilitySection: {
    marginTop: 8,
  },
  favorabilityHeader: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginBottom: 4,
  },
  favorabilityLabel: {
    color: '#CBD5E1',
    fontSize: 12,
  },
  favorabilityValue: {
    color: '#F59E0B',
    fontSize: 12,
    fontWeight: '600',
  },
  favorabilityBar: {
    width: '100%',
    height: 8,
    backgroundColor: '#4B5563',
    borderRadius: 4,
    overflow: 'hidden',
  },
  favorabilityProgress: {
    height: '100%',
    borderRadius: 4,
  },
  favorabilityLevel: {
    color: '#CBD5E1',
    fontSize: 12,
    marginTop: 4,
  },
  
  // 对话区域
  dialogueArea: {
    flex: 1,
    paddingHorizontal: 16,
    paddingVertical: 16,
  },
  npcDialogueContainer: {
    flexDirection: 'row',
    alignItems: 'flex-start',
    marginBottom: 16,
  },
  npcDialogueIcon: {
    width: 32,
    height: 32,
    backgroundColor: '#8B5CF6',
    borderRadius: 16,
    alignItems: 'center',
    justifyContent: 'center',
    marginRight: 12,
    flexShrink: 0,
  },
  npcDialogueBubble: {
    backgroundColor: 'rgba(59, 130, 246, 0.1)',
    borderWidth: 1,
    borderColor: 'rgba(59, 130, 246, 0.3)',
    borderRadius: 16,
    borderTopLeftRadius: 8,
    padding: 16,
    maxWidth: '80%',
  },
  npcDialogueText: {
    color: '#F8FAFC',
    fontSize: 14,
    lineHeight: 20,
  },
  
  // 对话选项
  playerOptions: {
    gap: 12,
  },
  dialogueOption: {
    width: '100%',
    padding: 12,
    borderRadius: 12,
    borderWidth: 1,
    borderColor: 'rgba(59, 130, 246, 0.3)',
    backgroundColor: 'transparent',
  },
  dialogueOptionText: {
    color: '#F8FAFC',
    fontSize: 14,
  },
  
  // 功能按钮
  functionButtons: {
    backgroundColor: '#1E293B',
    borderTopWidth: 1,
    borderTopColor: '#334155',
    paddingHorizontal: 16,
    paddingVertical: 16,
  },
  functionButtonsRow: {
    flexDirection: 'row',
    gap: 12,
    marginBottom: 12,
  },
  functionButton: {
    flex: 1,
    borderRadius: 12,
    padding: 12,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 8,
    ...Platform.select({
      ios: {
        shadowColor: '#000',
        shadowOffset: { width: 0, height: 2 },
        shadowOpacity: 0.1,
        shadowRadius: 4,
      },
      android: {
        elevation: 4,
      },
    }),
  },
  taskButtonStyle: {
    backgroundColor: '#3B82F6',
  },
  tradeButtonStyle: {
    backgroundColor: '#10B981',
  },
  skillButtonStyle: {
    backgroundColor: '#8B5CF6',
  },
  recruitButtonStyle: {
    backgroundColor: '#F59E0B',
  },
  functionButtonText: {
    color: '#FFFFFF',
    fontSize: 16,
    fontWeight: '600',
  },
  
  // 离开按钮
  leaveSection: {
    backgroundColor: '#0F172A',
    borderTopWidth: 1,
    borderTopColor: '#334155',
    paddingHorizontal: 16,
    paddingVertical: 16,
  },
  leaveButton: {
    width: '100%',
    backgroundColor: '#EF4444',
    borderRadius: 12,
    padding: 12,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 8,
  },
  leaveButtonText: {
    color: '#FFFFFF',
    fontSize: 16,
    fontWeight: '600',
  },
  
  // 好感度变化提示
  favorabilityChangeNotification: {
    position: 'absolute',
    top: 80,
    left: '50%',
    transform: [{ translateX: -50 }],
    paddingHorizontal: 16,
    paddingVertical: 8,
    borderRadius: 8,
    zIndex: 1000,
  },
  favorabilityChangePositive: {
    backgroundColor: '#10B981',
  },
  favorabilityChangeNegative: {
    backgroundColor: '#EF4444',
  },
  favorabilityChangeText: {
    color: '#FFFFFF',
    fontSize: 14,
    fontWeight: '600',
  },
  
  // 模态面板
  modalOverlay: {
    flex: 1,
    justifyContent: 'flex-end',
  },
  modalBackground: {
    position: 'absolute',
    top: 0,
    left: 0,
    right: 0,
    bottom: 0,
    backgroundColor: 'rgba(0, 0, 0, 0.5)',
  },
  modalContent: {
    backgroundColor: '#1E293B',
    borderTopLeftRadius: 24,
    borderTopRightRadius: 24,
    maxHeight: '80%',
    paddingHorizontal: 24,
    paddingTop: 24,
    paddingBottom: 40,
  },
  modalHeader: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginBottom: 16,
  },
  modalTitle: {
    color: '#F8FAFC',
    fontSize: 20,
    fontWeight: 'bold',
  },
  modalScroll: {
    flex: 1,
  },
  
  // 任务面板
  taskCard: {
    backgroundColor: 'rgba(59, 130, 246, 0.1)',
    borderWidth: 1,
    borderColor: 'rgba(59, 130, 246, 0.2)',
    borderRadius: 12,
    padding: 16,
    marginBottom: 12,
  },
  taskTitle: {
    color: '#F8FAFC',
    fontSize: 16,
    fontWeight: '600',
    marginBottom: 8,
  },
  taskDescription: {
    color: '#CBD5E1',
    fontSize: 14,
    lineHeight: 20,
    marginBottom: 12,
  },
  taskFooter: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
  },
  taskReward: {
    color: '#F59E0B',
    fontSize: 14,
  },
  taskButton: {
    backgroundColor: '#3B82F6',
    paddingHorizontal: 16,
    paddingVertical: 8,
    borderRadius: 8,
  },
  taskButtonDisabled: {
    backgroundColor: '#4B5563',
  },
  taskButtonText: {
    color: '#FFFFFF',
    fontSize: 14,
    fontWeight: '600',
  },
  
  // 交易面板
  tradeCard: {
    backgroundColor: 'rgba(59, 130, 246, 0.1)',
    borderWidth: 1,
    borderColor: 'rgba(16, 185, 129, 0.2)',
    borderRadius: 12,
    padding: 16,
    marginBottom: 12,
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
  },
  tradeItemInfo: {
    flexDirection: 'row',
    alignItems: 'center',
    flex: 1,
  },
  tradeItemDetails: {
    marginLeft: 12,
    flex: 1,
  },
  tradeItemName: {
    color: '#F8FAFC',
    fontSize: 16,
    fontWeight: '600',
    marginBottom: 4,
  },
  tradeItemDescription: {
    color: '#CBD5E1',
    fontSize: 14,
  },
  tradeItemPrice: {
    alignItems: 'flex-end',
  },
  tradePrice: {
    color: '#F59E0B',
    fontSize: 16,
    fontWeight: 'bold',
    marginBottom: 4,
  },
  tradeButton: {
    backgroundColor: '#10B981',
    paddingHorizontal: 12,
    paddingVertical: 4,
    borderRadius: 4,
  },
  tradeButtonDisabled: {
    backgroundColor: '#4B5563',
  },
  tradeButtonText: {
    color: '#FFFFFF',
    fontSize: 14,
    fontWeight: '600',
  },
  
  // 技能面板
  skillCard: {
    backgroundColor: 'rgba(59, 130, 246, 0.1)',
    borderWidth: 1,
    borderColor: 'rgba(139, 92, 246, 0.2)',
    borderRadius: 12,
    padding: 16,
    marginBottom: 12,
  },
  skillTitle: {
    color: '#F8FAFC',
    fontSize: 16,
    fontWeight: '600',
    marginBottom: 8,
  },
  skillDescription: {
    color: '#CBD5E1',
    fontSize: 14,
    lineHeight: 20,
    marginBottom: 12,
  },
  skillFooter: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
  },
  skillRequirement: {
    color: '#8B5CF6',
    fontSize: 14,
  },
  skillButton: {
    backgroundColor: '#8B5CF6',
    paddingHorizontal: 16,
    paddingVertical: 8,
    borderRadius: 8,
  },
  skillButtonDisabled: {
    backgroundColor: '#4B5563',
  },
  skillButtonText: {
    color: '#FFFFFF',
    fontSize: 14,
    fontWeight: '600',
  },
  
  // 招募面板
  recruitCard: {
    backgroundColor: 'rgba(59, 130, 246, 0.1)',
    borderWidth: 1,
    borderColor: 'rgba(245, 158, 11, 0.2)',
    borderRadius: 12,
    padding: 24,
    alignItems: 'center',
  },
  recruitIcon: {
    marginBottom: 16,
  },
  recruitTitle: {
    color: '#F8FAFC',
    fontSize: 20,
    fontWeight: 'bold',
    textAlign: 'center',
    marginBottom: 8,
  },
  recruitDescription: {
    color: '#CBD5E1',
    fontSize: 14,
    lineHeight: 20,
    textAlign: 'center',
    marginBottom: 24,
  },
  recruitFavorability: {
    width: '100%',
    marginBottom: 24,
  },
  recruitFavorabilityRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
    marginBottom: 8,
  },
  recruitFavorabilityLabel: {
    color: '#CBD5E1',
    fontSize: 14,
  },
  recruitFavorabilityValue: {
    color: '#F59E0B',
    fontSize: 14,
    fontWeight: '600',
  },
  recruitFavorabilityBar: {
    width: '100%',
    height: 8,
    backgroundColor: '#4B5563',
    borderRadius: 4,
    overflow: 'hidden',
  },
  recruitFavorabilityProgress: {
    height: '100%',
    backgroundColor: '#F59E0B',
    borderRadius: 4,
  },
  recruitButton: {
    width: '100%',
    backgroundColor: '#F59E0B',
    paddingVertical: 12,
    borderRadius: 8,
    alignItems: 'center',
  },
  recruitButtonText: {
    color: '#FFFFFF',
    fontSize: 16,
    fontWeight: '600',
  },
});


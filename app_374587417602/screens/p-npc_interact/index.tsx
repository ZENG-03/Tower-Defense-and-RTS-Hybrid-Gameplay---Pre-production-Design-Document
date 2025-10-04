import React, { useState, useEffect } from 'react';
import { View, Text, ScrollView, TouchableOpacity, Image, Modal, Alert, } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useRouter, useLocalSearchParams } from 'expo-router';
import { FontAwesome5, FontAwesome6 } from '@expo/vector-icons';
import { LinearGradient } from 'expo-linear-gradient';
import styles from './styles';
import npcDataAll from '../../data/npcs.json';
import playerResources from '../../services/playerResources';
import claimRegistry from '../../services/claimRegistry';
import inventoryService from '../../services/inventory';
import toastService from '../../services/toast';

interface NPCData {
  name: string;
  title: string;
  avatar: string;
  favorability: number;
  dialogue: string;
}

interface DialogueOption {
  text: string;
  id: string;
}

interface Task {
  id: string;
  title: string;
  description: string;
  reward: string;
  isAccepted: boolean;
}

interface TradeItem {
  id: string;
  name: string;
  description: string;
  price: string;
  icon: string;
  isPurchased: boolean;
}

interface Skill {
  id: string;
  name: string;
  description: string;
  requirement: number;
  isLearned: boolean;
}

const NPCInteractScreen: React.FC = () => {
  const router = useRouter();
  const params = useLocalSearchParams();
  
  const [npcData, setNpcData] = useState<NPCData>({
    name: '老科学家 伊莱亚斯',
    title: '蓝域研究中心主任',
    avatar: 'https://s.coze.cn/image/YhBefuMfa-8/',
    favorability: 75,
    dialogue: '欢迎来到我的研究室，指挥官！我是伊莱亚斯，这里的负责人。最近蓝域世界出现了一些异常现象，我需要你的帮助来调查。'
  });

  const [dialogueOptions, setDialogueOptions] = useState<DialogueOption[]>([
    { id: '1', text: '我很乐意帮助您，伊莱亚斯博士。有什么我可以做的吗？' },
    { id: '2', text: '异常现象？具体是什么情况？' },
    { id: '3', text: '我现在有点忙，能不能稍后再说？' }
  ]);

  const [isTaskPanelVisible, setIsTaskPanelVisible] = useState(false);
  const [isTradePanelVisible, setIsTradePanelVisible] = useState(false);
  const [isSkillPanelVisible, setIsSkillPanelVisible] = useState(false);
  const [isRecruitPanelVisible, setIsRecruitPanelVisible] = useState(false);

  const [tasks, setTasks] = useState<Task[]>([
    {
      id: '1',
      title: '【主线】异常能量调查',
      description: '调查蓝域东部区域的异常能量波动，收集样本并分析原因。',
      reward: '1000金属, 500能源',
      isAccepted: false
    },
    {
      id: '2',
      title: '【支线】数据收集',
      description: '帮助收集研究所需的数据样本，提升研究进度。',
      reward: '500金属, 研究点+10',
      isAccepted: false
    }
  ]);

  const [tradeItems, setTradeItems] = useState<TradeItem[]>([
    {
      id: '1',
      name: '能量芯片',
      description: '提升能源生产效率',
      price: '500金属',
      icon: 'microchip',
      isPurchased: false
    },
    {
      id: '2',
      name: '研究样本',
      description: '加速科技研发',
      price: '300能源',
      icon: 'flask',
      isPurchased: false
    }
  ]);

  const [skills, setSkills] = useState<Skill[]>([
    {
      id: '1',
      name: '高级能源管理',
      description: '提升所有能源设施的效率20%',
      requirement: 80,
      isLearned: false
    },
    {
      id: '2',
      name: '数据分析',
      description: '加速科技研发速度15%',
      requirement: 60,
      isLearned: false
    }
  ]);

  const [favorabilityChange, setFavorabilityChange] = useState<number | null>(null);

  useEffect(() => {
    if (params.npcId) {
      loadNPCData(params.npcId as string);
    }
  }, [params.npcId]);

  const loadNPCData = (npcId: string) => {
    const list = (npcDataAll as any).npcs || [];
    const npc = list.find((n: any) => n.npcId === npcId) || list[0];
    if (npc) {
      setNpcData({
        name: npc.name,
        title: npc.title,
        avatar: npc.avatar,
        favorability: npc.favorability || 50,
        dialogue: npc.dialogueTree?.start?.text || ''
      });
      // set dialogue options from start node
      const opts = npc.dialogueTree?.start?.options || [];
      setDialogueOptions(opts.map((o: any, idx: number) => ({ id: o.id || String(idx+1), text: o.text })));
      // store current npc and its tree
      setCurrentNpcTree(npc.dialogueTree || {});
      setCurrentNpcId(npc.npcId);
    }
  };

  const getFavorabilityLevel = (favorability: number): string => {
    if (favorability >= 90) return '亲密';
    if (favorability >= 70) return '友好';
    if (favorability >= 50) return '熟悉';
    if (favorability >= 30) return '认识';
    return '陌生';
  };

  const updateFavorability = (change: number) => {
    setNpcData(prev => {
      const newFavorability = Math.max(0, Math.min(100, prev.favorability + change));
      setFavorabilityChange(change);
      
      setTimeout(() => {
        setFavorabilityChange(null);
      }, 1000);
      
      return { ...prev, favorability: newFavorability };
    });
  };

  const handleDialogueOptionPress = (optionId: string) => {
    // use currentNpcTree to progress dialogue
    try {
      const tree = (currentNpcTree as any) || {};
      const node = tree[optionId];
      if (node) {
        // update dialogue text and options
        setNpcData(prev => ({ ...prev, dialogue: node.text || prev.dialogue }));
        const opts = node.options || [];
        setDialogueOptions(opts.map((o: any, idx: number) => ({ id: o.id || String(idx+1), text: o.text })));
        // grant reward if present and not already claimed (idempotent)
        if (node.reward) {
          (async () => {
            try {
              const rewardId = node.rewardId as string | undefined;
              if (rewardId) {
                const already = await claimRegistry.hasClaimed(rewardId);
                if (already) {
                  toastService.showToast('奖励已领取过，不能重复领取');
                  return;
                }
              }

              // resources
              if (node.reward.resources) {
                await playerResources.addResources(node.reward.resources);
              }
              // items
              if (node.reward.items && Array.isArray(node.reward.items)) {
                const itemsToAdd = node.reward.items.map((it: any) => ({ id: it.id, quantity: it.qty || it.quantity || 1 }));
                await inventoryService.addItems(itemsToAdd);
              }

              if (rewardId) await claimRegistry.setClaimed(rewardId);
              // show combined toast/alert
              const parts: string[] = [];
              if (node.reward.resources) {
                const resParts: string[] = [];
                const resObj = node.reward.resources;
                for (const k of Object.keys(resObj)) {
                  resParts.push(`${k}:${resObj[k]}`);
                }
                if (resParts.length) parts.push(resParts.join(', '));
              }
              if (node.reward.items) {
                const itemParts: string[] = [];
                for (let i = 0; i < (node.reward.items || []).length; i++) {
                  const it = node.reward.items[i];
                  itemParts.push(`${it.id} x${it.qty || it.quantity || 1}`);
                }
                if (itemParts.length) parts.push(itemParts.join(', '));
              }
              const msg = parts.join('; ');
              toastService.showToast(`获得: ${msg}`);
            } catch (e) {
              console.warn('grant reward failed', e);
              Alert.alert('奖励处理失败');
            }
          })();
        }
      } else {
        // fallback
        setNpcData(prev => ({ ...prev, dialogue: prev.dialogue }));
      }
    } catch (e) {
      console.warn('dialogue progress error', e);
    }
  };

  // local state to hold dialogue tree and current npc id
  const [currentNpcTree, setCurrentNpcTree] = useState<any>(null);
  const [currentNpcId, setCurrentNpcId] = useState<string | null>(null);

  const handleTaskAccept = (taskId: string) => {
    setTasks(prev => prev.map(task => 
      task.id === taskId ? { ...task, isAccepted: true } : task
    ));
    showNotification('任务已接受！');
  };

  const handleTradePurchase = (itemId: string) => {
    setTradeItems(prev => prev.map(item => 
      item.id === itemId ? { ...item, isPurchased: true } : item
    ));
    showNotification('物品购买成功！');
  };

  const handleSkillLearn = (skillId: string) => {
    const skill = skills.find(s => s.id === skillId);
    if (skill && npcData.favorability >= skill.requirement) {
      setSkills(prev => prev.map(s => 
        s.id === skillId ? { ...s, isLearned: true } : s
      ));
      updateFavorability(-10);
      showNotification('技能学习成功！');
    }
  };

  const showNotification = (message: string) => {
    Alert.alert('提示', message);
  };

  const handleLeave = () => {
    if (router.canGoBack()) {
      router.back();
    } else {
      router.push('/p-explore_detail');
    }
  };

  const renderTaskPanel = () => (
    <Modal
      visible={isTaskPanelVisible}
      transparent
      animationType="slide"
      onRequestClose={() => setIsTaskPanelVisible(false)}
    >
      <View style={styles.modalOverlay}>
        <TouchableOpacity 
          style={styles.modalBackground}
          onPress={() => setIsTaskPanelVisible(false)}
          activeOpacity={1}
        />
        <View style={styles.modalContent}>
          <View style={styles.modalHeader}>
            <Text style={styles.modalTitle}>伊莱亚斯的任务</Text>
            <TouchableOpacity onPress={() => setIsTaskPanelVisible(false)}>
              <FontAwesome5 name="times" size={20} color="#CBD5E1" />
            </TouchableOpacity>
          </View>
          <ScrollView style={styles.modalScroll}>
            {tasks.map((task) => (
              <View key={task.id} style={styles.taskCard}>
                <Text style={styles.taskTitle}>{task.title}</Text>
                <Text style={styles.taskDescription}>{task.description}</Text>
                <View style={styles.taskFooter}>
                  <Text style={styles.taskReward}>奖励: {task.reward}</Text>
                  <TouchableOpacity
                    style={[styles.taskButton, task.isAccepted && styles.taskButtonDisabled]}
                    onPress={() => handleTaskAccept(task.id)}
                    disabled={task.isAccepted}
                  >
                    <Text style={styles.taskButtonText}>
                      {task.isAccepted ? '已接受' : '接受'}
                    </Text>
                  </TouchableOpacity>
                </View>
              </View>
            ))}
          </ScrollView>
        </View>
      </View>
    </Modal>
  );

  const renderTradePanel = () => (
    <Modal
      visible={isTradePanelVisible}
      transparent
      animationType="slide"
      onRequestClose={() => setIsTradePanelVisible(false)}
    >
      <View style={styles.modalOverlay}>
        <TouchableOpacity 
          style={styles.modalBackground}
          onPress={() => setIsTradePanelVisible(false)}
          activeOpacity={1}
        />
        <View style={styles.modalContent}>
          <View style={styles.modalHeader}>
            <Text style={styles.modalTitle}>伊莱亚斯的商店</Text>
            <TouchableOpacity onPress={() => setIsTradePanelVisible(false)}>
              <FontAwesome5 name="times" size={20} color="#CBD5E1" />
            </TouchableOpacity>
          </View>
          <ScrollView style={styles.modalScroll}>
            {tradeItems.map((item) => (
              <View key={item.id} style={styles.tradeCard}>
                <View style={styles.tradeItemInfo}>
                  <FontAwesome6 name={item.icon as any} size={20} color="#10B981" />
                  <View style={styles.tradeItemDetails}>
                    <Text style={styles.tradeItemName}>{item.name}</Text>
                    <Text style={styles.tradeItemDescription}>{item.description}</Text>
                  </View>
                </View>
                <View style={styles.tradeItemPrice}>
                  <Text style={styles.tradePrice}>{item.price}</Text>
                  <TouchableOpacity
                    style={[styles.tradeButton, item.isPurchased && styles.tradeButtonDisabled]}
                    onPress={() => handleTradePurchase(item.id)}
                    disabled={item.isPurchased}
                  >
                    <Text style={styles.tradeButtonText}>
                      {item.isPurchased ? '已购买' : '购买'}
                    </Text>
                  </TouchableOpacity>
                </View>
              </View>
            ))}
          </ScrollView>
        </View>
      </View>
    </Modal>
  );

  const renderSkillPanel = () => (
    <Modal
      visible={isSkillPanelVisible}
      transparent
      animationType="slide"
      onRequestClose={() => setIsSkillPanelVisible(false)}
    >
      <View style={styles.modalOverlay}>
        <TouchableOpacity 
          style={styles.modalBackground}
          onPress={() => setIsSkillPanelVisible(false)}
          activeOpacity={1}
        />
        <View style={styles.modalContent}>
          <View style={styles.modalHeader}>
            <Text style={styles.modalTitle}>技能传授</Text>
            <TouchableOpacity onPress={() => setIsSkillPanelVisible(false)}>
              <FontAwesome5 name="times" size={20} color="#CBD5E1" />
            </TouchableOpacity>
          </View>
          <ScrollView style={styles.modalScroll}>
            {skills.map((skill) => (
              <View key={skill.id} style={styles.skillCard}>
                <Text style={styles.skillTitle}>{skill.name}</Text>
                <Text style={styles.skillDescription}>{skill.description}</Text>
                <View style={styles.skillFooter}>
                  <Text style={styles.skillRequirement}>
                    好感度要求: {skill.requirement}
                  </Text>
                  <TouchableOpacity
                    style={[
                      styles.skillButton,
                      (skill.isLearned || npcData.favorability < skill.requirement) && styles.skillButtonDisabled
                    ]}
                    onPress={() => handleSkillLearn(skill.id)}
                    disabled={skill.isLearned || npcData.favorability < skill.requirement}
                  >
                    <Text style={styles.skillButtonText}>
                      {skill.isLearned ? '已学习' : '学习'}
                    </Text>
                  </TouchableOpacity>
                </View>
              </View>
            ))}
          </ScrollView>
        </View>
      </View>
    </Modal>
  );

  const renderRecruitPanel = () => (
    <Modal
      visible={isRecruitPanelVisible}
      transparent
      animationType="slide"
      onRequestClose={() => setIsRecruitPanelVisible(false)}
    >
      <View style={styles.modalOverlay}>
        <TouchableOpacity 
          style={styles.modalBackground}
          onPress={() => setIsRecruitPanelVisible(false)}
          activeOpacity={1}
        />
        <View style={styles.modalContent}>
          <View style={styles.modalHeader}>
            <Text style={styles.modalTitle}>招募伊莱亚斯</Text>
            <TouchableOpacity onPress={() => setIsRecruitPanelVisible(false)}>
              <FontAwesome5 name="times" size={20} color="#CBD5E1" />
            </TouchableOpacity>
          </View>
          <View style={styles.recruitCard}>
            <FontAwesome6 name="user-tie" size={40} color="#F59E0B" style={styles.recruitIcon} />
            <Text style={styles.recruitTitle}>招募伊莱亚斯加入你的基地</Text>
            <Text style={styles.recruitDescription}>
              伊莱亚斯是一位经验丰富的科学家，能够大幅提升你的科技研发速度。
              但他需要极高的好感度才能被招募。
            </Text>
            <View style={styles.recruitFavorability}>
              <View style={styles.recruitFavorabilityRow}>
                <Text style={styles.recruitFavorabilityLabel}>当前好感度:</Text>
                <Text style={styles.recruitFavorabilityValue}>{npcData.favorability}/100</Text>
              </View>
              <View style={styles.recruitFavorabilityBar}>
                <View style={[styles.recruitFavorabilityProgress, { width: `${npcData.favorability}%` }]} />
              </View>
            </View>
            <TouchableOpacity style={styles.recruitButton} disabled>
              <Text style={styles.recruitButtonText}>
                需要好感度达到100才能招募
              </Text>
            </TouchableOpacity>
          </View>
        </View>
      </View>
    </Modal>
  );

  return (
    <SafeAreaView style={styles.container}>
      <LinearGradient
        colors={['#1E40AF', '#3B82F6', '#8B5CF6']}
        style={styles.backgroundGradient}
      >
        {/* NPC信息头部 */}
        <View style={styles.npcHeader}>
          <View style={styles.npcInfo}>
            <LinearGradient
              colors={['#8B5CF6', '#3B82F6']}
              style={styles.npcAvatarContainer}
            >
              <Image source={{ uri: npcData.avatar }} style={styles.npcAvatar} />
            </LinearGradient>
            
            <View style={styles.npcDetails}>
              <Text style={styles.npcName}>{npcData.name}</Text>
              <Text style={styles.npcTitle}>{npcData.title}</Text>
              
              <View style={styles.favorabilitySection}>
                <View style={styles.favorabilityHeader}>
                  <Text style={styles.favorabilityLabel}>好感度</Text>
                  <Text style={styles.favorabilityValue}>{npcData.favorability}/100</Text>
                </View>
                <View style={styles.favorabilityBar}>
                  <LinearGradient
                    colors={['#F59E0B', '#EF4444']}
                    style={[styles.favorabilityProgress, { width: `${npcData.favorability}%` }]}
                  />
                </View>
                <Text style={styles.favorabilityLevel}>{getFavorabilityLevel(npcData.favorability)}</Text>
              </View>
            </View>
          </View>
        </View>

        {/* 对话区域 */}
        <ScrollView style={styles.dialogueArea} showsVerticalScrollIndicator={false}>
          {/* NPC对话气泡 */}
          <View style={styles.npcDialogueContainer}>
            <View style={styles.npcDialogueIcon}>
              <FontAwesome6 name="user" size={14} color="#FFFFFF" />
            </View>
            <View style={styles.npcDialogueBubble}>
              <Text style={styles.npcDialogueText}>{npcData.dialogue}</Text>
            </View>
          </View>

          {/* 玩家对话选项 */}
          <View style={styles.playerOptions}>
            {dialogueOptions.map((option) => (
              <TouchableOpacity
                key={option.id}
                style={styles.dialogueOption}
                onPress={() => handleDialogueOptionPress(option.id)}
              >
                <Text style={styles.dialogueOptionText}>{option.text}</Text>
              </TouchableOpacity>
            ))}
          </View>
        </ScrollView>

        {/* 功能按钮区域 */}
        <View style={styles.functionButtons}>
          <View style={styles.functionButtonsRow}>
            <TouchableOpacity
              style={[styles.functionButton, styles.taskButtonStyle]}
              onPress={() => setIsTaskPanelVisible(true)}
            >
              <FontAwesome6 name="scroll" size={16} color="#FFFFFF" />
              <Text style={styles.functionButtonText}>任务</Text>
            </TouchableOpacity>
            <TouchableOpacity
              style={[styles.functionButton, styles.tradeButtonStyle]}
              onPress={() => setIsTradePanelVisible(true)}
            >
              <FontAwesome5 name="exchange-alt" size={16} color="#FFFFFF" />
              <Text style={styles.functionButtonText}>交易</Text>
            </TouchableOpacity>
          </View>
          <View style={styles.functionButtonsRow}>
            <TouchableOpacity
              style={[styles.functionButton, styles.skillButtonStyle]}
              onPress={() => setIsSkillPanelVisible(true)}
            >
              <FontAwesome6 name="graduation-cap" size={16} color="#FFFFFF" />
              <Text style={styles.functionButtonText}>技能</Text>
            </TouchableOpacity>
            <TouchableOpacity
              style={[styles.functionButton, styles.recruitButtonStyle]}
              onPress={() => setIsRecruitPanelVisible(true)}
            >
              <FontAwesome6 name="user-plus" size={16} color="#FFFFFF" />
              <Text style={styles.functionButtonText}>招募</Text>
            </TouchableOpacity>
          </View>
        </View>

        {/* 离开按钮 */}
        <View style={styles.leaveSection}>
          <TouchableOpacity style={styles.leaveButton} onPress={handleLeave}>
            <FontAwesome5 name="sign-out-alt" size={16} color="#FFFFFF" />
            <Text style={styles.leaveButtonText}>离开</Text>
          </TouchableOpacity>
        </View>

        {/* 好感度变化提示 */}
        {favorabilityChange && (
          <View style={[
            styles.favorabilityChangeNotification,
            favorabilityChange > 0 ? styles.favorabilityChangePositive : styles.favorabilityChangeNegative
          ]}>
            <Text style={styles.favorabilityChangeText}>
              {favorabilityChange > 0 ? '+' : ''}{favorabilityChange} 好感度
            </Text>
          </View>
        )}

        {/* 模态面板 */}
        {renderTaskPanel()}
        {renderTradePanel()}
        {renderSkillPanel()}
        {renderRecruitPanel()}
      </LinearGradient>
    </SafeAreaView>
  );
};

export default NPCInteractScreen;




import React, { useState } from 'react';
import { View, Text, ScrollView, TouchableOpacity } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useRouter } from 'expo-router';
import { FontAwesome6 } from '@expo/vector-icons';
import { LinearGradient } from 'expo-linear-gradient';
import styles from './styles';
import NotificationItem from './components/NotificationItem';

interface NotificationSettings {
  pushNotification: boolean;
  combatNotification: boolean;
  taskNotification: boolean;
  resourceNotification: boolean;
  friendNotification: boolean;
  systemNotification: boolean;
  buildingUpgradeNotification: boolean;
  techResearchNotification: boolean;
  mailNotification: boolean;
}

const NotificationSettingsScreen = () => {
  const router = useRouter();
  
  const [notificationSettings, setNotificationSettings] = useState<NotificationSettings>({
    pushNotification: true,
    combatNotification: true,
    taskNotification: true,
    resourceNotification: true,
    friendNotification: false,
    systemNotification: true,
    buildingUpgradeNotification: true,
    techResearchNotification: true,
    mailNotification: true,
  });

  const handleBackPress = () => {
    if (router.canGoBack()) {
      router.back();
    }
  };

  const handlePushNotificationToggle = (value: boolean) => {
    setNotificationSettings(prev => ({
      ...prev,
      pushNotification: value,
    }));
  };

  const handleNotificationToggle = (key: keyof NotificationSettings, value: boolean) => {
    setNotificationSettings(prev => ({
      ...prev,
      [key]: value,
    }));
  };

  const isOtherNotificationsDisabled = !notificationSettings.pushNotification;

  return (
    <LinearGradient
      colors={['#1E40AF', '#3B82F6', '#8B5CF6']}
      style={styles.container}
    >
      <SafeAreaView style={styles.safeArea}>
        {/* 顶部导航栏 */}
        <LinearGradient
          colors={['rgba(59, 130, 246, 0.1)', 'rgba(139, 92, 246, 0.1)']}
          style={styles.header}
        >
          <View style={styles.headerContent}>
            <TouchableOpacity
              style={styles.backButton}
              onPress={handleBackPress}
              activeOpacity={0.7}
            >
              <FontAwesome6 name="arrow-left" size={18} color="#F8FAFC" />
            </TouchableOpacity>
            <Text style={styles.headerTitle}>通知设置</Text>
            <View style={styles.headerPlaceholder} />
          </View>
        </LinearGradient>

        {/* 主内容区 */}
        <ScrollView style={styles.mainContent} showsVerticalScrollIndicator={false}>
          {/* 推送通知总开关 */}
          <View style={styles.pushNotificationSection}>
            <NotificationItem
              icon="bell"
              iconColor="#3B82F6"
              iconBackgroundColor="rgba(59, 130, 246, 0.2)"
              title="推送通知"
              description="允许游戏发送推送通知"
              isEnabled={notificationSettings.pushNotification}
              onToggle={handlePushNotificationToggle}
              isDisabled={false}
            />
          </View>

          {/* 游戏内通知设置 */}
          <View style={styles.inGameNotificationsSection}>
            <Text style={styles.sectionTitle}>游戏内通知</Text>
            
            <NotificationItem
              icon="sword"
              iconColor="#EF4444"
              iconBackgroundColor="rgba(239, 68, 68, 0.2)"
              title="战斗通知"
              description="战斗开始、结束、胜利、失败提醒"
              isEnabled={notificationSettings.combatNotification}
              onToggle={(value) => handleNotificationToggle('combatNotification', value)}
              isDisabled={isOtherNotificationsDisabled}
              style={styles.notificationItemMargin}
            />

            <NotificationItem
              icon="tasks"
              iconColor="#10B981"
              iconBackgroundColor="rgba(16, 185, 129, 0.2)"
              title="任务完成通知"
              description="任务完成、奖励可领取提醒"
              isEnabled={notificationSettings.taskNotification}
              onToggle={(value) => handleNotificationToggle('taskNotification', value)}
              isDisabled={isOtherNotificationsDisabled}
              style={styles.notificationItemMargin}
            />

            <NotificationItem
              icon="boxes-stacked"
              iconColor="#06B6D4"
              iconBackgroundColor="rgba(6, 182, 212, 0.2)"
              title="资源满通知"
              description="资源达到存储上限提醒"
              isEnabled={notificationSettings.resourceNotification}
              onToggle={(value) => handleNotificationToggle('resourceNotification', value)}
              isDisabled={isOtherNotificationsDisabled}
              style={styles.notificationItemMargin}
            />

            <NotificationItem
              icon="user-group"
              iconColor="#8B5CF6"
              iconBackgroundColor="rgba(139, 92, 246, 0.2)"
              title="好友消息通知"
              description="好友申请、聊天消息提醒"
              isEnabled={notificationSettings.friendNotification}
              onToggle={(value) => handleNotificationToggle('friendNotification', value)}
              isDisabled={isOtherNotificationsDisabled}
              style={styles.notificationItemMargin}
            />

            <NotificationItem
              icon="bullhorn"
              iconColor="#F59E0B"
              iconBackgroundColor="rgba(245, 158, 11, 0.2)"
              title="系统公告通知"
              description="游戏更新、活动公告提醒"
              isEnabled={notificationSettings.systemNotification}
              onToggle={(value) => handleNotificationToggle('systemNotification', value)}
              isDisabled={isOtherNotificationsDisabled}
              style={styles.notificationItemMargin}
            />

            <NotificationItem
              icon="hammer"
              iconColor="#10B981"
              iconBackgroundColor="rgba(16, 185, 129, 0.2)"
              title="建筑升级完成"
              description="建筑建造、升级完成提醒"
              isEnabled={notificationSettings.buildingUpgradeNotification}
              onToggle={(value) => handleNotificationToggle('buildingUpgradeNotification', value)}
              isDisabled={isOtherNotificationsDisabled}
              style={styles.notificationItemMargin}
            />

            <NotificationItem
              icon="flask"
              iconColor="#06B6D4"
              iconBackgroundColor="rgba(6, 182, 212, 0.2)"
              title="科技研发完成"
              description="科技研发项目完成提醒"
              isEnabled={notificationSettings.techResearchNotification}
              onToggle={(value) => handleNotificationToggle('techResearchNotification', value)}
              isDisabled={isOtherNotificationsDisabled}
              style={styles.notificationItemMargin}
            />

            <NotificationItem
              icon="envelope"
              iconColor="#3B82F6"
              iconBackgroundColor="rgba(59, 130, 246, 0.2)"
              title="邮件通知"
              description="新邮件、系统奖励提醒"
              isEnabled={notificationSettings.mailNotification}
              onToggle={(value) => handleNotificationToggle('mailNotification', value)}
              isDisabled={isOtherNotificationsDisabled}
            />
          </View>

          {/* 说明文字 */}
          <LinearGradient
            colors={['rgba(59, 130, 246, 0.1)', 'rgba(139, 92, 246, 0.1)']}
            style={styles.descriptionCard}
          >
            <View style={styles.descriptionContent}>
              <FontAwesome6 name="circle-info" size={18} color="#06B6D4" style={styles.descriptionIcon} />
              <View style={styles.descriptionTextContainer}>
                <Text style={styles.descriptionText}>• 推送通知需要您在系统设置中允许</Text>
                <Text style={styles.descriptionText}>• 关闭推送通知后，您仍可在游戏内查看通知</Text>
                <Text style={styles.descriptionText}>• 部分重要系统消息将始终显示</Text>
              </View>
            </View>
          </LinearGradient>
        </ScrollView>
      </SafeAreaView>
    </LinearGradient>
  );
};

export default NotificationSettingsScreen;


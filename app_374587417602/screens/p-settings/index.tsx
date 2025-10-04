import React, { useState, useEffect } from 'react';
import { View, Text, ScrollView, TouchableOpacity, Modal, Alert, TextInput } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useRouter } from 'expo-router';
import { FontAwesome6 } from '@expo/vector-icons';
import Slider from '@react-native-community/slider';
import { LinearGradient } from 'expo-linear-gradient';
import styles from './styles';
import configService from '../../services/configService';

const SettingsScreen = () => {
  const router = useRouter();
  
  // 音频设置状态
  const [soundVolume, setSoundVolume] = useState(75);
  const [musicVolume, setMusicVolume] = useState(60);
  const [isVibrationEnabled, setIsVibrationEnabled] = useState(true);
  
  // 弹窗状态
  const [isLogoutModalVisible, setIsLogoutModalVisible] = useState(false);

  // remote config state
  const [useRemoteToggle, setUseRemoteToggle] = useState<boolean>(false);
  const [mockServerUrl, setMockServerUrl] = useState<string>('http://localhost:4000');

  useEffect(() => {
    (async () => {
      const cfg = await configService.loadConfig();
      setUseRemoteToggle(!!cfg.useRemote);
      setMockServerUrl(cfg.mockServerBaseUrl || 'http://localhost:4000');
    })();
  }, []);

  const handleBackPress = () => {
    if (router.canGoBack()) {
      router.back();
    }
  };

  const handleSoundVolumeChange = (value: number) => {
    setSoundVolume(Math.round(value));
    console.log('音效音量设置为: ' + Math.round(value) + '%');
  };

  const handleMusicVolumeChange = (value: number) => {
    setMusicVolume(Math.round(value));
    console.log('音乐音量设置为: ' + Math.round(value) + '%');
  };

  const handleVibrationToggle = () => {
    setIsVibrationEnabled(!isVibrationEnabled);
    console.log('震动反馈: ' + (!isVibrationEnabled ? '开启' : '关闭'));
  };

  const handleNotificationSettingsPress = () => {
    router.push('/p-notification_settings');
  };

  const handleAccountSecurityPress = () => {
    router.push('/p-account_security');
  };

  const handleAboutUsPress = () => {
    router.push('/p-about_us');
  };

  const handleLogoutPress = () => {
    setIsLogoutModalVisible(true);
  };

  const handleCancelLogout = () => {
    setIsLogoutModalVisible(false);
  };

  const handleConfirmLogout = () => {
    console.log('用户确认退出登录');
    setIsLogoutModalVisible(false);
    Alert.alert('提示', '退出登录成功', [
      {
        text: '确定',
        onPress: () => {
          // 在实际应用中，这里会清除用户数据并跳转到登录页面
          router.replace('/p-main_base');
        },
      },
    ]);
  };

  const handleModalBackgroundPress = () => {
    setIsLogoutModalVisible(false);
  };

  const handleToggleRemoteFromSettings = async () => {
    const next = !useRemoteToggle;
    setUseRemoteToggle(next);
    await configService.saveConfig({ useRemote: next, mockServerBaseUrl });
  };

  const handleSaveMockUrl = async () => {
    await configService.saveConfig({ useRemote: useRemoteToggle, mockServerBaseUrl: mockServerUrl });
    Alert.alert('已保存', '远端配置已保存');
  };

  return (
    <SafeAreaView style={styles.container}>
      <LinearGradient
        colors={['#1E40AF', '#3B82F6', '#8B5CF6']}
        start={{ x: 0, y: 0 }}
        end={{ x: 1, y: 1 }}
        style={styles.backgroundGradient}
      >
        {/* 顶部导航栏 */}
        <View style={styles.header}>
          <LinearGradient
            colors={['rgba(59, 130, 246, 0.1)', 'rgba(139, 92, 246, 0.1)']}
            start={{ x: 0, y: 0 }}
            end={{ x: 1, y: 1 }}
            style={styles.headerGradient}
          >
            <View style={styles.headerContent}>
              <TouchableOpacity
                style={styles.backButton}
                onPress={handleBackPress}
                activeOpacity={0.7}
              >
                <FontAwesome6 name="arrow-left" size={18} color="#F8FAFC" />
              </TouchableOpacity>
              <Text style={styles.headerTitle}>设置</Text>
              <View style={styles.headerPlaceholder} />
            </View>
          </LinearGradient>
        </View>

        {/* 主内容区 */}
        <ScrollView
          style={styles.scrollView}
          contentContainerStyle={styles.scrollContent}
          showsVerticalScrollIndicator={false}
        >
          {/* 音频设置 */}
          <View style={styles.section}>
            <View style={styles.sectionHeader}>
              <FontAwesome6 name="volume-high" size={18} color="#3B82F6" />
              <Text style={styles.sectionTitle}>音频设置</Text>
            </View>

            {/* 音效音量 */}
            <LinearGradient
              colors={['rgba(59, 130, 246, 0.1)', 'rgba(139, 92, 246, 0.1)']}
              start={{ x: 0, y: 0 }}
              end={{ x: 1, y: 1 }}
              style={styles.settingItem}
            >
              <View style={styles.settingHeader}>
                <View style={styles.settingInfo}>
                  <FontAwesome6 name="music" size={16} color="#06B6D4" />
                  <Text style={styles.settingLabel}>音效音量</Text>
                </View>
                <Text style={styles.volumeValue}>{soundVolume}%</Text>
              </View>
              <Slider
                style={styles.slider}
                minimumValue={0}
                maximumValue={100}
                value={soundVolume}
                onValueChange={handleSoundVolumeChange}
                minimumTrackTintColor="#3B82F6"
                maximumTrackTintColor="#374151"
                thumbTintColor="#FFFFFF"
              />
            </LinearGradient>

            {/* 音乐音量 */}
            <LinearGradient
              colors={['rgba(59, 130, 246, 0.1)', 'rgba(139, 92, 246, 0.1)']}
              start={{ x: 0, y: 0 }}
              end={{ x: 1, y: 1 }}
              style={styles.settingItem}
            >
              <View style={styles.settingHeader}>
                <View style={styles.settingInfo}>
                  <FontAwesome6 name="headphones" size={16} color="#8B5CF6" />
                  <Text style={styles.settingLabel}>音乐音量</Text>
                </View>
                <Text style={styles.volumeValue}>{musicVolume}%</Text>
              </View>
              <Slider
                style={styles.slider}
                minimumValue={0}
                maximumValue={100}
                value={musicVolume}
                onValueChange={handleMusicVolumeChange}
                minimumTrackTintColor="#3B82F6"
                maximumTrackTintColor="#374151"
                thumbTintColor="#FFFFFF"
              />
            </LinearGradient>

            {/* 震动设置 */}
            <TouchableOpacity
              style={styles.settingItemTouchable}
              onPress={handleVibrationToggle}
              activeOpacity={0.7}
            >
              <LinearGradient
                colors={['rgba(59, 130, 246, 0.1)', 'rgba(139, 92, 246, 0.1)']}
                start={{ x: 0, y: 0 }}
                end={{ x: 1, y: 1 }}
                style={styles.settingItem}
              >
                <View style={styles.settingRow}>
                  <View style={styles.settingInfo}>
                    <FontAwesome6 name="mobile-screen" size={16} color="#F59E0B" />
                    <Text style={styles.settingLabel}>震动反馈</Text>
                  </View>
                  <View style={[
                    styles.toggleSwitch,
                    isVibrationEnabled && styles.toggleSwitchActive
                  ]}>
                    <View style={[
                      styles.toggleThumb,
                      isVibrationEnabled && styles.toggleThumbActive
                    ]} />
                  </View>
                </View>
              </LinearGradient>
            </TouchableOpacity>
          </View>

          {/* 通知设置 */}
          <View style={styles.section}>
            <View style={styles.sectionHeader}>
              <FontAwesome6 name="bell" size={18} color="#F59E0B" />
              <Text style={styles.sectionTitle}>通知设置</Text>
            </View>

            <TouchableOpacity
              style={styles.settingItemTouchable}
              onPress={handleNotificationSettingsPress}
              activeOpacity={0.7}
            >
              <LinearGradient
                colors={['rgba(59, 130, 246, 0.1)', 'rgba(139, 92, 246, 0.1)']}
                start={{ x: 0, y: 0 }}
                end={{ x: 1, y: 1 }}
                style={styles.settingItem}
              >
                <View style={styles.settingRow}>
                  <View style={styles.settingInfo}>
                    <FontAwesome6 name="gear" size={16} color="#06B6D4" />
                    <Text style={styles.settingLabel}>通知管理</Text>
                  </View>
                  <FontAwesome6 name="chevron-right" size={14} color="#CBD5E1" />
                </View>
              </LinearGradient>
            </TouchableOpacity>
          </View>

          {/* 账户设置 */}
          <View style={styles.section}>
            <View style={styles.sectionHeader}>
              <FontAwesome6 name="user-gear" size={18} color="#10B981" />
              <Text style={styles.sectionTitle}>账户设置</Text>
            </View>

            {/* 账户安全 */}
            <TouchableOpacity
              style={styles.settingItemTouchable}
              onPress={handleAccountSecurityPress}
              activeOpacity={0.7}
            >
              <LinearGradient
                colors={['rgba(59, 130, 246, 0.1)', 'rgba(139, 92, 246, 0.1)']}
                start={{ x: 0, y: 0 }}
                end={{ x: 1, y: 1 }}
                style={styles.settingItem}
              >
                <View style={styles.settingRow}>
                  <View style={styles.settingInfoWithDescription}>
                    <FontAwesome6 name="shield-halved" size={16} color="#3B82F6" />
                    <View style={styles.settingTextContainer}>
                      <Text style={styles.settingLabel}>账户安全</Text>
                      <Text style={styles.settingDescription}>密码、手机、邮箱绑定</Text>
                    </View>
                  </View>
                  <FontAwesome6 name="chevron-right" size={14} color="#CBD5E1" />
                </View>
              </LinearGradient>
            </TouchableOpacity>

            {/* 关于我们 */}
            <TouchableOpacity
              style={styles.settingItemTouchable}
              onPress={handleAboutUsPress}
              activeOpacity={0.7}
            >
              <LinearGradient
                colors={['rgba(59, 130, 246, 0.1)', 'rgba(139, 92, 246, 0.1)']}
                start={{ x: 0, y: 0 }}
                end={{ x: 1, y: 1 }}
                style={styles.settingItem}
              >
                <View style={styles.settingRow}>
                  <View style={styles.settingInfoWithDescription}>
                    <FontAwesome6 name="circle-info" size={16} color="#06B6D4" />
                    <View style={styles.settingTextContainer}>
                      <Text style={styles.settingLabel}>关于我们</Text>
                      <Text style={styles.settingDescription}>版本信息、用户协议</Text>
                    </View>
                  </View>
                  <FontAwesome6 name="chevron-right" size={14} color="#CBD5E1" />
                </View>
              </LinearGradient>
            </TouchableOpacity>
          </View>

          {/* 账户操作 */}
          <View style={styles.section}>
            <View style={styles.sectionHeader}>
              <FontAwesome6 name="right-from-bracket" size={18} color="#EF4444" />
              <Text style={styles.sectionTitle}>账户操作</Text>
            </View>

            <TouchableOpacity
              style={styles.logoutButtonTouchable}
              onPress={handleLogoutPress}
              activeOpacity={0.8}
            >
              <LinearGradient
                colors={['#EF4444', '#DC2626']}
                start={{ x: 0, y: 0 }}
                end={{ x: 1, y: 1 }}
                style={styles.logoutButton}
              >
                <FontAwesome6 name="right-from-bracket" size={16} color="#FFFFFF" />
                <Text style={styles.logoutButtonText}>退出登录</Text>
              </LinearGradient>
            </TouchableOpacity>
          </View>

          {/* Remote mock server config */}
          <View style={styles.section}>
            <View style={styles.sectionHeader}>
              <FontAwesome6 name="cloud" size={18} color="#3B82F6" />
              <Text style={styles.sectionTitle}>远端 Mock Server</Text>
            </View>

            <TouchableOpacity
              style={styles.settingItemTouchable}
              onPress={handleToggleRemoteFromSettings}
              activeOpacity={0.7}
            >
              <LinearGradient
                colors={['rgba(59, 130, 246, 0.1)', 'rgba(139, 92, 246, 0.1)']}
                start={{ x: 0, y: 0 }}
                end={{ x: 1, y: 1 }}
                style={styles.settingItem}
              >
                <View style={styles.settingRow}>
                  <View style={styles.settingInfoWithDescription}>
                    <FontAwesome6 name="cloud" size={16} color="#3B82F6" />
                    <View style={styles.settingTextContainer}>
                      <Text style={styles.settingLabel}>使用远端 Mock Server</Text>
                      <Text style={styles.settingDescription}>{useRemoteToggle ? '已开启' : '已关闭'}</Text>
                    </View>
                  </View>
                  <FontAwesome6 name="chevron-right" size={14} color="#CBD5E1" />
                </View>
              </LinearGradient>
            </TouchableOpacity>

            <LinearGradient
              colors={['rgba(59, 130, 246, 0.02)', 'rgba(139, 92, 246, 0.02)']}
              style={[styles.settingItem, { paddingHorizontal: 12, paddingVertical: 10 }]}
            >
              <Text style={styles.settingLabel}>Mock Server URL</Text>
              <TextInput
                style={{ backgroundColor: '#0f172a', color: '#fff', marginTop: 8, padding: 8, borderRadius: 6 }}
                value={mockServerUrl}
                onChangeText={setMockServerUrl}
                placeholder="http://localhost:4000"
                placeholderTextColor="#94a3b8"
              />
              <TouchableOpacity style={[styles.confirmButton, { marginTop: 10 }]} onPress={handleSaveMockUrl}>
                <Text style={styles.confirmButtonText}>保存远端地址</Text>
              </TouchableOpacity>
            </LinearGradient>
          </View>
        </ScrollView>

        {/* 退出登录确认弹窗 */}
        <Modal
          visible={isLogoutModalVisible}
          transparent={true}
          animationType="fade"
          onRequestClose={handleCancelLogout}
        >
          <TouchableOpacity
            style={styles.modalOverlay}
            activeOpacity={1}
            onPress={handleModalBackgroundPress}
          >
            <View style={styles.modalContainer}>
              <TouchableOpacity activeOpacity={1}>
                <View style={styles.modalContent}>
                  <FontAwesome6 name="triangle-exclamation" size={32} color="#F59E0B" />
                  <Text style={styles.modalTitle}>确认退出</Text>
                  <Text style={styles.modalMessage}>您确定要退出当前账户吗？</Text>
                  <View style={styles.modalButtons}>
                    <TouchableOpacity
                      style={styles.modalCancelButton}
                      onPress={handleCancelLogout}
                      activeOpacity={0.7}
                    >
                      <Text style={styles.modalCancelButtonText}>取消</Text>
                    </TouchableOpacity>
                    <TouchableOpacity
                      style={styles.modalConfirmButton}
                      onPress={handleConfirmLogout}
                      activeOpacity={0.7}
                    >
                      <Text style={styles.modalConfirmButtonText}>退出</Text>
                    </TouchableOpacity>
                  </View>
                </View>
              </TouchableOpacity>
            </View>
          </TouchableOpacity>
        </Modal>
      </LinearGradient>
    </SafeAreaView>
  );
};

export default SettingsScreen;


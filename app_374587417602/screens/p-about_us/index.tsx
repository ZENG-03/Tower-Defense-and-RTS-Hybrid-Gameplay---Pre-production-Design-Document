

import React from 'react';
import { View, Text, ScrollView, TouchableOpacity, Alert } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useRouter } from 'expo-router';
import { FontAwesome6 } from '@expo/vector-icons';
import { LinearGradient } from 'expo-linear-gradient';
import styles from './styles';

const AboutUsScreen = () => {
  const router = useRouter();

  const handleBackPress = () => {
    if (router.canGoBack()) {
      router.back();
    }
  };

  const handleUserAgreementPress = () => {
    Alert.alert(
      '用户协议',
      '用户协议将在外部浏览器中打开',
      [
        { text: '取消', style: 'cancel' },
        { 
          text: '确定', 
          onPress: () => {
            // 在实际应用中，这里会打开外部浏览器
            console.log('需要调用第三方接口打开用户协议页面');
          }
        }
      ]
    );
  };

  const handlePrivacyPolicyPress = () => {
    Alert.alert(
      '隐私政策',
      '隐私政策将在外部浏览器中打开',
      [
        { text: '取消', style: 'cancel' },
        { 
          text: '确定', 
          onPress: () => {
            // 在实际应用中，这里会打开外部浏览器
            console.log('需要调用第三方接口打开隐私政策页面');
          }
        }
      ]
    );
  };

  return (
    <LinearGradient
      colors={['#1E40AF', '#3B82F6', '#8B5CF6']}
      locations={[0, 0.5, 1]}
      start={{ x: 0, y: 0 }}
      end={{ x: 1, y: 1 }}
      style={styles.container}
    >
      <SafeAreaView style={styles.safeArea}>
        {/* 顶部导航栏 */}
        <LinearGradient
          colors={['rgba(59, 130, 246, 0.1)', 'rgba(139, 92, 246, 0.1)']}
          start={{ x: 0, y: 0 }}
          end={{ x: 1, y: 1 }}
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
            <Text style={styles.headerTitle}>关于我们</Text>
            <View style={styles.headerPlaceholder} />
          </View>
        </LinearGradient>

        {/* 主内容区 */}
        <ScrollView 
          style={styles.scrollView}
          contentContainerStyle={styles.scrollContent}
          showsVerticalScrollIndicator={false}
        >
          {/* 游戏Logo和基本信息 */}
          <LinearGradient
            colors={['rgba(30, 41, 59, 0.9)', 'rgba(15, 23, 42, 0.9)']}
            start={{ x: 0, y: 0 }}
            end={{ x: 1, y: 1 }}
            style={styles.contentCard}
          >
            <View style={styles.logoContainer}>
              <LinearGradient
                colors={['rgba(59, 130, 246, 0.2)', 'rgba(59, 130, 246, 0.2)']}
                style={styles.gameLogo}
              >
                <FontAwesome6 name="rocket" size={48} color="#3B82F6" />
              </LinearGradient>
            </View>
            
            <View style={styles.gameDetails}>
              <Text style={styles.gameName}>蓝域纪元</Text>
              <Text style={styles.gameSubtitle}>Blue Domain Era</Text>
              
              <View style={styles.versionContainer}>
                <LinearGradient
                  colors={['#8B5CF6', '#3B82F6']}
                  start={{ x: 0, y: 0 }}
                  end={{ x: 1, y: 1 }}
                  style={styles.versionBadge}
                >
                  <Text style={styles.versionText}>版本 1.0.0</Text>
                </LinearGradient>
              </View>
            </View>
          </LinearGradient>

          {/* 公司信息 */}
          <LinearGradient
            colors={['rgba(30, 41, 59, 0.9)', 'rgba(15, 23, 42, 0.9)']}
            start={{ x: 0, y: 0 }}
            end={{ x: 1, y: 1 }}
            style={styles.contentCard}
          >
            <View style={styles.sectionHeader}>
              <FontAwesome6 name="building" size={18} color="#3B82F6" />
              <Text style={styles.sectionTitle}>开发团队</Text>
            </View>
            
            <View style={styles.infoList}>
              <View style={styles.infoRow}>
                <Text style={styles.infoLabel}>开发公司</Text>
                <Text style={styles.infoValue}>蓝域科技有限公司</Text>
              </View>
              
              <View style={styles.infoRow}>
                <Text style={styles.infoLabel}>公司地址</Text>
                <Text style={styles.infoValue}>北京市朝阳区科技园区</Text>
              </View>
              
              <View style={styles.infoRow}>
                <Text style={styles.infoLabel}>联系邮箱</Text>
                <Text style={styles.infoValue}>support@bluedomain.com</Text>
              </View>
            </View>
          </LinearGradient>

          {/* 版权信息 */}
          <LinearGradient
            colors={['rgba(30, 41, 59, 0.9)', 'rgba(15, 23, 42, 0.9)']}
            start={{ x: 0, y: 0 }}
            end={{ x: 1, y: 1 }}
            style={styles.contentCard}
          >
            <View style={styles.sectionHeader}>
              <FontAwesome6 name="copyright" size={18} color="#3B82F6" />
              <Text style={styles.sectionTitle}>版权声明</Text>
            </View>
            
            <View style={styles.copyrightContent}>
              <Text style={styles.copyrightText}>© 2024 蓝域科技有限公司 版权所有</Text>
              <Text style={styles.copyrightText}>
                本游戏的所有内容，包括但不限于文字、图片、音频、视频、软件、程序、版面设计等均为蓝域科技有限公司所有。
              </Text>
              <Text style={styles.copyrightText}>
                未经许可，任何人不得擅自使用、复制、传播、修改本游戏的任何部分。
              </Text>
            </View>
          </LinearGradient>

          {/* 法律条款 */}
          <LinearGradient
            colors={['rgba(30, 41, 59, 0.9)', 'rgba(15, 23, 42, 0.9)']}
            start={{ x: 0, y: 0 }}
            end={{ x: 1, y: 1 }}
            style={styles.contentCard}
          >
            <View style={styles.sectionHeader}>
              <FontAwesome6 name="scale-balanced" size={18} color="#3B82F6" />
              <Text style={styles.sectionTitle}>法律条款</Text>
            </View>
            
            <View style={styles.legalLinks}>
              <TouchableOpacity
                style={styles.legalLinkButton}
                onPress={handleUserAgreementPress}
                activeOpacity={0.7}
              >
                <View style={styles.legalLinkContent}>
                  <FontAwesome6 name="file-contract" size={18} color="#3B82F6" />
                  <Text style={styles.legalLinkText}>用户协议</Text>
                </View>
                <FontAwesome6 name="external-link" size={14} color="#CBD5E1" />
              </TouchableOpacity>
              
              <TouchableOpacity
                style={styles.legalLinkButton}
                onPress={handlePrivacyPolicyPress}
                activeOpacity={0.7}
              >
                <View style={styles.legalLinkContent}>
                  <FontAwesome6 name="shield-halved" size={18} color="#3B82F6" />
                  <Text style={styles.legalLinkText}>隐私政策</Text>
                </View>
                <FontAwesome6 name="external-link" size={14} color="#CBD5E1" />
              </TouchableOpacity>
            </View>
          </LinearGradient>

          {/* 技术信息 */}
          <LinearGradient
            colors={['rgba(30, 41, 59, 0.9)', 'rgba(15, 23, 42, 0.9)']}
            start={{ x: 0, y: 0 }}
            end={{ x: 1, y: 1 }}
            style={styles.contentCard}
          >
            <View style={styles.sectionHeader}>
              <FontAwesome6 name="code" size={18} color="#3B82F6" />
              <Text style={styles.sectionTitle}>技术信息</Text>
            </View>
            
            <View style={styles.infoList}>
              <View style={styles.infoRow}>
                <Text style={styles.infoLabel}>游戏引擎</Text>
                <Text style={styles.infoValue}>Unity 2023.1.0</Text>
              </View>
              
              <View style={styles.infoRow}>
                <Text style={styles.infoLabel}>API版本</Text>
                <Text style={styles.infoValue}>v2.1.0</Text>
              </View>
              
              <View style={styles.infoRow}>
                <Text style={styles.infoLabel}>构建日期</Text>
                <Text style={styles.infoValue}>2024-01-15</Text>
              </View>
            </View>
          </LinearGradient>

          {/* 致谢 */}
          <LinearGradient
            colors={['rgba(30, 41, 59, 0.9)', 'rgba(15, 23, 42, 0.9)']}
            start={{ x: 0, y: 0 }}
            end={{ x: 1, y: 1 }}
            style={[styles.contentCard, styles.lastCard]}
          >
            <View style={styles.sectionHeader}>
              <FontAwesome6 name="heart" size={18} color="#EF4444" />
              <Text style={styles.sectionTitle}>致谢</Text>
            </View>
            
            <View style={styles.thanksContent}>
              <Text style={styles.thanksText}>感谢所有玩家的支持与厚爱！</Text>
              <Text style={styles.thanksText}>是你们的热情让蓝域纪元更加精彩</Text>
              <Text style={styles.thanksHighlight}>让我们一起探索这个广阔的蓝域世界！</Text>
            </View>
          </LinearGradient>
        </ScrollView>
      </SafeAreaView>
    </LinearGradient>
  );
};

export default AboutUsScreen;


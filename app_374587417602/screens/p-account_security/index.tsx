

import React, { useState, useRef } from 'react';
import { View, Text, ScrollView, TouchableOpacity, TextInput, Modal, Alert, KeyboardAvoidingView, Platform, } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useRouter } from 'expo-router';
import { FontAwesome6 } from '@expo/vector-icons';
import { LinearGradient } from 'expo-linear-gradient';
import styles from './styles';

interface SecuritySettings {
  password: boolean;
  phone: {
    bound: boolean;
    number: string;
  };
  email: {
    bound: boolean;
    address: string;
  };
}

const AccountSecurityScreen = () => {
  const router = useRouter();
  
  // Modal visibility states
  const [isPasswordModalVisible, setIsPasswordModalVisible] = useState(false);
  const [isPhoneModalVisible, setIsPhoneModalVisible] = useState(false);
  const [isEmailModalVisible, setIsEmailModalVisible] = useState(false);
  const [isSuccessModalVisible, setIsSuccessModalVisible] = useState(false);
  
  // Form states
  const [oldPassword, setOldPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [verificationCode, setVerificationCode] = useState('');
  const [emailAddress, setEmailAddress] = useState('');
  const [emailCode, setEmailCode] = useState('');
  
  // Success modal content
  const [successTitle, setSuccessTitle] = useState('');
  const [successMessage, setSuccessMessage] = useState('');
  
  // Security settings state
  const [securitySettings, setSecuritySettings] = useState<SecuritySettings>({
    password: true,
    phone: {
      bound: true,
      number: '138****8888',
    },
    email: {
      bound: false,
      address: '',
    },
  });
  
  // Security score
  const [securityScore, setSecurityScore] = useState(75);
  
  // Verification code countdown
  const [phoneCodeCountdown, setPhoneCodeCountdown] = useState(0);
  const [emailCodeCountdown, setEmailCodeCountdown] = useState(0);
  const phoneTimerRef = useRef<number | null>(null);
  const emailTimerRef = useRef<number | null>(null);

  const handleBackPress = () => {
    if (router.canGoBack()) {
      router.back();
    }
  };

  const showSuccessModal = (title: string, message: string) => {
    setSuccessTitle(title);
    setSuccessMessage(message);
    setIsSuccessModalVisible(true);
  };

  const updateSecurityScore = (newScore: number) => {
    setSecurityScore(newScore);
  };

  const getSecurityDescription = () => {
    if (securityScore >= 90) {
      return '您的账户安全等级优秀，所有安全措施都已完善。';
    } else if (securityScore >= 70) {
      return '您的账户安全等级良好，建议绑定邮箱以获得更高的安全保障。';
    } else {
      return '您的账户安全等级较低，建议尽快完善安全设置。';
    }
  };

  // Password modal handlers
  const handlePasswordSubmit = () => {
    if (!oldPassword || !newPassword || !confirmPassword) {
      Alert.alert('提示', '请填写完整信息');
      return;
    }

    if (newPassword !== confirmPassword) {
      Alert.alert('提示', '两次输入的新密码不一致');
      return;
    }

    if (newPassword.length < 6) {
      Alert.alert('提示', '密码长度至少6位');
      return;
    }

    setIsPasswordModalVisible(false);
    showSuccessModal('密码修改成功', '您的密码已成功更新，请使用新密码登录');
    
    // Reset form
    setOldPassword('');
    setNewPassword('');
    setConfirmPassword('');
  };

  // Phone modal handlers
  const handleSendPhoneCode = () => {
    if (!phoneNumber || !/^1[3-9]\d{9}$/.test(phoneNumber)) {
      Alert.alert('提示', '请输入正确的手机号码');
      return;
    }

    let countdown = 60;
    setPhoneCodeCountdown(countdown);
    
    phoneTimerRef.current = setInterval(() => {
      countdown--;
      setPhoneCodeCountdown(countdown);
      
      if (countdown <= 0) {
        if (phoneTimerRef.current) {
          clearInterval(phoneTimerRef.current);
        }
        setPhoneCodeCountdown(0);
      }
    }, 1000) as unknown as number;

    Alert.alert('提示', '验证码已发送');
  };

  const handlePhoneSubmit = () => {
    if (!phoneNumber || !verificationCode) {
      Alert.alert('提示', '请填写完整信息');
      return;
    }

    if (!/^1[3-9]\d{9}$/.test(phoneNumber)) {
      Alert.alert('提示', '请输入正确的手机号码');
      return;
    }

    setIsPhoneModalVisible(false);
    showSuccessModal('手机绑定成功', '您的手机已成功绑定，将用于接收安全通知');
    
    // Update phone info
    setSecuritySettings(prev => ({
      ...prev,
      phone: {
        bound: true,
        number: phoneNumber,
      },
    }));
    
    // Reset form
    setPhoneNumber('');
    setVerificationCode('');
  };

  // Email modal handlers
  const handleSendEmailCode = () => {
    if (!emailAddress || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(emailAddress)) {
      Alert.alert('提示', '请输入正确的邮箱地址');
      return;
    }

    let countdown = 60;
    setEmailCodeCountdown(countdown);
    
    emailTimerRef.current = setInterval(() => {
      countdown--;
      setEmailCodeCountdown(countdown);
      
      if (countdown <= 0) {
        if (emailTimerRef.current) {
          clearInterval(emailTimerRef.current);
        }
        setEmailCodeCountdown(0);
      }
    }, 1000) as unknown as number;

    Alert.alert('提示', '验证码已发送到您的邮箱');
  };

  const handleEmailSubmit = () => {
    if (!emailAddress || !emailCode) {
      Alert.alert('提示', '请填写完整信息');
      return;
    }

    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(emailAddress)) {
      Alert.alert('提示', '请输入正确的邮箱地址');
      return;
    }

    setIsEmailModalVisible(false);
    showSuccessModal('邮箱绑定成功', '您的邮箱已成功绑定，将用于接收安全通知和密码重置');
    
    // Update email info and security score
    setSecuritySettings(prev => ({
      ...prev,
      email: {
        bound: true,
        address: emailAddress,
      },
    }));
    updateSecurityScore(100);
    
    // Reset form
    setEmailAddress('');
    setEmailCode('');
  };

  const renderSecurityOverview = () => (
    <View style={styles.securityOverview}>
      <View style={styles.overviewHeader}>
        <Text style={styles.overviewTitle}>安全状态</Text>
        <View style={styles.securityScore}>
          <LinearGradient
            colors={['#3B82F6', '#8B5CF6']}
            style={styles.securityIcon}
            start={{ x: 0, y: 0 }}
            end={{ x: 1, y: 1 }}
          >
            <FontAwesome6 name="shield-halved" size={14} color="#FFFFFF" />
          </LinearGradient>
          <Text style={styles.scoreText}>{securityScore}%</Text>
        </View>
      </View>
      <Text style={styles.securityDescription}>
        {getSecurityDescription()}
      </Text>
    </View>
  );

  const renderSettingItem = (
    icon: string,
    title: string,
    description: string,
    onPress: () => void,
    status?: { text: string; color: string; bgColor: string },
    iconColors?: string[]
  ) => (
    <TouchableOpacity style={styles.settingItem} onPress={onPress}>
      <View style={styles.settingContent}>
        <View style={styles.settingLeft}>
          <LinearGradient
            colors={(iconColors || ['#3B82F6', '#8B5CF6']) as [string, string, ...string[]]}
            style={styles.settingIcon}
            start={{ x: 0, y: 0 }}
            end={{ x: 1, y: 1 }}
          >
            <FontAwesome6 name={icon} size={16} color="#FFFFFF" />
          </LinearGradient>
          <View style={styles.settingTextContainer}>
            <Text style={styles.settingTitle}>{title}</Text>
            <Text style={[styles.settingDescription, { color: status?.color || '#CBD5E1' }]}>
              {description}
            </Text>
          </View>
        </View>
        <View style={styles.settingRight}>
          {status && (
            <View style={[styles.statusBadge, { backgroundColor: status.bgColor }]}>
              <Text style={[styles.statusText, { color: status.color }]}>
                {status.text}
              </Text>
            </View>
          )}
          <FontAwesome6 name="chevron-right" size={14} color="#CBD5E1" />
        </View>
      </View>
    </TouchableOpacity>
  );

  const renderSecurityTips = () => (
    <View style={styles.securityTips}>
      <View style={styles.tipsHeader}>
        <FontAwesome6 name="lightbulb" size={16} color="#F59E0B" />
        <Text style={styles.tipsTitle}>安全提示</Text>
      </View>
      <View style={styles.tipsContent}>
        {[
          '定期更换密码，使用复杂密码组合',
          '绑定手机和邮箱，及时接收安全通知',
          '不要在公共设备上保存登录信息',
          '警惕钓鱼网站和诈骗信息',
        ].map((tip, index) => (
          <View key={index} style={styles.tipItem}>
            <Text style={styles.tipBullet}>•</Text>
            <Text style={styles.tipText}>{tip}</Text>
          </View>
        ))}
      </View>
    </View>
  );

  const renderPasswordModal = () => (
    <Modal
      visible={isPasswordModalVisible}
      transparent={true}
      animationType="fade"
      onRequestClose={() => setIsPasswordModalVisible(false)}
    >
      <KeyboardAvoidingView
        style={styles.modalOverlay}
        behavior={Platform.OS === 'ios' ? 'padding' : 'height'}
      >
        <TouchableOpacity
          style={styles.modalBackground}
          activeOpacity={1}
          onPress={() => setIsPasswordModalVisible(false)}
        >
          <TouchableOpacity
            style={styles.modalContent}
            activeOpacity={1}
            onPress={() => {}}
          >
            <View style={styles.modalHeader}>
              <Text style={styles.modalTitle}>修改密码</Text>
              <TouchableOpacity
                onPress={() => setIsPasswordModalVisible(false)}
                style={styles.closeButton}
              >
                <FontAwesome6 name="xmark" size={16} color="#CBD5E1" />
              </TouchableOpacity>
            </View>
            
            <View style={styles.formContainer}>
              <View style={styles.inputGroup}>
                <Text style={styles.inputLabel}>当前密码</Text>
                <TextInput
                  style={styles.textInput}
                  placeholder="请输入当前密码"
                  placeholderTextColor="#94A3B8"
                  secureTextEntry={true}
                  value={oldPassword}
                  onChangeText={setOldPassword}
                />
              </View>
              
              <View style={styles.inputGroup}>
                <Text style={styles.inputLabel}>新密码</Text>
                <TextInput
                  style={styles.textInput}
                  placeholder="请输入新密码"
                  placeholderTextColor="#94A3B8"
                  secureTextEntry={true}
                  value={newPassword}
                  onChangeText={setNewPassword}
                />
              </View>
              
              <View style={styles.inputGroup}>
                <Text style={styles.inputLabel}>确认新密码</Text>
                <TextInput
                  style={styles.textInput}
                  placeholder="请再次输入新密码"
                  placeholderTextColor="#94A3B8"
                  secureTextEntry={true}
                  value={confirmPassword}
                  onChangeText={setConfirmPassword}
                />
              </View>
              
              <View style={styles.modalButtons}>
                <TouchableOpacity
                  style={styles.cancelButton}
                  onPress={() => setIsPasswordModalVisible(false)}
                >
                  <Text style={styles.cancelButtonText}>取消</Text>
                </TouchableOpacity>
                <TouchableOpacity
                  style={styles.confirmButton}
                  onPress={handlePasswordSubmit}
                >
                  <Text style={styles.confirmButtonText}>确认修改</Text>
                </TouchableOpacity>
              </View>
            </View>
          </TouchableOpacity>
        </TouchableOpacity>
      </KeyboardAvoidingView>
    </Modal>
  );

  const renderPhoneModal = () => (
    <Modal
      visible={isPhoneModalVisible}
      transparent={true}
      animationType="fade"
      onRequestClose={() => setIsPhoneModalVisible(false)}
    >
      <KeyboardAvoidingView
        style={styles.modalOverlay}
        behavior={Platform.OS === 'ios' ? 'padding' : 'height'}
      >
        <TouchableOpacity
          style={styles.modalBackground}
          activeOpacity={1}
          onPress={() => setIsPhoneModalVisible(false)}
        >
          <TouchableOpacity
            style={styles.modalContent}
            activeOpacity={1}
            onPress={() => {}}
          >
            <View style={styles.modalHeader}>
              <Text style={styles.modalTitle}>绑定手机</Text>
              <TouchableOpacity
                onPress={() => setIsPhoneModalVisible(false)}
                style={styles.closeButton}
              >
                <FontAwesome6 name="xmark" size={16} color="#CBD5E1" />
              </TouchableOpacity>
            </View>
            
            <View style={styles.formContainer}>
              <View style={styles.inputGroup}>
                <Text style={styles.inputLabel}>手机号码</Text>
                <TextInput
                  style={styles.textInput}
                  placeholder="请输入手机号码"
                  placeholderTextColor="#94A3B8"
                  keyboardType="phone-pad"
                  value={phoneNumber}
                  onChangeText={setPhoneNumber}
                />
              </View>
              
              <View style={styles.inputGroup}>
                <Text style={styles.inputLabel}>验证码</Text>
                <View style={styles.codeInputContainer}>
                  <TextInput
                    style={styles.codeInput}
                    placeholder="请输入验证码"
                    placeholderTextColor="#94A3B8"
                    keyboardType="number-pad"
                    value={verificationCode}
                    onChangeText={setVerificationCode}
                  />
                  <TouchableOpacity
                    style={[styles.codeButton, phoneCodeCountdown > 0 && styles.codeButtonDisabled]}
                    onPress={handleSendPhoneCode}
                    disabled={phoneCodeCountdown > 0}
                  >
                    <Text style={styles.codeButtonText}>
                      {phoneCodeCountdown > 0 ? `${phoneCodeCountdown}s` : '发送验证码'}
                    </Text>
                  </TouchableOpacity>
                </View>
              </View>
              
              <View style={styles.modalButtons}>
                <TouchableOpacity
                  style={styles.cancelButton}
                  onPress={() => setIsPhoneModalVisible(false)}
                >
                  <Text style={styles.cancelButtonText}>取消</Text>
                </TouchableOpacity>
                <TouchableOpacity
                  style={styles.confirmButton}
                  onPress={handlePhoneSubmit}
                >
                  <Text style={styles.confirmButtonText}>确认绑定</Text>
                </TouchableOpacity>
              </View>
            </View>
          </TouchableOpacity>
        </TouchableOpacity>
      </KeyboardAvoidingView>
    </Modal>
  );

  const renderEmailModal = () => (
    <Modal
      visible={isEmailModalVisible}
      transparent={true}
      animationType="fade"
      onRequestClose={() => setIsEmailModalVisible(false)}
    >
      <KeyboardAvoidingView
        style={styles.modalOverlay}
        behavior={Platform.OS === 'ios' ? 'padding' : 'height'}
      >
        <TouchableOpacity
          style={styles.modalBackground}
          activeOpacity={1}
          onPress={() => setIsEmailModalVisible(false)}
        >
          <TouchableOpacity
            style={styles.modalContent}
            activeOpacity={1}
            onPress={() => {}}
          >
            <View style={styles.modalHeader}>
              <Text style={styles.modalTitle}>绑定邮箱</Text>
              <TouchableOpacity
                onPress={() => setIsEmailModalVisible(false)}
                style={styles.closeButton}
              >
                <FontAwesome6 name="xmark" size={16} color="#CBD5E1" />
              </TouchableOpacity>
            </View>
            
            <View style={styles.formContainer}>
              <View style={styles.inputGroup}>
                <Text style={styles.inputLabel}>邮箱地址</Text>
                <TextInput
                  style={styles.textInput}
                  placeholder="请输入邮箱地址"
                  placeholderTextColor="#94A3B8"
                  keyboardType="email-address"
                  autoCapitalize="none"
                  value={emailAddress}
                  onChangeText={setEmailAddress}
                />
              </View>
              
              <View style={styles.inputGroup}>
                <Text style={styles.inputLabel}>验证码</Text>
                <View style={styles.codeInputContainer}>
                  <TextInput
                    style={styles.codeInput}
                    placeholder="请输入验证码"
                    placeholderTextColor="#94A3B8"
                    keyboardType="number-pad"
                    value={emailCode}
                    onChangeText={setEmailCode}
                  />
                  <TouchableOpacity
                    style={[styles.codeButton, emailCodeCountdown > 0 && styles.codeButtonDisabled]}
                    onPress={handleSendEmailCode}
                    disabled={emailCodeCountdown > 0}
                  >
                    <Text style={styles.codeButtonText}>
                      {emailCodeCountdown > 0 ? `${emailCodeCountdown}s` : '发送验证码'}
                    </Text>
                  </TouchableOpacity>
                </View>
              </View>
              
              <View style={styles.modalButtons}>
                <TouchableOpacity
                  style={styles.cancelButton}
                  onPress={() => setIsEmailModalVisible(false)}
                >
                  <Text style={styles.cancelButtonText}>取消</Text>
                </TouchableOpacity>
                <TouchableOpacity
                  style={styles.confirmButton}
                  onPress={handleEmailSubmit}
                >
                  <Text style={styles.confirmButtonText}>确认绑定</Text>
                </TouchableOpacity>
              </View>
            </View>
          </TouchableOpacity>
        </TouchableOpacity>
      </KeyboardAvoidingView>
    </Modal>
  );

  const renderSuccessModal = () => (
    <Modal
      visible={isSuccessModalVisible}
      transparent={true}
      animationType="fade"
      onRequestClose={() => setIsSuccessModalVisible(false)}
    >
      <View style={styles.modalOverlay}>
        <TouchableOpacity
          style={styles.modalBackground}
          activeOpacity={1}
          onPress={() => setIsSuccessModalVisible(false)}
        >
          <TouchableOpacity
            style={styles.modalContent}
            activeOpacity={1}
            onPress={() => {}}
          >
            <LinearGradient
              colors={['#10B981', '#059669']}
              style={styles.successIcon}
              start={{ x: 0, y: 0 }}
              end={{ x: 1, y: 1 }}
            >
              <FontAwesome6 name="check" size={24} color="#FFFFFF" />
            </LinearGradient>
            
            <Text style={styles.successTitle}>{successTitle}</Text>
            <Text style={styles.successMessage}>{successMessage}</Text>
            
            <TouchableOpacity
              style={styles.confirmButton}
              onPress={() => setIsSuccessModalVisible(false)}
            >
              <Text style={styles.confirmButtonText}>确定</Text>
            </TouchableOpacity>
          </TouchableOpacity>
        </TouchableOpacity>
      </View>
    </Modal>
  );

  return (
    <SafeAreaView style={styles.container}>
      <LinearGradient
        colors={['#1E40AF', '#3B82F6', '#8B5CF6']}
        style={styles.backgroundGradient}
        start={{ x: 0, y: 0 }}
        end={{ x: 1, y: 1 }}
      >
        {/* Header */}
        <View style={styles.header}>
          <TouchableOpacity style={styles.backButton} onPress={handleBackPress}>
            <FontAwesome6 name="arrow-left" size={18} color="#F8FAFC" />
          </TouchableOpacity>
          <Text style={styles.headerTitle}>账户安全</Text>
          <View style={styles.headerPlaceholder} />
        </View>

        {/* Main Content */}
        <ScrollView style={styles.mainContent} showsVerticalScrollIndicator={false}>
          {renderSecurityOverview()}
          
          <View style={styles.settingsContainer}>
            {renderSettingItem(
              'key',
              '修改密码',
              '定期更换密码，保护账户安全',
              () => setIsPasswordModalVisible(true)
            )}
            
            {renderSettingItem(
              'mobile-screen',
              '绑定手机',
              `已绑定 ${securitySettings.phone.number}`,
              () => setIsPhoneModalVisible(true),
              { text: '已绑定', color: '#10B981', bgColor: 'rgba(16, 185, 129, 0.2)' },
              ['#10B981', '#059669']
            )}
            
            {renderSettingItem(
              'envelope',
              '绑定邮箱',
              securitySettings.email.bound ? `已绑定 ${securitySettings.email.address}` : '未绑定邮箱',
              () => setIsEmailModalVisible(true),
              securitySettings.email.bound
                ? { text: '已绑定', color: '#10B981', bgColor: 'rgba(16, 185, 129, 0.2)' }
                : { text: '建议绑定', color: '#F59E0B', bgColor: 'rgba(245, 158, 11, 0.2)' },
              securitySettings.email.bound ? ['#10B981', '#059669'] : ['#F59E0B', '#D97706']
            )}
          </View>
          
          {renderSecurityTips()}
        </ScrollView>

        {/* Modals */}
        {renderPasswordModal()}
        {renderPhoneModal()}
        {renderEmailModal()}
        {renderSuccessModal()}
      </LinearGradient>
    </SafeAreaView>
  );
};

export default AccountSecurityScreen;


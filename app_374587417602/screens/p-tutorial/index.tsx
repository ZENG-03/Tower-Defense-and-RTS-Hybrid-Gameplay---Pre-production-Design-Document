import React, { useState } from 'react';
import { View, Text, TouchableOpacity, ScrollView } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useRouter } from 'expo-router';
import { FontAwesome6 } from '@expo/vector-icons';
import { LinearGradient } from 'expo-linear-gradient';
import styles from './styles';

const TutorialScreen = () => {
  const router = useRouter();
  const [currentStep, setCurrentStep] = useState(0);
  
  const tutorialSteps = [
    {
      title: '欢迎来到基地建设游戏',
      description: '这是一款策略塔防游戏，您需要建设基地、收集资源、研发科技并抵御敌人的进攻。',
      image: 'https://s.coze.cn/image/_-SkI1A5jY8/'
    },
    {
      title: '基地建设',
      description: '点击建筑图标可以建造或升级各种建筑，不同建筑有不同的功能和作用。',
      image: 'https://s.coze.cn/image/qQjHCzCUPJk/'
    },
    {
      title: '资源管理',
      description: '金属、能源和木材是三种基础资源，用于建造和升级建筑。',
      image: 'https://s.coze.cn/image/SquFgh4xGeA/'
    },
    {
      title: '科技研发',
      description: '在科研所中研发科技可以提升各种能力，解锁新建筑和单位。',
      image: 'https://s.coze.cn/image/JUEtGonLdso/'
    },
    {
      title: '世界探索',
      description: '探索大世界地图，发现资源点、NPC和特殊事件。',
      image: 'https://s.coze.cn/image/2WX2nWtHNTc/'
    },
    {
      title: '战斗防御',
      description: '在战斗中部署防御塔，抵御敌人的进攻，保护基地安全。',
      image: 'https://s.coze.cn/image/slft7JJDRy4/'
    }
  ];

  const handleNextStep = () => {
    if (currentStep < tutorialSteps.length - 1) {
      setCurrentStep(currentStep + 1);
    } else {
      // 完成教程，进入主界面
      router.replace('/p-main_base');
    }
  };

  const handleSkipTutorial = () => {
    router.replace('/p-main_base');
  };

  const currentTutorial = tutorialSteps[currentStep];

  return (
    <SafeAreaView style={styles.container}>
      <LinearGradient
        colors={['#1E40AF', '#3B82F6', '#8B5CF6']}
        style={styles.backgroundGradient}
      >
        {/* 顶部导航 */}
        <View style={styles.header}>
          <Text style={styles.headerTitle}>游戏教程</Text>
          <TouchableOpacity 
            style={styles.skipButton} 
            onPress={handleSkipTutorial}
          >
            <Text style={styles.skipButtonText}>跳过</Text>
          </TouchableOpacity>
        </View>

        {/* 教程内容 */}
        <ScrollView style={styles.content} contentContainerStyle={styles.contentContainer}>
          <View style={styles.tutorialStep}>
            <View style={styles.imageContainer}>
              <LinearGradient
                colors={['#3B82F6', '#8B5CF6']}
                style={styles.tutorialImage}
              >
                <FontAwesome6 name="gamepad" size={60} color="#FFFFFF" />
              </LinearGradient>
            </View>
            
            <Text style={styles.tutorialTitle}>{currentTutorial.title}</Text>
            <Text style={styles.tutorialDescription}>{currentTutorial.description}</Text>
            
            {/* 进度指示器 */}
            <View style={styles.progressContainer}>
              {tutorialSteps.map((_, index) => (
                <View 
                  key={index} 
                  style={[
                    styles.progressDot, 
                    index === currentStep && styles.progressDotActive
                  ]} 
                />
              ))}
            </View>
          </View>
        </ScrollView>

        {/* 底部控制 */}
        <View style={styles.footer}>
          <TouchableOpacity 
            style={styles.nextButton} 
            onPress={handleNextStep}
          >
            <Text style={styles.nextButtonText}>
              {currentStep < tutorialSteps.length - 1 ? '下一步' : '开始游戏'}
            </Text>
          </TouchableOpacity>
        </View>
      </LinearGradient>
    </SafeAreaView>
  );
};

export default TutorialScreen;
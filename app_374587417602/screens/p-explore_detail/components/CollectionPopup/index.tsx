

import React, { useState, useEffect, useRef } from 'react';
import { View, Text, Modal } from 'react-native';
import { FontAwesome6 } from '@expo/vector-icons';
import { LinearGradient } from 'expo-linear-gradient';
import Animated, {
  useSharedValue,
  useAnimatedStyle,
  withRepeat,
  withTiming,
  withSequence,
} from 'react-native-reanimated';
import styles from './styles';

interface CollectionData {
  resourceId: string;
  resourceName: string;
  icon: string;
  color: string;
}

interface CollectionPopupProps {
  visible: boolean;
  data: CollectionData | null;
  onClose: () => void;
}

const CollectionPopup: React.FC<CollectionPopupProps> = ({
  visible,
  data,
  onClose,
}) => {
  const [collectionProgress, setCollectionProgress] = useState(0);
  const progressInterval = useRef<number | null>(null);
  
  // 旋转动画
  const rotation = useSharedValue(0);

  // 开始采集进度
  useEffect(() => {
    if (visible && data) {
      setCollectionProgress(0);
      
      // 启动旋转动画
      rotation.value = withRepeat(
        withTiming(360, { duration: 1000 }),
        -1,
        false
      );

      // 模拟采集进度
      progressInterval.current = setInterval(() => {
        setCollectionProgress((prevProgress) => {
          const newProgress = prevProgress + Math.random() * 5 + 2;
          if (newProgress >= 100) {
            if (progressInterval.current) {
              clearInterval(progressInterval.current);
              progressInterval.current = null;
            }
            setTimeout(() => {
              onClose();
            }, 500);
            return 100;
          }
          return newProgress;
        });
      }, 200);
    }

    return () => {
      if (progressInterval.current) {
        clearInterval(progressInterval.current);
      }
    };
  }, [visible, data, onClose]);

  const rotationAnimatedStyle = useAnimatedStyle(() => {
    return {
      transform: [{ rotate: `${rotation.value}deg` }],
    };
  });

  if (!data) return null;

  return (
    <Modal
      visible={visible}
      transparent
      animationType="slide"
      onRequestClose={onClose}
    >
      <View style={styles.overlay}>
        <LinearGradient
          colors={['rgba(59, 130, 246, 0.1)', 'rgba(139, 92, 246, 0.1)']}
          style={styles.container}
        >
          <View style={styles.content}>
            <View style={styles.leftSection}>
              <LinearGradient
                colors={['#10B981', '#059669']}
                style={styles.iconContainer}
              >
                <Animated.View style={rotationAnimatedStyle}>
                  <FontAwesome6 name={data.icon as any} size={16} color="#FFFFFF" />
                </Animated.View>
              </LinearGradient>
              <View style={styles.textContainer}>
                <Text style={styles.title}>采集{data.resourceName}</Text>
                <Text style={styles.progressText}>
                  进度: {Math.floor(collectionProgress)}%
                </Text>
              </View>
            </View>
            <View style={styles.progressBarContainer}>
              <View style={styles.progressBarBackground}>
                <LinearGradient
                  colors={['#10B981', '#059669']}
                  style={[
                    styles.progressBarFill,
                    { width: `${collectionProgress}%` }
                  ]}
                />
              </View>
            </View>
          </View>
        </LinearGradient>
      </View>
    </Modal>
  );
};

export default CollectionPopup;


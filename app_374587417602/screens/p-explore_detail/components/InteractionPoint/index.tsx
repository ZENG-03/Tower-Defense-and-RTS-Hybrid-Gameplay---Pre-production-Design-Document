

import React from 'react';
import { View, Text, TouchableOpacity } from 'react-native';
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

interface InteractionPointData {
  id: string;
  type: 'npc' | 'resource' | 'event';
  x: number;
  y: number;
  icon: string;
  label: string;
  color: string;
}

interface InteractionPointProps {
  data: InteractionPointData;
  onNPCInteraction: (npcId: string) => void;
  onResourceCollection: (resourceId: string, resourceName: string, icon: string, color: string) => void;
  onEventTrigger: (eventId: string) => void;
}

const InteractionPoint: React.FC<InteractionPointProps> = ({
  data,
  onNPCInteraction,
  onResourceCollection,
  onEventTrigger,
}) => {
  const pulseScale = useSharedValue(1);
  const rotation = useSharedValue(0);

  // 事件点脉冲动画
  React.useEffect(() => {
    if (data.type === 'event') {
      pulseScale.value = withRepeat(
        withSequence(
          withTiming(1.2, { duration: 1000 }),
          withTiming(1, { duration: 1000 })
        ),
        -1,
        false
      );
    }
  }, [data.type]);

  // 资源点旋转动画
  React.useEffect(() => {
    if (data.type === 'resource') {
      rotation.value = withRepeat(
        withTiming(360, { duration: 2000 }),
        -1,
        false
      );
    }
  }, [data.type]);

  const animatedStyle = useAnimatedStyle(() => {
    return {
      transform: [
        { scale: pulseScale.value },
        { rotate: `${rotation.value}deg` },
      ],
    };
  });

  const handlePress = () => {
    switch (data.type) {
      case 'npc':
        onNPCInteraction(data.id);
        break;
      case 'resource':
        onResourceCollection(data.id, data.label.replace('资源', '').replace('矿脉', ''), data.icon, data.color);
        break;
      case 'event':
        onEventTrigger(data.id);
        break;
    }
  };

  const getIconBackgroundColor = (): [string, string] => {
    if (data.type === 'resource') {
      return ['#10B981', '#059669'];
    }
    return [data.color, data.color];
  };

  const getIconShadowColor = () => {
    switch (data.type) {
      case 'npc':
        return '#8B5CF6';
      case 'resource':
        return '#06B6D4';
      case 'event':
        return '#F59E0B';
      default:
        return '#3B82F6';
    }
  };

  return (
    <View style={[styles.container, { left: data.x, top: data.y }]}>
      <TouchableOpacity
        onPress={handlePress}
        activeOpacity={0.7}
        style={styles.touchableArea}
      >
        <Animated.View style={animatedStyle}>
          <LinearGradient
            colors={getIconBackgroundColor()}
            style={[
              styles.iconContainer,
              {
                shadowColor: getIconShadowColor(),
              }
            ]}
          >
            <FontAwesome6 
              name={data.icon as any} 
              size={data.type === 'npc' ? 20 : 16} 
              color="#FFFFFF" 
            />
          </LinearGradient>
        </Animated.View>
      </TouchableOpacity>
      <View style={styles.label}>
        <Text style={styles.labelText}>{data.label}</Text>
      </View>
    </View>
  );
};

export default InteractionPoint;


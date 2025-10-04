
import React, { useState } from 'react';
import { View, TouchableOpacity, Dimensions } from 'react-native';
import { FontAwesome6 } from '@expo/vector-icons';
import { LinearGradient } from 'expo-linear-gradient';
import Animated, {
  useSharedValue,
  useAnimatedStyle,
  withSpring,
  runOnJS,
} from 'react-native-reanimated';
import { PanGestureHandler, GestureHandlerRootView, PanGestureHandlerEvent } from 'react-native-gesture-handler';
import styles from './styles';

const { width: screenWidth } = Dimensions.get('window');

interface JoystickProps {
  onMove: (deltaX: number, deltaY: number) => void;
}

const Joystick: React.FC<JoystickProps> = ({ onMove }) => {
  const [isActive, setIsActive] = useState(false);
  const joystickSize = 80;
  const knobSize = 32;
  const maxDistance = (joystickSize - knobSize) / 2;
  
  const translateX = useSharedValue(0);
  const translateY = useSharedValue(0);

  const joystickAnimatedStyle = useAnimatedStyle(() => {
    return {
      transform: [
        { translateX: translateX.value },
        { translateY: translateY.value },
      ],
    };
  });

  const onGestureEvent = Animated.event(
    [{ nativeEvent: { translationX: translateX, translationY: translateY } }],
    {
      useNativeDriver: false,
      listener: (event: PanGestureHandlerEvent) => {
        const deltaX = event.nativeEvent.translationX;
        const deltaY = event.nativeEvent.translationY;
        const distance = Math.sqrt(deltaX * deltaX + deltaY * deltaY);
        
        if (distance <= maxDistance) {
          runOnJS(onMove)(deltaX, deltaY);
        } else {
          const scale = maxDistance / distance;
          runOnJS(onMove)(deltaX * scale, deltaY * scale);
        }
      },
    }
  );

  const onHandlerStateChange = Animated.event(
    [{ nativeEvent: { state: 5 } }], // 5 is the END state
    {
      useNativeDriver: false,
      listener: (event: PanGestureHandlerEvent) => {
        if (event.nativeEvent.oldState === 4) { // 4 is the ACTIVE state
          runOnJS(setIsActive)(false);
          translateX.value = withSpring(0);
          translateY.value = withSpring(0);
        } else if (event.nativeEvent.state === 4) { // 4 is the ACTIVE state
          runOnJS(setIsActive)(true);
        }
      },
    }
  );

  return (
    <View style={styles.container}>
      {/* 摇杆背景 */}
      <LinearGradient
        colors={['rgba(59, 130, 246, 0.2)', 'transparent']}
        style={[styles.joystickArea, { width: joystickSize, height: joystickSize }]}
      />
      
      {/* 摇杆旋钮 */}
      <PanGestureHandler
        onGestureEvent={onGestureEvent}
        onHandlerStateChange={onHandlerStateChange}
      >
        <Animated.View style={[styles.joystickKnob, joystickAnimatedStyle]}>
          <FontAwesome6 name="crosshairs" size={14} color="#FFFFFF" />
        </Animated.View>
      </PanGestureHandler>
    </View>
  );
};

export default Joystick;

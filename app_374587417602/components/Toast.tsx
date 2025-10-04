import React, { useEffect, useState } from 'react';
import { View, Text, Animated, StyleSheet } from 'react-native';
import toastService from '../services/toast';

const Toast: React.FC = () => {
  const [visible, setVisible] = useState(false);
  const [text, setText] = useState('');
  const [anim] = useState(new Animated.Value(0));

  useEffect(() => {
    const unsub = toastService.subscribe(({ text: t, duration = 3000 }) => {
      setText(t);
      setVisible(true);
      Animated.timing(anim, { toValue: 1, duration: 250, useNativeDriver: true }).start();
      setTimeout(() => {
        Animated.timing(anim, { toValue: 0, duration: 250, useNativeDriver: true }).start(() => setVisible(false));
      }, duration);
    });
    return () => unsub();
  }, []);

  if (!visible) return null;

  return (
    <Animated.View style={[styles.container, { opacity: anim, transform: [{ translateY: anim.interpolate({ inputRange: [0,1], outputRange: [-10,0] }) }] }] }>
      <View style={styles.bubble}>
        <Text style={styles.text}>{text}</Text>
      </View>
    </Animated.View>
  );
};

const styles = StyleSheet.create({
  container: {
    position: 'absolute',
    top: 40,
    alignSelf: 'center',
    zIndex: 9999,
  },
  bubble: {
    backgroundColor: 'rgba(0,0,0,0.8)',
    paddingHorizontal: 14,
    paddingVertical: 8,
    borderRadius: 8,
  },
  text: {
    color: '#fff',
  }
});

export default Toast;


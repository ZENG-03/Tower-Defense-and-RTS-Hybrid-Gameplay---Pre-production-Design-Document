

import React from 'react';
import { View, Text, TouchableOpacity, Switch, ViewStyle } from 'react-native';
import { FontAwesome6 } from '@expo/vector-icons';
import { LinearGradient } from 'expo-linear-gradient';
import styles from './styles';

interface NotificationItemProps {
  icon: string;
  iconColor: string;
  iconBackgroundColor: string;
  title: string;
  description: string;
  isEnabled: boolean;
  onToggle: (value: boolean) => void;
  isDisabled: boolean;
  style?: ViewStyle;
}

const NotificationItem: React.FC<NotificationItemProps> = ({
  icon,
  iconColor,
  iconBackgroundColor,
  title,
  description,
  isEnabled,
  onToggle,
  isDisabled,
  style,
}) => {
  const handleTogglePress = () => {
    if (!isDisabled) {
      onToggle(!isEnabled);
    }
  };

  return (
    <LinearGradient
      colors={['rgba(59, 130, 246, 0.1)', 'rgba(139, 92, 246, 0.1)']}
      style={[
        styles.container,
        isDisabled && styles.disabledContainer,
        style,
      ]}
    >
      <View style={styles.content}>
        <View style={styles.leftSection}>
          <View style={[styles.iconContainer, { backgroundColor: iconBackgroundColor }]}>
            <FontAwesome6 name={icon} size={18} color={iconColor} />
          </View>
          <View style={styles.textContainer}>
            <Text style={[styles.title, isDisabled && styles.disabledText]}>{title}</Text>
            <Text style={[styles.description, isDisabled && styles.disabledDescription]}>
              {description}
            </Text>
          </View>
        </View>
        <TouchableOpacity
          style={styles.switchContainer}
          onPress={handleTogglePress}
          disabled={isDisabled}
          activeOpacity={0.7}
        >
          <Switch
            value={isEnabled}
            onValueChange={onToggle}
            disabled={isDisabled}
            trackColor={{
              false: '#475569',
              true: '#3B82F6',
            }}
            thumbColor="#FFFFFF"
            ios_backgroundColor="#475569"
          />
        </TouchableOpacity>
      </View>
    </LinearGradient>
  );
};

export default NotificationItem;


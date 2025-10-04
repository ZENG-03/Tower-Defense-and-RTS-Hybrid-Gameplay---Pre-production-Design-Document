

import React from 'react';
import { View, Text, Modal, TouchableOpacity } from 'react-native';
import { FontAwesome6 } from '@expo/vector-icons';
import { LinearGradient } from 'expo-linear-gradient';
import styles from './styles';

interface EventData {
  title: string;
  description: string;
}

interface EventPopupProps {
  visible: boolean;
  data: EventData | null;
  onConfirm: () => void;
  onCancel: () => void;
}

const EventPopup: React.FC<EventPopupProps> = ({
  visible,
  data,
  onConfirm,
  onCancel,
}) => {
  if (!data) return null;

  return (
    <Modal
      visible={visible}
      transparent
      animationType="fade"
      onRequestClose={onCancel}
    >
      <View style={styles.overlay}>
        <View style={styles.container}>
          <View style={styles.header}>
            <LinearGradient
              colors={['#F59E0B', '#D97706']}
              style={styles.iconContainer}
            >
              <FontAwesome6 name="triangle-exclamation" size={24} color="#FFFFFF" />
            </LinearGradient>
            <Text style={styles.title}>{data.title}</Text>
          </View>
          
          <Text style={styles.description}>{data.description}</Text>
          
          <View style={styles.buttonContainer}>
            <TouchableOpacity
              style={styles.cancelButton}
              onPress={onCancel}
              activeOpacity={0.7}
            >
              <Text style={styles.cancelButtonText}>离开</Text>
            </TouchableOpacity>
            <TouchableOpacity
              style={styles.confirmButton}
              onPress={onConfirm}
              activeOpacity={0.7}
            >
              <Text style={styles.confirmButtonText}>调查</Text>
            </TouchableOpacity>
          </View>
        </View>
      </View>
    </Modal>
  );
};

export default EventPopup;


import React from "react";
import { StyleSheet, View, Dimensions, Platform } from 'react-native';
import { Tabs } from "expo-router";
import { FontAwesome5, FontAwesome6 } from '@expo/vector-icons';
import { LinearGradient } from 'expo-linear-gradient';
import { ScreenOrientation } from 'expo-screen-orientation';


export default function Layout() {
  // 限制屏幕方向为竖屏
  React.useEffect(() => {
    const lockScreenOrientation = async () => {
      await ScreenOrientation.lockAsync(ScreenOrientation.OrientationLock.PORTRAIT);
    };
    
    lockScreenOrientation();
    
    return () => {
      // 组件卸载时解锁屏幕方向
      ScreenOrientation.unlockAsync();
    };
  }, []);

  return (
    <Tabs 
      backBehavior="order"
      screenOptions={{ 
          tabBarActiveTintColor: "#3B82F6",
          tabBarInactiveTintColor: "#CBD5E1",
          tabBarStyle: {
            backgroundColor: "#0F172A"
          }
      }}>

        <Tabs.Screen
            name="index"
            options={{href: null}}
        />
        <Tabs.Screen name="p-tutorial" options={{
            title: '教程', 
            headerShown: false,
            tabBarIcon: ({ color }) => (
                <FontAwesome6 name="book" size={20} color={color} />
            )
        }}/>

        <Tabs.Screen name="p-main_base" options={{
            title: '基地', 
            headerShown: false,
            tabBarIcon: ({ color }) => (
                <FontAwesome6 name="house" size={20} color={color} />
            )
        }}/>

        <Tabs.Screen name="p-world_map" options={{
            title: '地图', 
            headerShown: false,
            tabBarIcon: ({ color }) => (
                <FontAwesome6 name="map" size={20} color={color} />
            )
        }}/>

        <Tabs.Screen name="p-task_list" options={{
            title: '任务', 
            headerShown: false,
            tabBarIcon: ({ color }) => (
                <FontAwesome5 name="tasks" size={20} color={color} />
            )
        }}/>

        <Tabs.Screen name="p-inventory" options={{
            title: '背包', 
            headerShown: false,
            tabBarIcon: ({ color }) => (
                <FontAwesome6 name="backpack" size={20} color={color} />
            )
        }}/>

        <Tabs.Screen name="p-settings" options={{
            title: '设置', 
            headerShown: false,
            tabBarIcon: ({ color }) => (
                <FontAwesome5 name="cog" size={20} color={color} />
            )
        }}/>
    </Tabs>
  );
}
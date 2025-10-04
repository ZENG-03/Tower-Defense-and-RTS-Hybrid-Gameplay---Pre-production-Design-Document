import React, { useEffect } from "react";
import { GestureHandlerRootView } from 'react-native-gesture-handler';
import { Stack, usePathname, useGlobalSearchParams } from "expo-router";
import { StatusBar } from "expo-status-bar";
import { LogBox } from 'react-native';
import remoteEvents from '../services/remoteEvents';
import Toast from '../components/Toast';

LogBox.ignoreLogs([
  "TurboModuleRegistry.getEnforcing(...): 'RNMapsAirModule' could not be found",
  // 添加其它想暂时忽略的错误或警告信息
]);

export default function RootLayout() {
  const pathname = usePathname();
  const searchParams = useGlobalSearchParams();

  useEffect(() => {
    // start remote events listener if mock remote is enabled
    (async () => {
      try {
        await remoteEvents.start();
      } catch (e) {
        console.warn('remoteEvents failed to start', e);
      }
    })();
    if (!pathname) {
      return;
    }
    let searchString = '';
    if (Object.keys(searchParams).length > 0) {
      const queryString = Object.keys(searchParams)
        .map(key => {
          const value = searchParams[key];
          if (typeof value === 'string') {
            return `${encodeURIComponent(key)}=${encodeURIComponent(value)}`;
          }
          return '';
        }).filter(Boolean).join('&');

      searchString = '?' + queryString;
    }

    const pageId = pathname.replace('/', '').toUpperCase();
    console.log('当前pageId:', pageId, ', pathname:', pathname, ', search:', searchString);
    if (typeof window === 'object' && window.parent && window.parent.postMessage) {
      window.parent.postMessage({
        type: 'chux-path-change',
        pageId: pageId,
        pathname: pathname,
        search: searchString,
      }, '*');
    }
  }, [pathname, searchParams])

  useEffect(() => {
    return () => {
      try { remoteEvents.stop(); } catch(e) {}
    }
  }, []);

  return (
    <GestureHandlerRootView style={{ flex: 1 }}>
      <StatusBar style="light"></StatusBar>
      <Toast />
      <Stack screenOptions={{
        // 设置所有页面的切换动画为从右侧滑入，适用于iOS 和 Android
        animation: 'slide_from_right',
        gestureEnabled: true,
        gestureDirection: 'horizontal',
        // 隐藏自带的头部
        headerShown: false 
      }}>
        <Stack.Screen name="(tabs)" options={{ title: "底部导航栏" }} />
        <Stack.Screen name="p-base_build" options={{ title: "基地建设页面" }} />
        <Stack.Screen name="p-resource_manage" options={{ title: "资源管理页面" }} />
        <Stack.Screen name="p-tech_research" options={{ title: "科技研发页面" }} />
        <Stack.Screen name="p-explore_detail" options={{ title: "探索详情页面" }} />
        <Stack.Screen name="p-npc_interact" options={{ title: "NPC互动界面" }} />
        <Stack.Screen name="p-combat_prep" options={{ title: "战斗准备页面" }} />
        <Stack.Screen name="p-combat" options={{ title: "战斗界面" }} />
        <Stack.Screen name="p-about_us" options={{ title: "关于我们页" }} />
        <Stack.Screen name="p-account_security" options={{ title: "账户安全页" }} />
        <Stack.Screen name="p-notification_settings" options={{ title: "通知设置页" }} />
        <Stack.Screen name="p-combat_prep" options={{ title: "p-combat_prep" }} />
        <Stack.Screen name="p-combat" options={{ title: "p-combat" }} />
        <Stack.Screen name="p-explore_detail" options={{ title: "p-explore_detail" }} />
        <Stack.Screen name="p-tutorial" options={{ title: "p-tutorial" }} />
      </Stack>
    </GestureHandlerRootView>
  );
}

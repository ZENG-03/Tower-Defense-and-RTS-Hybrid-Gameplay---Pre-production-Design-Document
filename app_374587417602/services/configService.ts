import AsyncStorage from '@react-native-async-storage/async-storage';
import appConfig from '../config/appConfig';

const CONFIG_KEY = '@blue_domain_app_config_v1';

export interface AppConfig {
  useRemote?: boolean;
  mockServerBaseUrl?: string;
}

export async function loadConfig(): Promise<AppConfig> {
  try {
    const raw = await AsyncStorage.getItem(CONFIG_KEY);
    if (!raw) return { useRemote: appConfig.defaultUseRemote, mockServerBaseUrl: appConfig.mockServerBaseUrl };
    const parsed = JSON.parse(raw) as AppConfig;
    return { useRemote: parsed.useRemote ?? appConfig.defaultUseRemote, mockServerBaseUrl: parsed.mockServerBaseUrl ?? appConfig.mockServerBaseUrl };
  } catch (e) {
    console.warn('configService.loadConfig error', e);
    return { useRemote: appConfig.defaultUseRemote, mockServerBaseUrl: appConfig.mockServerBaseUrl };
  }
}

export async function saveConfig(cfg: AppConfig) {
  try {
    await AsyncStorage.setItem(CONFIG_KEY, JSON.stringify(cfg));
  } catch (e) {
    console.warn('configService.saveConfig error', e);
  }
}

export default { loadConfig, saveConfig };


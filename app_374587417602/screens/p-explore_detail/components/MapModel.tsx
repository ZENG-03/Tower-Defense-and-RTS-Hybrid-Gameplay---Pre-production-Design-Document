import React from 'react';
import { View, StyleSheet, Dimensions } from 'react-native';
import { LinearGradient } from 'expo-linear-gradient';

const { width, height } = Dimensions.get('window');

interface MapModelProps {
  exploration: number;
}

const MapModel: React.FC<MapModelProps> = ({ exploration }) => {
  // 生成地形网格
  const generateTerrainGrid = () => {
    const grid = [];
    const rows = 5;
    const cols = 8;
    
    for (let i = 0; i < rows; i++) {
      for (let j = 0; j < cols; j++) {
        // 随机生成地形类型
        const terrainTypes = ['forest', 'mountain', 'plain', 'water'];
        const randomType = terrainTypes[Math.floor(Math.random() * terrainTypes.length)];
        
        grid.push(
          <View key={`${i}-${j}`} style={styles.gridCell}>
            <TerrainCell type={randomType} />
          </View>
        );
      }
    }
    
    return grid;
  };

  return (
    <View style={styles.container}>
      <View style={styles.mapGrid}>
        {generateTerrainGrid()}
      </View>
      <View style={styles.explorationOverlay}>
        <LinearGradient
          colors={['transparent', 'rgba(15, 23, 42, 0.9)']}
          style={[
            styles.explorationGradient,
            { width: `${100 - exploration}%` }
          ]}
        />
      </View>
    </View>
  );
};

interface TerrainCellProps {
  type: string;
}

const TerrainCell: React.FC<TerrainCellProps> = ({ type }) => {
  // 根据地形类型获取颜色
  const getTerrainColors = () => {
    switch (type) {
      case 'forest':
        return ['#059669', '#10B981'];
      case 'mountain':
        return ['#6B7280', '#9CA3AF'];
      case 'plain':
        return ['#D97706', '#F59E0B'];
      case 'water':
        return ['#06B6D4', '#0891B2'];
      default:
        return ['#6B7280', '#9CA3AF'];
    }
  };

  // 根据地形类型获取装饰
  const getTerrainDecoration = () => {
    switch (type) {
      case 'forest':
        return <View style={styles.treeDecoration} />;
      case 'mountain':
        return <View style={styles.mountainDecoration} />;
      case 'water':
        return <View style={styles.waterDecoration} />;
      default:
        return null;
    }
  };

  const colors = getTerrainColors();

  return (
    <LinearGradient
      colors={colors}
      style={styles.terrainCell}
    >
      {getTerrainDecoration()}
    </LinearGradient>
  );
};

const styles = StyleSheet.create({
  container: {
    position: 'absolute',
    top: 0,
    left: 0,
    right: 0,
    bottom: 0,
  },
  mapGrid: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    width: '100%',
    height: '100%',
  },
  gridCell: {
    width: `${100 / 8}%`,
    height: `${100 / 5}%`,
    padding: 2,
  },
  terrainCell: {
    width: '100%',
    height: '100%',
    borderRadius: 4,
    alignItems: 'center',
    justifyContent: 'center',
  },
  treeDecoration: {
    width: '60%',
    height: '60%',
    backgroundColor: 'rgba(255, 255, 255, 0.2)',
    borderRadius: 2,
  },
  mountainDecoration: {
    width: '80%',
    height: '40%',
    backgroundColor: 'rgba(255, 255, 255, 0.2)',
    borderTopLeftRadius: 10,
    borderTopRightRadius: 10,
  },
  waterDecoration: {
    width: '70%',
    height: '30%',
    backgroundColor: 'rgba(255, 255, 255, 0.2)',
    borderRadius: 10,
  },
  explorationOverlay: {
    position: 'absolute',
    top: 0,
    right: 0,
    bottom: 0,
    zIndex: 10,
  },
  explorationGradient: {
    position: 'absolute',
    top: 0,
    right: 0,
    bottom: 0,
  },
});

export default MapModel;
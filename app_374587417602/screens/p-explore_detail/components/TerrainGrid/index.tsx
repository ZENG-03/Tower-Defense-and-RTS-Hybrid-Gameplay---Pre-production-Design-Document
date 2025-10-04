
import React from 'react';
import { View } from 'react-native';
import { LinearGradient } from 'expo-linear-gradient';
import styles from './styles';

interface TerrainCell {
  type: 'forest' | 'mountain' | 'plain';
  colors: [string, string, ...string[]];
  borderColor: string;
}

const TerrainGrid: React.FC = () => {
  const terrainData: TerrainCell[][] = [
    // 第一行
    [
      { type: 'forest', colors: ['#059669', '#10B981'], borderColor: 'rgba(0, 100, 0, 0.3)' },
      { type: 'forest', colors: ['#059669', '#10B981'], borderColor: 'rgba(0, 100, 0, 0.3)' },
      { type: 'mountain', colors: ['#6B7280', '#9CA3AF'], borderColor: 'rgba(107, 114, 128, 0.3)' },
      { type: 'forest', colors: ['#059669', '#10B981'], borderColor: 'rgba(0, 100, 0, 0.3)' },
      { type: 'plain', colors: ['#D97706', '#F59E0B'], borderColor: 'rgba(217, 119, 6, 0.3)' },
      { type: 'forest', colors: ['#059669', '#10B981'], borderColor: 'rgba(0, 100, 0, 0.3)' },
      { type: 'mountain', colors: ['#6B7280', '#9CA3AF'], borderColor: 'rgba(107, 114, 128, 0.3)' },
      { type: 'forest', colors: ['#059669', '#10B981'], borderColor: 'rgba(0, 100, 0, 0.3)' },
    ],
    // 第二行
    [
      { type: 'plain', colors: ['#D97706', '#F59E0B'], borderColor: 'rgba(217, 119, 6, 0.3)' },
      { type: 'forest', colors: ['#059669', '#10B981'], borderColor: 'rgba(0, 100, 0, 0.3)' },
      { type: 'forest', colors: ['#059669', '#10B981'], borderColor: 'rgba(0, 100, 0, 0.3)' },
      { type: 'forest', colors: ['#059669', '#10B981'], borderColor: 'rgba(0, 100, 0, 0.3)' },
      { type: 'plain', colors: ['#D97706', '#F59E0B'], borderColor: 'rgba(217, 119, 6, 0.3)' },
      { type: 'forest', colors: ['#059669', '#10B981'], borderColor: 'rgba(0, 100, 0, 0.3)' },
      { type: 'forest', colors: ['#059669', '#10B981'], borderColor: 'rgba(0, 100, 0, 0.3)' },
      { type: 'mountain', colors: ['#6B7280', '#9CA3AF'], borderColor: 'rgba(107, 114, 128, 0.3)' },
    ],
    // 第三行
    [
      { type: 'forest', colors: ['#059669', '#10B981'], borderColor: 'rgba(0, 100, 0, 0.3)' },
      { type: 'mountain', colors: ['#6B7280', '#9CA3AF'], borderColor: 'rgba(107, 114, 128, 0.3)' },
      { type: 'forest', colors: ['#059669', '#10B981'], borderColor: 'rgba(0, 100, 0, 0.3)' },
      { type: 'plain', colors: ['#D97706', '#F59E0B'], borderColor: 'rgba(217, 119, 6, 0.3)' },
      { type: 'forest', colors: ['#059669', '#10B981'], borderColor: 'rgba(0, 100, 0, 0.3)' },
      { type: 'forest', colors: ['#059669', '#10B981'], borderColor: 'rgba(0, 100, 0, 0.3)' },
      { type: 'forest', colors: ['#059669', '#10B981'], borderColor: 'rgba(0, 100, 0, 0.3)' },
      { type: 'plain', colors: ['#D97706', '#F59E0B'], borderColor: 'rgba(217, 119, 6, 0.3)' },
    ],
    // 第四行
    [
      { type: 'plain', colors: ['#D97706', '#F59E0B'], borderColor: 'rgba(217, 119, 6, 0.3)' },
      { type: 'forest', colors: ['#059669', '#10B981'], borderColor: 'rgba(0, 100, 0, 0.3)' },
      { type: 'forest', colors: ['#059669', '#10B981'], borderColor: 'rgba(0, 100, 0, 0.3)' },
      { type: 'mountain', colors: ['#6B7280', '#9CA3AF'], borderColor: 'rgba(107, 114, 128, 0.3)' },
      { type: 'forest', colors: ['#059669', '#10B981'], borderColor: 'rgba(0, 100, 0, 0.3)' },
      { type: 'plain', colors: ['#D97706', '#F59E0B'], borderColor: 'rgba(217, 119, 6, 0.3)' },
      { type: 'forest', colors: ['#059669', '#10B981'], borderColor: 'rgba(0, 100, 0, 0.3)' },
      { type: 'forest', colors: ['#059669', '#10B981'], borderColor: 'rgba(0, 100, 0, 0.3)' },
    ],
    // 第五行
    [
      { type: 'forest', colors: ['#059669', '#10B981'], borderColor: 'rgba(0, 100, 0, 0.3)' },
      { type: 'forest', colors: ['#059669', '#10B981'], borderColor: 'rgba(0, 100, 0, 0.3)' },
      { type: 'plain', colors: ['#D97706', '#F59E0B'], borderColor: 'rgba(217, 119, 6, 0.3)' },
      { type: 'forest', colors: ['#059669', '#10B981'], borderColor: 'rgba(0, 100, 0, 0.3)' },
      { type: 'mountain', colors: ['#6B7280', '#9CA3AF'], borderColor: 'rgba(107, 114, 128, 0.3)' },
      { type: 'forest', colors: ['#059669', '#10B981'], borderColor: 'rgba(0, 100, 0, 0.3)' },
      { type: 'plain', colors: ['#D97706', '#F59E0B'], borderColor: 'rgba(217, 119, 6, 0.3)' },
      { type: 'forest', colors: ['#059669', '#10B981'], borderColor: 'rgba(0, 100, 0, 0.3)' },
    ],
  ];

  return (
    <View style={styles.container}>
      {terrainData.map((row, rowIndex) => (
        <View key={rowIndex} style={styles.row}>
          {row.map((cell, cellIndex) => (
            <LinearGradient
              key={`${rowIndex}-${cellIndex}`}
              colors={cell.colors}
              style={[
                styles.cell,
                {
                  borderColor: cell.borderColor,
                }
              ]}
            />
          ))}
        </View>
      ))}
    </View>
  );
};

export default TerrainGrid;



import { StyleSheet, Dimensions } from 'react-native';

const { width: screenWidth, height: screenHeight } = Dimensions.get('window');
const gridPadding = 16;
const gridGap = 4;
const cellsPerRow = 8;
const cellWidth = (screenWidth - gridPadding * 2 - gridGap * (cellsPerRow - 1)) / cellsPerRow;
const cellHeight = (screenHeight * 0.6 - gridPadding * 2 - gridGap * 4) / 5; // 假设网格高度占屏幕的60%

export default StyleSheet.create({
  container: {
    position: 'absolute',
    top: gridPadding,
    left: gridPadding,
    right: gridPadding,
    bottom: gridPadding,
  },
  row: {
    flexDirection: 'row',
    marginBottom: gridGap,
    height: cellHeight,
  },
  cell: {
    width: cellWidth,
    height: cellHeight,
    borderRadius: 8,
    borderWidth: 1,
    marginRight: gridGap,
  },
});


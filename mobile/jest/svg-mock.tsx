import { View, type ViewProps } from 'react-native';

/** Brand SVGs render as an empty view in tests (the transformer only runs in Metro). */
export default function SvgMock(props: ViewProps) {
  return <View {...props} />;
}

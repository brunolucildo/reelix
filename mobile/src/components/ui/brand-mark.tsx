import { View, type StyleProp, type ViewStyle } from 'react-native';

import LogoVertical from '@/assets/brand/logos/logo-vertical.svg';
import LogoWhite from '@/assets/brand/logos/logo-white.svg';
import SymbolRed from '@/assets/brand/logos/symbol-red.svg';
import SymbolGradient from '@/assets/brand/logos/symbol.svg';
import { dimensions } from '@/theme/tokens';

export type BrandMarkVariant = 'symbol' | 'symbolSmall' | 'vertical' | 'white';

const pieces = {
  /** Full-color mark, for 48 px and up (empty states, full-screen errors). */
  symbol: { Art: SymbolGradient, width: dimensions.emptySymbolSize, height: dimensions.emptySymbolSize },
  /** One-color mark: below 48 px the gradient loses its detail (spec 0026). */
  symbolSmall: { Art: SymbolRed, width: dimensions.headerSymbolSize, height: dimensions.headerSymbolSize },
  /** The splash logo, at the splash size, so the full-screen loading continues it. */
  vertical: { Art: LogoVertical, width: dimensions.splashLogoWidth, height: dimensions.splashLogoHeight },
  /** White horizontal logo with the tagline. */
  white: { Art: LogoWhite, width: dimensions.logoWidth, height: dimensions.logoHeight },
} as const;

type Props = {
  variant: BrandMarkVariant;
  /**
   * Announces the mark (as an image) with this name. Leave it out when the brand is decoration
   * next to text that already says where the person is: repeating "Reelix" on every screen is noise.
   */
  label?: string;
  style?: StyleProp<ViewStyle>;
  testID?: string;
};

/** The Reelix symbol or logo from the brand kit, at a token size (spec 0033). */
export function BrandMark({ variant, label, style, testID }: Props) {
  const { Art, width, height } = pieces[variant];
  if (label) {
    return (
      <View accessible accessibilityRole="image" accessibilityLabel={label} testID={testID} style={style}>
        <Art width={width} height={height} />
      </View>
    );
  }
  return (
    <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants" testID={testID} style={style}>
      <Art width={width} height={height} />
    </View>
  );
}

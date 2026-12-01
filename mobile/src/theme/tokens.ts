/**
 * Single source of design tokens for the app. `assets/brand/docs/design-tokens.json` is generated
 * from this file (`npm run tokens:sync`) and `npm run tokens:check` fails when they diverge or when a
 * required color pair falls below WCAG AA. Never hard-code a color, size or duration outside `src/theme`.
 */
export const colors = {
  brand: '#FF3B30',
  brandSecondary: '#FF6B5E',
  brandSurface: '#3B0F10',
  background: '#0F0F10',
  backgroundTransparent: '#0F0F1000',
  surface: '#1A1A1E',
  surfaceElevated: '#2A2A2E',
  border: '#2A2A2E',
  borderStrong: '#707078',
  textPrimary: '#FFFFFF',
  textSecondary: '#B8B8BD',
  onBrand: '#0F0F10',
  neutral: '#E5E7EB',
  error: '#FF7AA8',
  success: '#9ADDAA',
  warning: '#FBBF24',
  info: '#38BDF8',
  white: '#FFFFFF',
  shadow: '#000000',
  overlayScrim: '#0F0F10B8',
  notificationLight: '#27D17F',
} as const;

export const spacing = {
  extraSmall: 4,
  small: 8,
  medium: 16,
  large: 24,
  extraLarge: 32,
} as const;

export const typography = {
  display: 32,
  title: 28,
  section: 18,
  body: 15,
  bodySmall: 14,
  caption: 12,
  eyebrow: 11,
} as const;

/** Line height per `typography` role. */
export const lineHeights = {
  display: 40,
  title: 36,
  section: 24,
  body: 22,
  bodySmall: 20,
  caption: 18,
  eyebrow: 16,
} as const;

export const letterSpacings = {
  tight: -0.8,
  normal: 0,
  wide: 1,
} as const;

/** Upper bound for the system font scale on controls and headings; body text scales freely. */
export const textScale = {
  maxFontSizeMultiplier: 1.5,
} as const;

export const radii = {
  extraSmall: 4,
  small: 8,
  medium: 14,
  large: 24,
  pill: 999,
} as const;

export const borderWidths = {
  thin: 1,
  thick: 2,
} as const;

/** Opacity of a whole control in a given state. */
export const opacities = {
  pressed: 0.75,
  disabled: 0.55,
  muted: 0.35,
} as const;

export const elevation = {
  raised: {
    shadowColor: colors.shadow,
    shadowOpacity: 0.24,
    shadowRadius: 8,
    shadowOffset: { width: 0, height: 4 },
    elevation: 4,
  },
  overlay: {
    shadowColor: colors.shadow,
    shadowOpacity: 0.4,
    shadowRadius: 18,
    shadowOffset: { width: 0, height: 10 },
    elevation: 12,
  },
} as const;

export const zIndices = {
  base: 0,
  raised: 1,
  overlay: 2,
  toast: 1000,
} as const;

export const motion = {
  duration: {
    fast: 150,
    base: 180,
    exit: 200,
    entrance: 220,
    /** One half-cycle of the `Skeleton` pulse. */
    pulse: 900,
  },
  /** Cubic-bezier control points; `standard` is the ease-in-out curve the app already used. */
  easing: {
    standard: [0.42, 0, 0.58, 1],
  },
} as const;

export const focusRing = {
  color: colors.brandSecondary,
  width: 2,
} as const;

export const dimensions = {
  minimumTouchTarget: 44,
  comfortableTouchTarget: 48,
  controlHeight: 54,
  compactControlHeight: 44,
  textAreaMinHeight: 104,
  toggleRowMinHeight: 72,
  statCardMinHeight: 92,
  inlineActionMinWidth: 76,
  posterWidth: 120,
  posterHeight: 180,
  rowPosterWidth: 64,
  rowPosterHeight: 96,
  thumbnailPosterWidth: 52,
  thumbnailPosterHeight: 76,
  avatarSize: 56,
  drawerWidth: 320,
  logoWidth: 120,
  logoHeight: 36,
  heroLogoMaxWidth: 280,
  heroLogoHeight: 88,
  attributionLogoWidth: 150,
  attributionLogoHeight: 38,
  /** One-color brand symbol beside the title of a tab (spec 0033). */
  headerSymbolSize: 28,
  /** Brand symbol above the text of a screen-level empty state (spec 0033). */
  emptySymbolSize: 72,
  /** Vertical logo of the full-screen loading; matches `imageWidth` of the splash in `app.json`. */
  splashLogoWidth: 220,
  splashLogoHeight: 144,
  formMaxWidth: 440,
  toastMaxWidth: 480,
  contentMaxWidth: 620,
  dialogMaxWidth: 640,
  badgeSize: 18,
  checkboxSize: 22,
  /** Track and thumb of the switch drawn on web (the native one is the platform's). */
  switchTrackWidth: 40,
  switchTrackHeight: 24,
  switchThumbSize: 18,
  dotSize: 8,
  accentBarWidth: 40,
  accentBarHeight: 4,
  progressBarHeight: 6,
  indicatorWidth: 4,
  iconSize: 24,
  /** Height of the bottom tab bar, above the bottom safe area. */
  tabBarHeight: 64,
  /** Width of the active pill behind a tab icon. */
  tabIndicatorWidth: 56,
  tabIndicatorHeight: 32,
  /** Height of one frame of the film-strip progress (the logo's strip). */
  filmStripFrameHeight: 12,
  /** Most frames a film strip draws; longer seasons are drawn proportionally. */
  filmStripMaxFrames: 12,
  /** Landscape still of an episode or backdrop thumbnail (16:9). */
  stillWidth: 160,
  stillHeight: 90,
  /** Height of the title hero backdrop. */
  heroHeight: 260,
} as const;

export const iconSizes = {
  small: 16,
  medium: 24,
  large: 32,
} as const;

export const fontFamily = {
  regular: 'PlusJakartaSans_400Regular',
  medium: 'PlusJakartaSans_500Medium',
  semiBold: 'PlusJakartaSans_600SemiBold',
  bold: 'PlusJakartaSans_700Bold',
  extraBold: 'PlusJakartaSans_800ExtraBold',
} as const;

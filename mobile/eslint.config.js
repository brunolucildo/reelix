// https://docs.expo.dev/guides/using-eslint/
const { defineConfig } = require('eslint/config');
const expoConfig = require('eslint-config-expo/flat');

// Style properties whose values must come from `src/theme/tokens.ts`.
const DESIGN_PROPERTIES = [
  'fontSize',
  'lineHeight',
  'letterSpacing',
  'borderRadius',
  'border(?:Top|Bottom)(?:Left|Right|Start|End)Radius',
  'border(?:Top|Bottom|Left|Right|Start|End)?Width',
  'padding[A-Za-z]*',
  'margin[A-Za-z]*',
  'gap',
  'rowGap',
  'columnGap',
  'width',
  'height',
  'minWidth',
  'minHeight',
  'maxWidth',
  'maxHeight',
  'opacity',
  'zIndex',
  'elevation',
  'shadowOpacity',
  'shadowRadius',
  'duration',
].join('|');

// Any numeric literal except 0 and 1 (which stay allowed for resets, `flex` and animation bounds).
const DESIGN_NUMBER = "Literal[raw=/^(?:\\d+\\.?\\d*|\\.\\d+)$/]:not([raw='0']):not([raw='1'])";
const TOKEN_MESSAGE = 'Use a token from src/theme/tokens.ts instead of a literal design value.';

module.exports = defineConfig([
  expoConfig,
  {
    ignores: ['dist/*'],
  },
  {
    files: ['src/**/*.{ts,tsx}'],
    ignores: ['src/theme/**'],
    rules: {
      'no-restricted-syntax': [
        'error',
        {
          selector: 'Literal[value=/^#[0-9A-Fa-f]{3,8}$/]',
          message: 'Hex colors live only in src/theme/tokens.ts; use `colors`.',
        },
        {
          selector: `Property[key.name=/^(?:${DESIGN_PROPERTIES})$/] > ${DESIGN_NUMBER}`,
          message: TOKEN_MESSAGE,
        },
        {
          selector: `Property[key.name=/^(?:${DESIGN_PROPERTIES})$/] > UnaryExpression[operator='-'] > Literal`,
          message: TOKEN_MESSAGE,
        },
        {
          selector: `JSXAttribute[name.name=/^(?:width|height|transition|hitSlop)$/] > JSXExpressionContainer > ${DESIGN_NUMBER}`,
          message: TOKEN_MESSAGE,
        },
        {
          selector: "Property[key.name='fontWeight']",
          message: 'The weight is the font family: use `fontFamily` from tokens (or `Text weight`).',
        },
      ],
    },
  },
  {
    files: ['src/**/*.{ts,tsx}'],
    ignores: ['src/components/ui/**', 'src/theme/**'],
    rules: {
      'no-restricted-imports': [
        'error',
        {
          paths: [
            {
              name: 'react-native',
              importNames: ['Alert'],
              message: 'Alert does nothing on React Native Web; use ConfirmDialog from @/components/ui.',
            },
            {
              name: 'react-native',
              importNames: ['TextInput'],
              message: 'Use Input from @/components/ui.',
            },
            {
              name: 'react-native',
              importNames: ['Switch'],
              message: 'Use Switch from @/components/ui.',
            },
            {
              name: 'react-native',
              importNames: ['Animated'],
              message: 'Animate with react-native-reanimated and respect useReducedMotion.',
            },
          ],
          patterns: [
            {
              group: ['@/components/ui/primary-button', '@/components/ui/pager', '@/components/ui/small-button', '@/components/ui/toggle-row'],
              message: 'Removed in spec 0019: use Button, Pagination or Switch from @/components/ui.',
            },
          ],
        },
      ],
    },
  },
]);

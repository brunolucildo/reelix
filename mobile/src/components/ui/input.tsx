import { useId, useState, type ComponentRef, type Ref } from 'react';
import {
  Pressable,
  StyleSheet,
  TextInput,
  View,
  type StyleProp,
  type TextInputProps,
  type ViewStyle,
} from 'react-native';

import { Text } from '@/components/ui/text';
import { borderWidths, colors, dimensions, focusRing, fontFamily, lineHeights, radii, spacing, typography } from '@/theme/tokens';

type Props = {
  /** Lets a form focus the field (e.g. the first invalid one after submit). */
  ref?: Ref<ComponentRef<typeof TextInput>>;
  label: string;
  value: string;
  onChangeText: (value: string) => void;
  /** Hides the visible label (the field keeps it as its accessibility label). */
  hideLabel?: boolean;
  placeholder?: string;
  /** Validation message shown under the field and announced; turns the border `error`. */
  error?: string | null;
  hint?: string;
  multiline?: boolean;
  /** Shows a "n/max" counter under the field. */
  maxLength?: number;
  inputMode?: TextInputProps['inputMode'];
  keyboardType?: TextInputProps['keyboardType'];
  autoComplete?: TextInputProps['autoComplete'];
  autoCapitalize?: TextInputProps['autoCapitalize'];
  autoCorrect?: boolean;
  textContentType?: TextInputProps['textContentType'];
  returnKeyType?: TextInputProps['returnKeyType'];
  onSubmitEditing?: () => void;
  onBlur?: () => void;
  /** Adds the Mostrar/Ocultar toggle. */
  secureTextEntry?: boolean;
  editable?: boolean;
  accessibilityHint?: string;
  style?: StyleProp<ViewStyle>;
  testID?: string;
};

/**
 * Controlled text field with a visible label, inline validation and a visible focus ring. It never
 * blocks paste and never focuses itself; forms bind it to `react-hook-form` through an adapter.
 */
export function Input({
  ref,
  label,
  value,
  onChangeText,
  hideLabel = false,
  placeholder,
  error,
  hint,
  multiline = false,
  maxLength,
  inputMode,
  keyboardType,
  autoComplete,
  autoCapitalize,
  autoCorrect,
  textContentType,
  returnKeyType,
  onSubmitEditing,
  onBlur,
  secureTextEntry = false,
  editable = true,
  accessibilityHint,
  style,
  testID,
}: Props) {
  const [focused, setFocused] = useState(false);
  const [revealed, setRevealed] = useState(false);
  const labelId = useId();
  const describedBy = [error, hint].filter(Boolean).join('. ');

  return (
    <View style={[styles.container, style]}>
      {hideLabel ? null : (
        <Text nativeID={labelId} variant="label">
          {label}
        </Text>
      )}
      <View
        style={[
          styles.frame,
          multiline ? styles.frameMultiline : null,
          focused ? styles.frameFocused : null,
          error ? styles.frameError : null,
          editable ? null : styles.frameReadOnly,
        ]}
      >
        <TextInput
          ref={ref}
          accessibilityLabel={label}
          accessibilityLabelledBy={hideLabel ? undefined : labelId}
          accessibilityHint={accessibilityHint ?? (describedBy || undefined)}
          accessibilityState={{ disabled: !editable }}
          autoCapitalize={autoCapitalize}
          autoComplete={autoComplete}
          autoCorrect={autoCorrect}
          editable={editable}
          inputMode={inputMode}
          keyboardType={keyboardType}
          maxLength={maxLength}
          multiline={multiline}
          onBlur={() => {
            setFocused(false);
            onBlur?.();
          }}
          onChangeText={onChangeText}
          onFocus={() => setFocused(true)}
          onSubmitEditing={onSubmitEditing}
          placeholder={placeholder}
          placeholderTextColor={colors.textSecondary}
          returnKeyType={returnKeyType}
          secureTextEntry={secureTextEntry && !revealed}
          testID={testID}
          textAlignVertical={multiline ? 'top' : 'center'}
          textContentType={textContentType}
          style={[styles.input, multiline ? styles.inputMultiline : null]}
          value={value}
        />
        {secureTextEntry ? (
          <Pressable
            accessibilityLabel={revealed ? 'Ocultar senha' : 'Mostrar senha'}
            accessibilityRole="button"
            accessibilityState={{ selected: revealed }}
            onPress={() => setRevealed((visible) => !visible)}
            style={({ pressed }) => [styles.reveal, pressed ? styles.revealPressed : null]}
          >
            <Text variant="label" tone="accent">
              {revealed ? 'Ocultar' : 'Mostrar'}
            </Text>
          </Pressable>
        ) : null}
      </View>
      {error ? (
        <Text accessibilityLiveRegion="polite" accessibilityRole="alert" variant="caption" tone="error">
          {error}
        </Text>
      ) : null}
      {hint || maxLength ? (
        <View style={styles.footer}>
          {hint ? (
            <Text variant="caption" tone="secondary" style={styles.hint}>
              {hint}
            </Text>
          ) : (
            <View style={styles.hint} />
          )}
          {maxLength ? (
            <Text variant="caption" tone="secondary" numeric>
              {value.length}/{maxLength}
            </Text>
          ) : null}
        </View>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  container: { gap: spacing.extraSmall },
  frame: {
    minHeight: dimensions.controlHeight,
    flexDirection: 'row',
    alignItems: 'center',
    borderWidth: borderWidths.thin,
    borderColor: colors.borderStrong,
    borderRadius: radii.small,
    backgroundColor: colors.surface,
  },
  frameMultiline: { minHeight: dimensions.textAreaMinHeight, alignItems: 'stretch' },
  frameFocused: {
    borderWidth: focusRing.width,
    borderColor: focusRing.color,
    margin: -borderWidths.thin,
  },
  frameError: { borderColor: colors.error },
  frameReadOnly: { backgroundColor: colors.background },
  input: {
    flex: 1,
    minWidth: 0,
    minHeight: dimensions.minimumTouchTarget,
    paddingHorizontal: spacing.medium,
    color: colors.textPrimary,
    fontSize: typography.body,
    fontFamily: fontFamily.regular,
  },
  inputMultiline: {
    paddingTop: spacing.small,
    paddingBottom: spacing.small,
    lineHeight: lineHeights.body,
  },
  reveal: {
    minWidth: dimensions.inlineActionMinWidth,
    minHeight: dimensions.minimumTouchTarget,
    marginRight: spacing.extraSmall,
    paddingHorizontal: spacing.small,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: radii.small,
  },
  revealPressed: { backgroundColor: colors.surfaceElevated },
  footer: { flexDirection: 'row', justifyContent: 'space-between', gap: spacing.small },
  hint: { flex: 1, minWidth: 0 },
});

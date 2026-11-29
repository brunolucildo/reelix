import { Pressable, StyleSheet, View } from 'react-native';

import { Icon, Text, UserAvatar, avatarOptions } from '@/components/ui';
import { borderWidths, colors, dimensions, opacities, radii, spacing } from '@/theme/tokens';

type Props = {
  /** Name shown on the "initials" option and in the avatar labels. */
  name: string;
  selectedKey: string;
  disabled: boolean;
  onSelect: (avatarKey: string) => void;
};

const options = [{ key: 'initials', label: 'Iniciais', category: 'Seu nome' }, ...avatarOptions];

/** Radio grid of the brand avatars plus the "initials" option; the chosen one says so with a check. */
export function AvatarPicker({ name, selectedKey, disabled, onSelect }: Props) {
  return (
    <View accessibilityRole="radiogroup" accessibilityLabel="Avatar" style={styles.grid}>
      {options.map((option) => {
        const selected = selectedKey === option.key;
        return (
          <Pressable
            key={option.key}
            accessibilityRole="radio"
            accessibilityLabel={`${option.label}, ${option.category}`}
            accessibilityState={{ checked: selected, selected, disabled }}
            aria-checked={selected}
            disabled={disabled}
            onPress={() => onSelect(option.key)}
            style={({ pressed }) => [styles.choice, selected && styles.selected, pressed && styles.pressed]}
          >
            <UserAvatar name={name} avatarKey={option.key} size={dimensions.avatarSize} />
            <Text variant="caption" weight={selected ? 'semiBold' : 'regular'} tone={selected ? 'primary' : 'secondary'} align="center" numberOfLines={2}>
              {option.label}
            </Text>
            {selected ? (
              <View style={styles.check}>
                <Icon name="check" size="small" />
              </View>
            ) : null}
          </Pressable>
        );
      })}
    </View>
  );
}

const styles = StyleSheet.create({
  grid: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.small },
  choice: {
    width: dimensions.avatarSize + spacing.large * 2,
    alignItems: 'center',
    gap: spacing.extraSmall,
    paddingVertical: spacing.small,
    borderWidth: borderWidths.thick,
    borderColor: 'transparent',
    borderRadius: radii.medium,
  },
  selected: { borderColor: colors.brand, backgroundColor: colors.brandSurface },
  pressed: { opacity: opacities.pressed },
  check: { position: 'absolute', top: spacing.extraSmall, right: spacing.extraSmall },
});

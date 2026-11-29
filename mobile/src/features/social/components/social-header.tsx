import { Pressable, StyleSheet, Text, View } from 'react-native';

import RequestsIcon from '@/assets/brand/navigation-icons/profile.svg';
import SearchIcon from '@/assets/brand/navigation-icons/search.svg';
import { BackButton } from '@/components/navigation/back-button';
import { SegmentedControl } from '@/components/ui/segmented-control';
import { socialStyles } from '@/features/social/components/social-styles';
import type { SocialTab } from '@/features/social/hooks/use-social-queries';
import { colors, dimensions, fontFamily, spacing, typography } from '@/theme/tokens';

const socialTabs = [
  { key: 'feed', label: 'Feed', icon: 'home' },
  { key: 'requests', label: 'Solicitações', icon: 'profile' },
  { key: 'friends', label: 'Amigos', icon: 'friends' },
  { key: 'discover', label: 'Descobrir', icon: 'search' },
  { key: 'activities', label: 'Atividades', icon: 'clock' },
] as const;

type Props = {
  activeTab: SocialTab;
  onTabChange: (tab: SocialTab) => void;
  pendingRequests: number;
  hasMorePendingRequests: boolean;
};

/** Title, quick actions and the five tabs (with the pending-requests badge). */
export function SocialHeader({ activeTab, onTabChange, pendingRequests, hasMorePendingRequests }: Props) {
  return (
    <>
      <BackButton />
      <View style={styles.headerRow}>
        <View style={socialStyles.heading}>
          <Text accessibilityRole="header" style={styles.title}>Amigos</Text>
          <Text style={socialStyles.secondaryText}>O que sua rede está assistindo?</Text>
        </View>
        <View style={socialStyles.inlineActions}>
          <Pressable accessibilityRole="button" accessibilityLabel="Adicionar pessoas" accessibilityHint="Abre a descoberta de pessoas" onPress={() => onTabChange('discover')} style={styles.iconButton}>
            <RequestsIcon width={dimensions.iconSize} height={dimensions.iconSize} />
            <Text style={styles.addSymbol}>+</Text>
          </Pressable>
          <Pressable accessibilityRole="button" accessibilityLabel="Pesquisar pessoas" onPress={() => onTabChange('discover')} style={styles.iconButton}>
            <SearchIcon width={dimensions.iconSize} height={dimensions.iconSize} />
          </Pressable>
        </View>
      </View>

      <SegmentedControl
        appearance="underline"
        accessibilityLabel="Seções de amigos"
        options={socialTabs.map(({ key, label, icon }) => key === 'requests'
          ? {
            value: key,
            label,
            icon,
            accessibilityLabel: `${label}, ${pendingRequests}${hasMorePendingRequests ? ' ou mais' : ''} pendentes`,
            badge: { count: pendingRequests, plus: hasMorePendingRequests },
          }
          : { value: key, label, icon })}
        value={activeTab}
        onChange={onTabChange}
      />
    </>
  );
}

const styles = StyleSheet.create({
  headerRow: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between', gap: spacing.small },
  iconButton: { width: dimensions.minimumTouchTarget, height: dimensions.minimumTouchTarget, alignItems: 'center', justifyContent: 'center' },
  addSymbol: { position: 'absolute', right: spacing.extraSmall, bottom: spacing.extraSmall, color: colors.brandSecondary, backgroundColor: colors.background, fontSize: typography.body, fontFamily: fontFamily.bold },
  title: {
    color: colors.textPrimary,
    fontSize: typography.title,
    fontFamily: fontFamily.extraBold,
  },
});

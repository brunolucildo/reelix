import { HeaderActions, ScreenHeader } from '@/components/navigation/screen-header';
import { SegmentedControl } from '@/components/ui/segmented-control';
import type { SocialTab } from '@/features/social/hooks/use-social-queries';

const socialTabs = [
  { key: 'feed', label: 'Feed', icon: 'home' },
  { key: 'requests', label: 'Solicitações', icon: 'profile' },
  { key: 'friends', label: 'Amigos', icon: 'friends' },
  { key: 'discover', label: 'Buscar', icon: 'search' },
  { key: 'activities', label: 'Atividades', icon: 'clock' },
] as const;

type Props = {
  activeTab: SocialTab;
  onTabChange: (tab: SocialTab) => void;
  pendingRequests: number;
  hasMorePendingRequests: boolean;
};

/** Title and the five sections of the Amigos tab (with the pending-requests badge). */
export function SocialHeader({ activeTab, onTabChange, pendingRequests, hasMorePendingRequests }: Props) {
  return (
    <>
      <ScreenHeader brand title="Amigos" subtitle="O que sua rede está assistindo" actions={<HeaderActions />} />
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

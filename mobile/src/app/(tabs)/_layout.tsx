import { Tabs } from 'expo-router/tabs';

import { TabBar, tabs } from '@/components/navigation/tab-bar';
import { colors } from '@/theme/tokens';

/**
 * The five tabs (Q4, option B). The group does not enter the URL: `/home`, `/search`, `/lists`,
 * `/social` and `/profile` keep their public paths and deep links. Screens draw their own
 * header (`ScreenHeader`), so the navigator's header is off.
 */
export default function TabsLayout() {
  return (
    <Tabs
      tabBar={(props) => <TabBar {...props} />}
      screenOptions={{ headerShown: false, sceneStyle: { backgroundColor: colors.background } }}
    >
      {tabs.map((tab) => (
        <Tabs.Screen key={tab.name} name={tab.name} options={{ title: tab.label }} />
      ))}
    </Tabs>
  );
}

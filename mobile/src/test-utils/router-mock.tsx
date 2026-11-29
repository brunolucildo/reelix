/**
 * Replaces `expo-router` in every test (see jest/setup.ts): navigation is a spy, not a navigator.
 * Tests assert where a screen sends the user (`mockRouter.push`) and set the route params with
 * `setSearchParams`. Screens that need a real navigator are out of scope for unit tests (E2E, 0023).
 */
import type { ReactNode } from 'react';
import { Pressable, Text } from 'react-native';

export const mockRouter = {
  push: jest.fn(),
  replace: jest.fn(),
  back: jest.fn(),
  navigate: jest.fn(),
  dismiss: jest.fn(),
  setParams: jest.fn(),
  canGoBack: jest.fn(() => true),
};

let searchParams: Record<string, string | undefined> = {};
let pathname = '/';

export function setSearchParams(params: Record<string, string | undefined>): void {
  searchParams = params;
}

export function setPathname(path: string): void {
  pathname = path;
}

export function resetRouter(): void {
  searchParams = {};
  pathname = '/';
  Object.values(mockRouter).forEach((mock) => mock.mockClear());
}

type LinkProps = { href: unknown; children?: ReactNode; accessibilityRole?: 'link'; style?: unknown; asChild?: boolean };

export const router = mockRouter;
export const useRouter = () => mockRouter;
export const useLocalSearchParams = () => searchParams;
export const useGlobalSearchParams = () => searchParams;
export const usePathname = () => pathname;
export const usePreventRemove = jest.fn();
export const useFocusEffect = jest.fn();

export function Link({ href, children }: LinkProps) {
  return (
    <Pressable accessibilityRole="link" onPress={() => mockRouter.push(href)}>
      {typeof children === 'string' ? <Text>{children}</Text> : children}
    </Pressable>
  );
}

/** Records the redirect instead of navigating. */
export function Redirect({ href }: { href: unknown }) {
  mockRouter.replace(href);
  return null;
}

export const Stack = Object.assign(({ children }: { children?: ReactNode }) => <>{children}</>, {
  Screen: () => null,
  Protected: ({ children }: { children?: ReactNode }) => <>{children}</>,
});

import { useReducedMotion as useReanimatedReducedMotion } from 'react-native-reanimated';

import { motion } from '@/theme/tokens';

type Duration = keyof typeof motion.duration;

/**
 * The app's single source for the system "reduce motion" preference (read by Reanimated when the app
 * starts). Every animation asks this hook and, when it is on, enters and leaves instantly.
 */
export function useReducedMotion(): boolean {
  return useReanimatedReducedMotion();
}

/** Duration of a token, or 0 when the user asked for reduced motion. */
export function useMotionDuration(duration: Duration): number {
  const reduced = useReducedMotion();
  return reduced ? 0 : motion.duration[duration];
}

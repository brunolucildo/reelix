import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import Reanimated, { Easing, useAnimatedStyle, useSharedValue, withTiming } from 'react-native-reanimated';
import { useSafeAreaInsets } from 'react-native-safe-area-context';

import { Icon } from '@/components/ui/icon';

import { isUnauthorizedError } from '@/lib/api-error';
import { useMotionDuration } from '@/lib/use-reduced-motion';
import { borderWidths, colors, dimensions, elevation, fontFamily, lineHeights, motion, radii, spacing, typography, zIndices } from '@/theme/tokens';

type ToastTone = 'error' | 'success';

type Toast = {
  id: number;
  message: string;
  tone: ToastTone;
};

type ToastContextValue = {
  toast: Toast | null;
  showToast: (message: string, tone?: ToastTone) => void;
  showError: (message: string) => void;
  dismissToast: () => void;
};

const TOAST_DURATION_MS = 5000;
const [x1, y1, x2, y2] = motion.easing.standard;

const ToastContext = createContext<ToastContextValue | null>(null);

export function ToastProvider({ children }: { children: ReactNode }) {
  const [toast, setToast] = useState<Toast | null>(null);
  const nextId = useRef(0);

  const dismissToast = useCallback(() => setToast(null), []);
  const showToast = useCallback((message: string, tone: ToastTone = 'error') => {
    nextId.current += 1;
    setToast({ id: nextId.current, message, tone });
  }, []);
  const showError = useCallback((message: string) => showToast(message, 'error'), [showToast]);

  const value = useMemo(() => ({ toast, showToast, showError, dismissToast }), [toast, dismissToast, showError, showToast]);

  return (
    <ToastContext.Provider value={value}>
      <View style={styles.root}>
        {children}
        <ToastViewport />
      </View>
    </ToastContext.Provider>
  );
}

export function ToastViewport() {
  const { toast, dismissToast } = useToast();
  return toast ? <ToastView key={toast.id} toast={toast} onDismiss={dismissToast} /> : null;
}

function ToastView({ toast, onDismiss }: { toast: Toast; onDismiss: () => void }) {
  const insets = useSafeAreaInsets();
  const entranceDuration = useMotionDuration('base');
  const opacity = useSharedValue(entranceDuration === 0 ? 1 : 0);

  useEffect(() => {
    opacity.set(withTiming(1, { duration: entranceDuration, easing: Easing.bezier(x1, y1, x2, y2) }));
    const timeout = setTimeout(onDismiss, TOAST_DURATION_MS);
    return () => clearTimeout(timeout);
  }, [entranceDuration, onDismiss, opacity]);

  const animatedStyle = useAnimatedStyle(() => ({ opacity: opacity.get() }));

  const isError = toast.tone === 'error';

  return (
    <View pointerEvents="box-none" style={[styles.viewport, { top: insets.top + spacing.small }]}>
      <Reanimated.View
        accessibilityLiveRegion={isError ? 'assertive' : 'polite'}
        accessibilityRole={isError ? 'alert' : 'text'}
        style={[styles.toast, isError ? styles.toastError : styles.toastSuccess, animatedStyle]}
      >
        <View style={[styles.indicator, isError ? styles.indicatorError : styles.indicatorSuccess]} />
        <View style={styles.content}>
          <Text style={[styles.title, isError ? styles.titleError : styles.titleSuccess]}>
            {isError ? 'Algo deu errado' : 'Tudo certo'}
          </Text>
          <Text style={styles.message}>{toast.message}</Text>
        </View>
        <Pressable
          accessibilityLabel="Fechar aviso"
          accessibilityRole="button"
          hitSlop={spacing.small}
          onPress={onDismiss}
          style={({ pressed }) => [styles.close, pressed ? styles.closePressed : null]}
        >
          <Icon name="close" />
        </Pressable>
      </Reanimated.View>
    </View>
  );
}

export function useToast() {
  const context = useContext(ToastContext);
  if (!context) {
    throw new Error('useToast must be used inside ToastProvider.');
  }

  return context;
}

export function useErrorToast(error: unknown, message: string) {
  const { showError } = useToast();

  useEffect(() => {
    // A 401 is handled once, globally, by the QueryClient (session expired toast + logout).
    if (error && !isUnauthorizedError(error)) {
      showError(message);
    }
  }, [error, message, showError]);
}

const styles = StyleSheet.create({
  root: {
    flex: 1,
  },
  viewport: {
    position: 'absolute',
    left: spacing.medium,
    right: spacing.medium,
    alignItems: 'center',
    zIndex: zIndices.toast,
    elevation: zIndices.toast,
  },
  toast: {
    width: '100%',
    maxWidth: dimensions.toastMaxWidth,
    flexDirection: 'row',
    alignItems: 'flex-start',
    gap: spacing.small,
    padding: spacing.medium,
    borderWidth: borderWidths.thin,
    borderRadius: radii.medium,
    backgroundColor: colors.surfaceElevated,
    ...elevation.overlay,
  },
  toastError: {
    borderColor: colors.error,
  },
  toastSuccess: {
    borderColor: colors.success,
  },
  indicator: {
    width: dimensions.indicatorWidth,
    alignSelf: 'stretch',
    borderRadius: radii.pill,
  },
  indicatorError: {
    backgroundColor: colors.error,
  },
  indicatorSuccess: {
    backgroundColor: colors.success,
  },
  content: {
    flex: 1,
    gap: spacing.extraSmall,
  },
  title: {
    fontSize: typography.bodySmall,
    fontFamily: fontFamily.bold,
  },
  titleError: {
    color: colors.error,
  },
  titleSuccess: {
    color: colors.success,
  },
  message: {
    color: colors.textPrimary,
    fontSize: typography.bodySmall,
    fontFamily: fontFamily.regular,
    lineHeight: lineHeights.bodySmall,
  },
  close: {
    width: dimensions.minimumTouchTarget,
    height: dimensions.minimumTouchTarget,
    marginTop: -spacing.small,
    marginRight: -spacing.small,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: radii.pill,
  },
  closePressed: {
    backgroundColor: colors.surface,
  },
});

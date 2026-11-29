import { screen } from '@testing-library/react-native';

type HostElement = ReturnType<typeof screen.getByText>;

/**
 * The visible error toast: its title, walked up to the container with role "alert" (a plain View,
 * so `getByRole` does not match it; the close button must stay reachable on its own). Returns
 * null when no error toast is shown.
 */
export function queryErrorToast(): HostElement | null {
  const title = screen.queryByText('Algo deu errado');
  let element: HostElement | null = title;
  while (element && element.props.accessibilityRole !== 'alert') {
    element = element.parent as HostElement | null;
  }
  return element;
}

/** The text of the error toast, or null when none is shown. */
export function errorToastText(): string | null {
  const toast = queryErrorToast();
  if (!toast) {
    return null;
  }
  const texts: string[] = [];
  const collect = (node: unknown) => {
    if (typeof node === 'string') texts.push(node);
    else if (node && typeof node === 'object' && 'children' in node) (node as { children: unknown[] }).children.forEach(collect);
  };
  collect(toast);
  return texts.join(' ');
}

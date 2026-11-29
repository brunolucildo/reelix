import { fireEvent, screen, userEvent } from '@testing-library/react-native';
import { useState } from 'react';
import { StyleSheet } from 'react-native';

import { Button, ConfirmDialog, EmptyState, Input } from '@/components/ui';
import { dimensions } from '@/theme/tokens';
import { renderWithProviders } from '@/test-utils/render';

describe('Button', () => {
  it('is a named button that reaches the 44 px target and fires once', async () => {
    const onPress = jest.fn();
    await renderWithProviders(<Button label="Salvar perfil" onPress={onPress} />);

    const button = screen.getByRole('button', { name: 'Salvar perfil' });
    await userEvent.setup().press(button);

    expect(onPress).toHaveBeenCalledTimes(1);
    const { minHeight } = StyleSheet.flatten(button.props.style) as { minHeight: number };
    expect(minHeight).toBeGreaterThanOrEqual(dimensions.minimumTouchTarget);
    expect(dimensions.minimumTouchTarget).toBe(44);
  });

  it('while loading keeps its name, reports busy and ignores presses', async () => {
    const onPress = jest.fn();
    await renderWithProviders(<Button label="Salvar perfil" loading onPress={onPress} />);

    const button = screen.getByRole('button', { name: 'Salvar perfil' });
    fireEvent.press(button);

    expect(button).toBeBusy();
    expect(onPress).not.toHaveBeenCalled();
  });

  it('when disabled says so and ignores presses', async () => {
    const onPress = jest.fn();
    await renderWithProviders(<Button label="Continuar" disabled onPress={onPress} />);

    fireEvent.press(screen.getByRole('button', { name: 'Continuar' }));

    expect(screen.getByRole('button', { name: 'Continuar' })).toBeDisabled();
    expect(onPress).not.toHaveBeenCalled();
  });
});

describe('Input', () => {
  function Controlled({ error }: { error?: string }) {
    const [value, setValue] = useState('');
    return <Input label="E-mail" value={value} onChangeText={setValue} error={error} />;
  }

  it('is reachable by its visible label and takes typing', async () => {
    await renderWithProviders(<Controlled />);

    await userEvent.setup().type(screen.getByLabelText('E-mail'), 'ana@example.com');

    expect(screen.getByLabelText('E-mail')).toHaveDisplayValue('ana@example.com');
  });

  it('shows the validation message inline as an alert', async () => {
    await renderWithProviders(<Controlled error="Informe um e-mail válido." />);

    expect(screen.getByRole('alert')).toHaveTextContent('Informe um e-mail válido.');
  });
});

describe('EmptyState', () => {
  it('invites to act with its single action', async () => {
    const onPress = jest.fn();
    await renderWithProviders(
      <EmptyState
        title="Você ainda não segue ninguém"
        description="Busque pessoas pelo nome de exibição."
        action={{ label: 'Buscar pessoas', onPress }}
      />,
    );

    expect(screen.getByText('Você ainda não segue ninguém')).toBeOnTheScreen();
    await userEvent.setup().press(screen.getByRole('button', { name: 'Buscar pessoas' }));
    expect(onPress).toHaveBeenCalledTimes(1);
  });
});

describe('ConfirmDialog', () => {
  const render = (overrides: Partial<Parameters<typeof ConfirmDialog>[0]> = {}) => {
    const props = {
      visible: true,
      title: 'Excluir lista?',
      description: 'A lista e seus títulos serão removidos.',
      confirmLabel: 'Excluir lista',
      destructive: true,
      onConfirm: jest.fn(),
      onCancel: jest.fn(),
      ...overrides,
    };
    return renderWithProviders(<ConfirmDialog {...props} />).then(() => props);
  };

  it('names the action and runs it only on confirm', async () => {
    const props = await render();
    const user = userEvent.setup();

    await user.press(screen.getByRole('button', { name: 'Cancelar' }));
    expect(props.onCancel).toHaveBeenCalledTimes(1);
    expect(props.onConfirm).not.toHaveBeenCalled();

    await user.press(screen.getByRole('button', { name: 'Excluir lista' }));
    expect(props.onConfirm).toHaveBeenCalledTimes(1);
  });

  it('while busy cannot be cancelled and shows the confirm as busy', async () => {
    await render({ busy: true });

    expect(screen.getByRole('button', { name: 'Cancelar' })).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Excluir lista' })).toBeBusy();
  });

  it('renders nothing while hidden', async () => {
    await render({ visible: false });

    expect(screen.queryByText('Excluir lista?')).not.toBeOnTheScreen();
  });
});

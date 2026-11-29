import { screen, userEvent } from '@testing-library/react-native';
import { useState } from 'react';
import { Text } from 'react-native';

import { IconAction, Switch } from '@/components/ui';
import { renderWithProviders } from '@/test-utils/render';

function ControlledSwitch() {
  const [value, setValue] = useState(false);
  return <Switch label="Atividades sociais" description="Solicitações de amizade." value={value} onValueChange={setValue} />;
}

function ControlledFavorite() {
  const [selected, setSelected] = useState(false);
  return (
    <IconAction label={selected ? 'Remover dos favoritos' : 'Adicionar aos favoritos'} selected={selected} onPress={() => setSelected(!selected)}>
      <Text>F</Text>
    </IconAction>
  );
}

// Native semantics (accessibilityState); the web attribute (aria-checked) is checked by the E2E suite,
// because on Android and iOS React Native folds aria-checked into accessibilityState.
describe('Switch', () => {
  it('is one switch with label, description and a checked state that follows the value', async () => {
    await renderWithProviders(<ControlledSwitch />);

    const toggle = screen.getByRole('switch', { name: 'Atividades sociais. Solicitações de amizade.' });
    expect(toggle).not.toBeChecked();

    await userEvent.setup().press(toggle);

    expect(toggle).toBeChecked();
    expect(screen.getAllByRole('switch')).toHaveLength(1);
  });
});

describe('IconAction', () => {
  it('as a toggle is a checkbox whose checked state follows `selected`', async () => {
    await renderWithProviders(<ControlledFavorite />);

    const add = screen.getByRole('checkbox', { name: 'Adicionar aos favoritos' });
    expect(add).not.toBeChecked();

    await userEvent.setup().press(add);

    const remove = screen.getByRole('checkbox', { name: 'Remover dos favoritos' });
    expect(remove).toBeChecked();
  });

  it('as a radio reports checked, and as a plain action stays a button', async () => {
    await renderWithProviders(
      <>
        <IconAction label="Nota 4" radio selected onPress={jest.fn()}><Text>4</Text></IconAction>
        <IconAction label="Compartilhar" onPress={jest.fn()}><Text>C</Text></IconAction>
      </>,
    );

    expect(screen.getByRole('radio', { name: 'Nota 4' })).toBeChecked();
    expect(screen.getByRole('button', { name: 'Compartilhar' })).toBeOnTheScreen();
    expect(screen.queryByRole('checkbox', { name: 'Compartilhar' })).toBeNull();
  });
});

import { offsetToReveal } from '@/components/ui/segmented-control';

/** An option starting at `x`, `size` wide, in the scroll content. */
const span = (x: number, size: number) => ({ x, width: size });

describe('offsetToReveal (spec 0033, R5)', () => {
  const viewport = 300;
  const margin = 16;

  it('scrolls forward until an option cut at the right edge is fully visible', () => {
    // "Listas" starts at 280 and is 80 wide: only 20 px show in a 300 px viewport at offset 0.
    expect(offsetToReveal(span(280, 80), viewport, 0, margin)).toBe(280 + 80 - 300 + 16);
  });

  it('scrolls back until an option cut at the left edge is fully visible', () => {
    expect(offsetToReveal(span(40, 100), viewport, 120, margin)).toBe(24);
  });

  it('never scrolls before the start of the content', () => {
    expect(offsetToReveal(span(0, 100), viewport, 60, margin)).toBe(0);
  });

  it('does not scroll when the option is already fully visible', () => {
    expect(offsetToReveal(span(100, 80), viewport, 50, margin)).toBeNull();
  });
});

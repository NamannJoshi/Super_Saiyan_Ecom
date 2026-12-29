import { safeReturnUrl } from './return-url';

describe('safeReturnUrl', () => {
  it('keeps in-app paths', () => {
    expect(safeReturnUrl('/cart')).toBe('/cart');
    expect(safeReturnUrl('/products/42?tab=reviews')).toBe('/products/42?tab=reviews');
  });

  it.each([null, undefined, '', 'cart', '//evil.example', '/\\evil.example', 'https://evil.example', 'javascript:alert(1)'])(
    'falls back to / for %s',
    (value) => {
      expect(safeReturnUrl(value)).toBe('/');
    },
  );

  it('never loops back to the auth pages', () => {
    expect(safeReturnUrl('/login')).toBe('/');
    expect(safeReturnUrl('/register?returnUrl=%2Fcart')).toBe('/');
  });
});

import { describe, expect, it } from 'vitest';
import { isTrustedImageUrl, MAX_IMAGE_BYTES, validateImageFile } from './image-rules';

const file = (name: string, type: string, size = 1000) => ({ name, type, size });

describe('validateImageFile', () => {
  it('accepts jpg, png and webp', () => {
    expect(validateImageFile(file('a.jpg', 'image/jpeg'))).toBeNull();
    expect(validateImageFile(file('a.JPEG', 'image/jpeg'))).toBeNull();
    expect(validateImageFile(file('a.png', 'image/png'))).toBeNull();
    expect(validateImageFile(file('a.webp', 'image/webp'))).toBeNull();
  });

  it('rejects other extensions and mismatched types', () => {
    expect(validateImageFile(file('a.gif', 'image/gif'))).toContain('not allowed');
    expect(validateImageFile(file('a.pdf', 'application/pdf'))).toContain('not allowed');
    expect(validateImageFile(file('noext', 'image/png'))).toContain('not allowed');
    expect(validateImageFile(file('a.png', 'application/pdf'))).toContain('not a JPEG');
  });

  it('rejects empty and oversized files', () => {
    expect(validateImageFile(file('a.png', 'image/png', 0))).toContain('empty');
    expect(validateImageFile(file('a.png', 'image/png', MAX_IMAGE_BYTES + 1))).toContain('too large');
    expect(validateImageFile(file('a.png', 'image/png', MAX_IMAGE_BYTES))).toBeNull();
  });
});

describe('isTrustedImageUrl', () => {
  const ok = 'https://res.cloudinary.com/demo/image/upload/v1/products/a.jpg';

  it('accepts our cloud over https', () => {
    expect(isTrustedImageUrl(ok, 'demo')).toBe(true);
  });

  it('rejects other clouds, hosts, schemes and garbage', () => {
    expect(isTrustedImageUrl(ok, 'other')).toBe(false);
    expect(isTrustedImageUrl(ok.replace('https', 'http'), 'demo')).toBe(false);
    expect(isTrustedImageUrl('https://evil.example/demo/image/upload/a.jpg', 'demo')).toBe(false);
    expect(isTrustedImageUrl('https://res.cloudinary.com.evil.example/demo/image/upload/a.jpg', 'demo')).toBe(false);
    expect(isTrustedImageUrl('not a url', 'demo')).toBe(false);
  });
});

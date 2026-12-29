/** Client-side image rules. UX only: the API and Cloudinary enforce the same limits. */
export const ALLOWED_IMAGE_EXTENSIONS = ['jpg', 'jpeg', 'png', 'webp'] as const;
export const ALLOWED_IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/webp'] as const;
export const MAX_IMAGE_BYTES = 5 * 1024 * 1024;
export const MAX_IMAGES = 6;

/** Returns why the file can't be uploaded, or null when it is fine. */
export function validateImageFile(file: { name: string; type: string; size: number }): string | null {
  const ext = file.name.includes('.') ? file.name.split('.').pop()!.toLowerCase() : '';
  if (!(ALLOWED_IMAGE_EXTENSIONS as readonly string[]).includes(ext))
    return `"${file.name}" is not allowed. Use ${ALLOWED_IMAGE_EXTENSIONS.join(', ')}.`;
  if (!(ALLOWED_IMAGE_TYPES as readonly string[]).includes(file.type))
    return `"${file.name}" is not a JPEG, PNG or WebP image.`;
  if (file.size <= 0) return `"${file.name}" is empty.`;
  if (file.size > MAX_IMAGE_BYTES)
    return `"${file.name}" is too large (max ${MAX_IMAGE_BYTES / 1024 / 1024} MB).`;
  return null;
}

/** True when the URL is https on Cloudinary's delivery host, inside our cloud's image uploads. */
export function isTrustedImageUrl(url: string, cloudName: string): boolean {
  try {
    const u = new URL(url);
    return (
      u.protocol === 'https:' &&
      u.hostname === 'res.cloudinary.com' &&
      u.pathname.startsWith(`/${cloudName}/image/upload/`)
    );
  } catch {
    return false;
  }
}

/** Resolves true when the browser can actually load the image at `url`. */
export function imageLoads(url: string, timeoutMs = 15000): Promise<boolean> {
  return new Promise((resolve) => {
    const img = new Image();
    const timer = setTimeout(() => done(false), timeoutMs);
    const done = (ok: boolean) => {
      clearTimeout(timer);
      img.onload = img.onerror = null;
      resolve(ok);
    };
    img.onload = () => done(img.naturalWidth > 0);
    img.onerror = () => done(false);
    img.src = url;
  });
}

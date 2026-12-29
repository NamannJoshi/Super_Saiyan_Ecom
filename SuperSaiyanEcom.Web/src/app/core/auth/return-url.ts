/**
 * The page to go back to after signing in. Only same-app paths are accepted: "//evil.com" or
 * "https://evil.com" in a crafted login link must not turn the login page into an open redirect.
 */
export function safeReturnUrl(value: string | null | undefined): string {
  if (!value || !value.startsWith('/') || value.startsWith('//') || value.startsWith('/\\')) return '/';
  if (value.startsWith('/login') || value.startsWith('/register')) return '/';
  return value;
}

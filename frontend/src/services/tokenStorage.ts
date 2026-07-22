// JWT persistence for this prototype.
//
// SECURITY TRADE-OFF: the token is stored in localStorage so the session
// survives page reloads and is simple to reason about for the assignment.
// localStorage is readable by any JavaScript on the origin, so it is exposed
// to XSS. A production system should prefer a short-lived token held in memory
// combined with an httpOnly, Secure, SameSite refresh cookie the browser JS
// cannot read. Only the JWT is stored here — never passwords or profile data.

const TOKEN_KEY = 'trp.auth.token';

export const tokenStorage = {
  get(): string | null {
    return localStorage.getItem(TOKEN_KEY);
  },
  set(token: string): void {
    localStorage.setItem(TOKEN_KEY, token);
  },
  clear(): void {
    localStorage.removeItem(TOKEN_KEY);
  },
};

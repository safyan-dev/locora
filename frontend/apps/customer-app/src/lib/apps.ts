/**
 * Where the admin app lives.
 *
 * In development the two apps run on separate ports; in production they are separate origins.
 * Kept in one place so the redirect and any future cross-app link agree.
 */
export const adminAppUrl = String(import.meta.env.VITE_ADMIN_APP_URL ?? 'http://localhost:5174')

import type { LayoutServerLoad } from './$types';

/** Expose the current session's identity to every page for nav / auth-state rendering. */
export const load: LayoutServerLoad = ({ locals }) => ({ user: locals.user });

import { redirect, type RequestHandler } from '@sveltejs/kit';
import { env } from '$env/dynamic/private';
import { logout } from '$lib/server/auth';
import { SESSION_COOKIE, clearSessionCookie, unseal } from '$lib/server/session';

/** Revoke the refresh token server-side and clear the session cookie. POST — state-changing. */
export const POST: RequestHandler = async ({ cookies, fetch }) => {
	const secret = env.SESSION_SECRET;
	const sealed = cookies.get(SESSION_COOKIE);
	if (secret && sealed) {
		const session = await unseal(sealed, secret);
		if (session) await logout(session.refresh, fetch);
	}
	clearSessionCookie(cookies);
	redirect(303, '/');
};

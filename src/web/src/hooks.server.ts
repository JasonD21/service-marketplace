import type { Handle } from '@sveltejs/kit';
import { env } from '$env/dynamic/private';
import { refreshSession } from '$lib/server/auth';
import {
	SESSION_COOKIE,
	clearSessionCookie,
	decodeUser,
	setSessionCookie,
	unseal
} from '$lib/server/session';

// Refresh a little ahead of expiry so a request never leaves with an already-dead access token.
const REFRESH_SKEW_SECONDS = 15;

export const handle: Handle = async ({ event, resolve }) => {
	event.locals.user = null;
	event.locals.accessToken = null;

	const secret = env.SESSION_SECRET;
	const sealed = event.cookies.get(SESSION_COOKIE);
	// No secret ⇒ sessions can't be read/written; public pages still work, auth is inert.
	if (secret && sealed) {
		let session = await unseal(sealed, secret);
		const now = Math.floor(Date.now() / 1000);

		// Silent refresh: access token expired (or about to) but the refresh token may still be good.
		if (session && session.accessExp <= now + REFRESH_SKEW_SECONDS) {
			const refreshed = await refreshSession(session.refresh, event.fetch);
			if (refreshed) {
				session = refreshed;
				await setSessionCookie(event.cookies, session, secret);
			} else {
				clearSessionCookie(event.cookies);
				session = null;
			}
		}

		if (session) {
			event.locals.accessToken = session.access;
			event.locals.user = decodeUser(session.access);
		}
	}

	return resolve(event);
};

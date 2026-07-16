import { env } from '$env/dynamic/private';
import type { Cookies } from '@sveltejs/kit';
import { apiServer } from '$lib/server/api';
import { SESSION_COOKIE, setSessionCookie, unseal, type Session } from '$lib/server/session';

/** Shape of the API's AuthResponse (§9). */
type AuthResponse = {
	accessToken: string;
	accessTokenExpiresAt: string;
	refreshToken: string;
	refreshTokenExpiresAt: string;
	isNewUser: boolean;
};

function toSession(r: AuthResponse): Session {
	return {
		access: r.accessToken,
		accessExp: Math.floor(Date.parse(r.accessTokenExpiresAt) / 1000),
		refresh: r.refreshToken,
		refreshExp: Math.floor(Date.parse(r.refreshTokenExpiresAt) / 1000)
	};
}

/** Fire-and-forget from the caller's perspective: the API is always enumeration-safe here. */
export async function requestMagicLink(email: string, fetchFn: typeof fetch): Promise<void> {
	await apiServer(
		'/api/auth/magic/request',
		{
			method: 'POST',
			body: JSON.stringify({ email })
		},
		undefined,
		fetchFn
	);
}

export async function verifyMagicLink(
	token: string,
	fetchFn: typeof fetch
): Promise<Session | null> {
	const res = await apiServer(
		'/api/auth/magic/verify',
		{
			method: 'POST',
			body: JSON.stringify({ token })
		},
		undefined,
		fetchFn
	);
	if (!res.ok) return null;
	return toSession((await res.json()) as AuthResponse);
}

export async function refreshSession(
	refreshToken: string,
	fetchFn: typeof fetch
): Promise<Session | null> {
	const res = await apiServer(
		'/api/auth/refresh',
		{
			method: 'POST',
			body: JSON.stringify({ refreshToken })
		},
		undefined,
		fetchFn
	);
	if (!res.ok) return null;
	return toSession((await res.json()) as AuthResponse);
}

export async function logout(refreshToken: string, fetchFn: typeof fetch): Promise<void> {
	await apiServer(
		'/api/auth/logout',
		{
			method: 'POST',
			body: JSON.stringify({ refreshToken })
		},
		undefined,
		fetchFn
	);
}

/**
 * Force a token rotation and re-seal the cookie — used right after a domain change that alters the
 * caller's claims (e.g. becoming a provider) so the new `provider`/`provider_id` claims land in the
 * session immediately rather than on the next silent refresh.
 */
export async function forceSessionRefresh(cookies: Cookies, fetchFn: typeof fetch): Promise<void> {
	const secret = env.SESSION_SECRET;
	const sealed = cookies.get(SESSION_COOKIE);
	if (!secret || !sealed) return;
	const session = await unseal(sealed, secret);
	if (!session) return;
	const refreshed = await refreshSession(session.refresh, fetchFn);
	if (refreshed) await setSessionCookie(cookies, refreshed, secret);
}

/** Open a seeded-persona session (the three demo doors). Null if the API declines/disabled. */
export async function demoLogin(persona: string, fetchFn: typeof fetch): Promise<Session | null> {
	const res = await apiServer(
		'/api/auth/demo-login',
		{
			method: 'POST',
			body: JSON.stringify({ persona })
		},
		undefined,
		fetchFn
	);
	if (!res.ok) return null;
	return toSession((await res.json()) as AuthResponse);
}

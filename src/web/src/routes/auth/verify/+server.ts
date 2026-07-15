import { redirect, type RequestHandler } from '@sveltejs/kit';
import { env } from '$env/dynamic/private';
import { verifyMagicLink } from '$lib/server/auth';
import { setSessionCookie } from '$lib/server/session';

/**
 * The magic link lands here (a top-level GET navigation from the email). Verify server-side against
 * the API, seal the returned tokens into the session cookie, then redirect to a FIXED local
 * destination (§7.3 — no open redirect: the target is never taken from the request).
 */
export const GET: RequestHandler = async ({ url, cookies, fetch }) => {
	const token = url.searchParams.get('token');
	if (!token) redirect(303, '/auth?error=missing');

	const secret = env.SESSION_SECRET;
	if (!secret) redirect(303, '/auth?error=config');

	const session = await verifyMagicLink(token, fetch);
	if (!session) redirect(303, '/auth?error=invalid');

	await setSessionCookie(cookies, session, secret);
	redirect(303, '/');
};

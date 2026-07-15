import { env } from '$env/dynamic/private';
import { fail, redirect, type Actions, type ServerLoad } from '@sveltejs/kit';
import { demoLogin, requestMagicLink } from '$lib/server/auth';
import { setSessionCookie } from '$lib/server/session';

export const load: ServerLoad = async ({ locals }) => {
	// Already signed in — no reason to show the sign-in screen.
	if (locals.user) redirect(303, '/');
	return {};
};

export const actions: Actions = {
	// The "continue with email" form: request a magic link.
	request: async ({ request, fetch }) => {
		const data = await request.formData();
		const email = (data.get('email') ?? '').toString().trim();

		// Light client-facing check for UX; the API is the authoritative validator.
		if (!email || !email.includes('@')) {
			return fail(400, { email, error: 'Enter a valid email address.' });
		}

		// Enumeration-safe: the API returns the same result regardless, and so do we.
		await requestMagicLink(email, fetch);
		return { sent: true, email };
	},

	// The demo doors: open a seeded persona session and land on its home surface.
	demo: async ({ request, fetch, cookies }) => {
		const secret = env.SESSION_SECRET;
		if (!secret) return fail(500, { error: 'Demo sign-in is unavailable.' });

		const data = await request.formData();
		const persona = (data.get('persona') ?? '').toString();

		const session = await demoLogin(persona, fetch);
		if (!session) return fail(400, { error: 'Could not open the demo session.' });

		await setSessionCookie(cookies, session, secret);
		const destination =
			persona === 'provider' ? '/dashboard' : persona === 'admin' ? '/admin' : '/';
		redirect(303, destination);
	}
};

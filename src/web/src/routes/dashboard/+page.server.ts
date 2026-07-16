import { fail, redirect, type Actions, type ServerLoad } from '@sveltejs/kit';
import { apiServer } from '$lib/server/api';
import { forceSessionRefresh } from '$lib/server/auth';

type OnboardStatus = { status: string; payoutReady: boolean; profileComplete: boolean };
type Bank = { name: string; code: string };

export const load: ServerLoad = async ({ locals, fetch }) => {
	if (!locals.user || !locals.accessToken) redirect(303, '/auth');
	const token = locals.accessToken;

	const statusRes = await apiServer('/api/provider/onboard/status', {}, token, fetch);
	const status: OnboardStatus = statusRes.ok
		? await statusRes.json()
		: { status: 'None', payoutReady: false, profileComplete: false };

	let profile: unknown = null;
	if (status.status !== 'None') {
		const meRes = await apiServer('/api/provider/me', {}, token, fetch);
		if (meRes.ok) profile = await meRes.json();
	}

	// The bank list is only needed for the payout form (before payout-ready).
	let banks: Bank[] = [];
	if (!status.payoutReady) {
		const banksRes = await apiServer('/api/provider/banks', {}, token, fetch);
		if (banksRes.ok) banks = await banksRes.json();
	}

	return { status, profile, banks, email: locals.user.email };
};

export const actions: Actions = {
	// Become a provider + set up payouts.
	payout: async ({ request, locals, cookies, fetch }) => {
		if (!locals.accessToken) redirect(303, '/auth');
		const data = await request.formData();
		const body = {
			displayName: (data.get('displayName') ?? '').toString().trim(),
			bankCode: (data.get('bankCode') ?? '').toString(),
			bankName: (data.get('bankName') ?? '').toString() || undefined,
			accountNumber: (data.get('accountNumber') ?? '').toString().trim()
		};
		if (!body.displayName || !body.bankCode || !body.accountNumber) {
			return fail(400, {
				payoutError: 'Please fill in your name, bank, and account number.',
				values: body
			});
		}

		const res = await apiServer(
			'/api/provider/payout-account',
			{ method: 'POST', body: JSON.stringify(body) },
			locals.accessToken,
			fetch
		);
		if (!res.ok) {
			const problem = await res.json().catch(() => ({}));
			return fail(400, {
				payoutError: problem.detail ?? problem.title ?? 'Could not set up your payout account.',
				values: body
			});
		}

		// New provider ⇒ refresh the session so the `provider` claim shows up in the nav now.
		await forceSessionRefresh(cookies, fetch);
		return { payoutOk: true };
	},

	// Edit the provider profile.
	profile: async ({ request, locals, fetch }) => {
		if (!locals.accessToken) redirect(303, '/auth');
		const data = await request.formData();
		const body = {
			displayName: (data.get('displayName') ?? '').toString().trim(),
			bio: (data.get('bio') ?? '').toString().trim() || null,
			category: (data.get('category') ?? '').toString().trim() || null,
			location: (data.get('location') ?? '').toString().trim() || null,
			defaultBookingMode: (data.get('defaultBookingMode') ?? 'Instant').toString()
		};
		if (!body.displayName) return fail(400, { profileError: 'Display name is required.' });

		const res = await apiServer(
			'/api/provider/me',
			{ method: 'PUT', body: JSON.stringify(body) },
			locals.accessToken,
			fetch
		);
		if (!res.ok) return fail(400, { profileError: 'Could not save your profile.' });
		return { profileOk: true };
	}
};

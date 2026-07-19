import { fail, redirect, type Actions, type ServerLoad } from '@sveltejs/kit';
import { apiServer } from '$lib/server/api';

export const load: ServerLoad = async ({ locals, fetch }) => {
	if (!locals.user || !locals.accessToken) redirect(303, '/auth');
	const res = await apiServer('/api/bookings', {}, locals.accessToken, fetch);
	const bookings = res.ok ? await res.json() : [];
	return { bookings, email: locals.user.email };
};

export const actions: Actions = {
	cancel: async ({ request, locals, fetch }) => {
		if (!locals.accessToken) redirect(303, '/auth');
		const d = await request.formData();
		const id = (d.get('id') ?? '').toString();
		const reason = (d.get('reason') ?? '').toString().trim() || null;

		const res = await apiServer(
			`/api/bookings/${id}/cancel`,
			{ method: 'POST', body: JSON.stringify({ reason }) },
			locals.accessToken,
			fetch
		);
		if (!res.ok) {
			const problem = await res.json().catch(() => ({}));
			return fail(400, {
				cancelError: problem.detail ?? problem.title ?? 'Could not cancel the booking.'
			});
		}
		const { refundEligible } = await res.json();
		return { cancelled: true, refundEligible };
	}
};

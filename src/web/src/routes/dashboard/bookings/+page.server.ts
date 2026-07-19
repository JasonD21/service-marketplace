import { fail, redirect, type Actions, type ServerLoad } from '@sveltejs/kit';
import { apiServer } from '$lib/server/api';

export const load: ServerLoad = async ({ locals, fetch }) => {
	if (!locals.user || !locals.accessToken) redirect(303, '/auth');
	const res = await apiServer('/api/provider/bookings', {}, locals.accessToken, fetch);
	const bookings = res.ok ? await res.json() : [];
	return { bookings };
};

function transition(path: string) {
	return async ({
		request,
		locals,
		fetch
	}: Parameters<NonNullable<Actions[string]>>[0]): Promise<unknown> => {
		if (!locals.accessToken) redirect(303, '/auth');
		const d = await request.formData();
		const id = (d.get('id') ?? '').toString();
		const reason = (d.get('reason') ?? '').toString().trim() || null;

		const res = await apiServer(
			`/api/provider/bookings/${id}/${path}`,
			path === 'approve' || path === 'complete'
				? { method: 'POST' }
				: { method: 'POST', body: JSON.stringify({ reason }) },
			locals.accessToken,
			fetch
		);
		if (!res.ok) {
			const problem = await res.json().catch(() => ({}));
			return fail(400, {
				error: problem.detail ?? problem.title ?? 'That action is not available.'
			});
		}
		return { ok: true };
	};
}

export const actions: Actions = {
	approve: transition('approve'),
	decline: transition('decline'),
	complete: transition('complete'),
	cancel: transition('cancel')
};

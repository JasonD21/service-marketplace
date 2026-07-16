import { fail, redirect, type Actions, type ServerLoad } from '@sveltejs/kit';
import { apiServer } from '$lib/server/api';

export const load: ServerLoad = async ({ locals, fetch }) => {
	if (!locals.user || !locals.accessToken) redirect(303, '/auth');
	const res = await apiServer('/api/provider/services', {}, locals.accessToken, fetch);
	const services = res.ok ? await res.json() : [];
	return { services };
};

export const actions: Actions = {
	// Create (no id) or update (id present).
	save: async ({ request, locals, fetch }) => {
		if (!locals.accessToken) redirect(303, '/auth');
		const data = await request.formData();
		const id = (data.get('id') ?? '').toString();

		const title = (data.get('title') ?? '').toString().trim();
		const durationMinutes = Number(data.get('durationMinutes') ?? 0);
		const price = Number(data.get('price') ?? 0);
		const body = {
			title,
			description: (data.get('description') ?? '').toString().trim() || null,
			category: (data.get('category') ?? '').toString().trim() || null,
			durationMinutes,
			price,
			bookingMode: (data.get('bookingMode') ?? 'Instant').toString(),
			isActive: data.get('isActive') === 'on'
		};

		if (!title || durationMinutes < 5 || price <= 0) {
			return fail(400, {
				error: 'A title, a duration (≥ 5 min) and a price above 0 are required.',
				values: { ...body, id }
			});
		}

		const res = id
			? await apiServer(
					`/api/provider/services/${id}`,
					{ method: 'PUT', body: JSON.stringify(body) },
					locals.accessToken,
					fetch
				)
			: await apiServer(
					'/api/provider/services',
					{ method: 'POST', body: JSON.stringify(body) },
					locals.accessToken,
					fetch
				);

		if (!res.ok) {
			const problem = await res.json().catch(() => ({}));
			return fail(res.status === 403 ? 403 : 400, {
				error: problem.detail ?? problem.title ?? 'Could not save the service.',
				values: { ...body, id }
			});
		}
		return { saved: true };
	},

	// Soft-delete.
	deactivate: async ({ request, locals, fetch }) => {
		if (!locals.accessToken) redirect(303, '/auth');
		const data = await request.formData();
		const id = (data.get('id') ?? '').toString();
		await apiServer(
			`/api/provider/services/${id}`,
			{ method: 'DELETE' },
			locals.accessToken,
			fetch
		);
		return { saved: true };
	}
};

import { error, fail, type Actions, type ServerLoad } from '@sveltejs/kit';
import { apiServer } from '$lib/server/api';

export const load: ServerLoad = async ({ params, url, fetch }) => {
	const id = params.id as string;

	const [providerRes, servicesRes] = await Promise.all([
		apiServer(`/api/providers/${id}`, {}, undefined, fetch),
		apiServer(`/api/providers/${id}/services`, {}, undefined, fetch)
	]);
	if (!providerRes.ok) error(404, 'Provider not found');

	const provider = await providerRes.json();
	const services = servicesRes.ok ? await servicesRes.json() : [];
	const serviceId = url.searchParams.get('serviceId') ?? services[0]?.id ?? null;

	let slots: { startUtc: string; endUtc: string }[] = [];
	if (serviceId) {
		const from = new Date().toISOString().slice(0, 10);
		const to = new Date(Date.now() + 14 * 86_400_000).toISOString().slice(0, 10);
		const availRes = await apiServer(
			`/api/providers/${id}/availability?serviceId=${serviceId}&from=${from}&to=${to}`,
			{},
			undefined,
			fetch
		);
		if (availRes.ok) slots = await availRes.json();
	}

	return { provider, services, serviceId, slots };
};

export const actions: Actions = {
	book: async ({ request, locals, fetch }) => {
		if (!locals.accessToken) return fail(401, { bookError: 'Sign in to book a lesson.' });

		const d = await request.formData();
		const body = {
			serviceId: (d.get('serviceId') ?? '').toString(),
			startUtc: (d.get('startUtc') ?? '').toString(),
			customerNote: (d.get('customerNote') ?? '').toString().trim() || null
		};
		if (!body.serviceId || !body.startUtc) return fail(400, { bookError: 'Pick a slot first.' });

		const res = await apiServer(
			'/api/bookings',
			{ method: 'POST', body: JSON.stringify(body) },
			locals.accessToken,
			fetch
		);
		if (!res.ok) {
			const problem = await res.json().catch(() => ({}));
			return fail(res.status, {
				bookError: problem.detail ?? problem.title ?? 'Could not book that slot.'
			});
		}
		const booking = await res.json();
		return { booked: { status: booking.status as string, startUtc: booking.startUtc as string } };
	}
};

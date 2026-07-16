import { error, type ServerLoad } from '@sveltejs/kit';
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

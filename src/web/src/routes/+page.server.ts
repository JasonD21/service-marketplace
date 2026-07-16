import type { ServerLoad } from '@sveltejs/kit';
import { apiServer } from '$lib/server/api';

type ProviderCard = {
	id: string;
	displayName: string;
	category: string | null;
	location: string | null;
	avgRating: number;
	reviewCount: number;
	serviceCount: number;
	fromPrice: number | null;
	currency: string;
};
type Page = { items: ProviderCard[]; total: number; limit: number; offset: number };

export const load: ServerLoad = async ({ url, fetch }) => {
	const category = url.searchParams.get('category') ?? '';
	const q = url.searchParams.get('q') ?? '';
	const offset = Number(url.searchParams.get('offset') ?? '0') || 0;

	const params = new URLSearchParams();
	if (category) params.set('category', category);
	if (q) params.set('q', q);
	if (offset) params.set('offset', String(offset));

	const res = await apiServer(`/api/providers?${params}`, {}, undefined, fetch);
	const page: Page = res.ok ? await res.json() : { items: [], total: 0, limit: 20, offset: 0 };

	return { page, category, q };
};

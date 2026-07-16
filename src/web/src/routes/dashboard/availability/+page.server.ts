import { fail, redirect, type Actions, type ServerLoad } from '@sveltejs/kit';
import { apiServer } from '$lib/server/api';

function firstError(problem: {
	errors?: Record<string, string[]>;
	detail?: string;
	title?: string;
}) {
	if (problem.errors) {
		const first = Object.values(problem.errors).flat()[0];
		if (first) return first;
	}
	return problem.detail ?? problem.title ?? 'Something went wrong.';
}

export const load: ServerLoad = async ({ locals, fetch }) => {
	if (!locals.user || !locals.accessToken) redirect(303, '/auth');
	const [rulesRes, exceptionsRes] = await Promise.all([
		apiServer('/api/provider/availability/rules', {}, locals.accessToken, fetch),
		apiServer('/api/provider/availability/exceptions', {}, locals.accessToken, fetch)
	]);
	return {
		rules: rulesRes.ok ? await rulesRes.json() : [],
		exceptions: exceptionsRes.ok ? await exceptionsRes.json() : []
	};
};

export const actions: Actions = {
	addRule: async ({ request, locals, fetch }) => {
		if (!locals.accessToken) redirect(303, '/auth');
		const d = await request.formData();
		const body = {
			dayOfWeek: (d.get('dayOfWeek') ?? 'Monday').toString(),
			startTime: (d.get('startTime') ?? '').toString(),
			endTime: (d.get('endTime') ?? '').toString(),
			timeZone: (d.get('timeZone') ?? 'Africa/Johannesburg').toString()
		};
		const res = await apiServer(
			'/api/provider/availability/rules',
			{ method: 'POST', body: JSON.stringify(body) },
			locals.accessToken,
			fetch
		);
		if (!res.ok) return fail(400, { ruleError: firstError(await res.json().catch(() => ({}))) });
		return { ok: true };
	},

	deleteRule: async ({ request, locals, fetch }) => {
		if (!locals.accessToken) redirect(303, '/auth');
		const id = (await request.formData()).get('id')?.toString() ?? '';
		await apiServer(
			`/api/provider/availability/rules/${id}`,
			{ method: 'DELETE' },
			locals.accessToken,
			fetch
		);
		return { ok: true };
	},

	addException: async ({ request, locals, fetch }) => {
		if (!locals.accessToken) redirect(303, '/auth');
		const d = await request.formData();
		const start = (d.get('startTime') ?? '').toString();
		const end = (d.get('endTime') ?? '').toString();
		const body = {
			date: (d.get('date') ?? '').toString(),
			type: (d.get('type') ?? 'Blackout').toString(),
			startTime: start || null,
			endTime: end || null,
			reason: (d.get('reason') ?? '').toString().trim() || null
		};
		const res = await apiServer(
			'/api/provider/availability/exceptions',
			{ method: 'POST', body: JSON.stringify(body) },
			locals.accessToken,
			fetch
		);
		if (!res.ok)
			return fail(400, { exceptionError: firstError(await res.json().catch(() => ({}))) });
		return { ok: true };
	},

	deleteException: async ({ request, locals, fetch }) => {
		if (!locals.accessToken) redirect(303, '/auth');
		const id = (await request.formData()).get('id')?.toString() ?? '';
		await apiServer(
			`/api/provider/availability/exceptions/${id}`,
			{ method: 'DELETE' },
			locals.accessToken,
			fetch
		);
		return { ok: true };
	}
};

import { env } from '$env/dynamic/private';

/**
 * Server-side call to the .NET API (BFF → API). Attaches the bearer server-side so the browser
 * never handles it. Uses the private API_BASE_URL (may differ from the public one the browser uses
 * for anonymous discovery reads).
 */
export function apiServer(
	path: string,
	init: RequestInit = {},
	accessToken?: string,
	fetchFn: typeof fetch = fetch
) {
	const headers = new Headers(init.headers);
	if (!headers.has('content-type')) headers.set('content-type', 'application/json');
	if (accessToken) headers.set('authorization', `Bearer ${accessToken}`);
	return fetchFn(`${env.API_BASE_URL}${path}`, { ...init, headers });
}

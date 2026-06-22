import { env } from '$env/dynamic/public';

export function api(path: string, init: RequestInit = {}, fetchFn: typeof fetch = fetch) {
	return fetchFn(`${env.PUBLIC_API_BASE_URL}${path}`, {
		...init,
		headers: { 'content-type': 'application/json', ...(init.headers ?? {}) }
	});
}

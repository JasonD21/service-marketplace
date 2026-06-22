import type { Handle } from '@sveltejs/kit';

export const handle: Handle = async ({ event, resolve }) => {
	// Chunk 3 fills this with magic-link/JWT session handling.
	event.locals.session = event.cookies.get('session') ?? null;
	return resolve(event);
};

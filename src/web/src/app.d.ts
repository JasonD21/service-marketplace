// See https://svelte.dev/docs/kit/types#app.d.ts
// for information about these interfaces
declare global {
	namespace App {
		// interface Error {}
		interface Locals {
			/** Identity decoded from the session's access token, or null when signed out. */
			user: import('$lib/server/session').SessionUser | null;
			/** The current access token to forward to the API server-side, or null. */
			accessToken: string | null;
		}
		// interface PageData {}
		// interface PageState {}
		// interface Platform {}
	}
}

export {};

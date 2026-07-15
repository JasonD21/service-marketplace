import { dev } from '$app/environment';
import type { Cookies } from '@sveltejs/kit';

/**
 * The BFF session (§7.4): the API's access + refresh tokens, sealed into a single HttpOnly,
 * Secure, SameSite=Lax, same-origin cookie. The browser never sees a readable token — that is the
 * whole point of the BFF. Encryption (AES-GCM via Web Crypto, native to the Cloudflare Workers
 * runtime and Node dev) keeps the refresh token opaque even to the cookie's owner.
 */
export type Session = {
	access: string;
	accessExp: number; // epoch seconds
	refresh: string;
	refreshExp: number; // epoch seconds
};

/** Identity decoded from the (self-issued, trusted) access token — no signature check needed here;
 *  the API validates the signature on every forwarded call. */
export type SessionUser = {
	id: string;
	email: string;
	roles: string[];
	providerId: string | null;
};

export const SESSION_COOKIE = 'session';

const encoder = new TextEncoder();
const decoder = new TextDecoder();

async function deriveKey(secret: string): Promise<CryptoKey> {
	// Any-length secret → a fixed 256-bit AES key.
	const material = await crypto.subtle.digest('SHA-256', encoder.encode(secret));
	return crypto.subtle.importKey('raw', material, { name: 'AES-GCM' }, false, [
		'encrypt',
		'decrypt'
	]);
}

export async function seal(session: Session, secret: string): Promise<string> {
	const key = await deriveKey(secret);
	const iv = crypto.getRandomValues(new Uint8Array(12));
	const plaintext = encoder.encode(JSON.stringify(session));
	const ciphertext = new Uint8Array(
		await crypto.subtle.encrypt({ name: 'AES-GCM', iv }, key, plaintext)
	);
	const packed = new Uint8Array(iv.length + ciphertext.length);
	packed.set(iv, 0);
	packed.set(ciphertext, iv.length);
	return base64UrlEncode(packed);
}

export async function unseal(token: string, secret: string): Promise<Session | null> {
	try {
		const key = await deriveKey(secret);
		const packed = base64UrlDecode(token);
		const iv = toArrayBuffer(packed.subarray(0, 12));
		const ciphertext = toArrayBuffer(packed.subarray(12));
		const plaintext = await crypto.subtle.decrypt({ name: 'AES-GCM', iv }, key, ciphertext);
		return JSON.parse(decoder.decode(plaintext)) as Session;
	} catch {
		return null; // tampered, wrong key, or malformed — treat as no session
	}
}

/** Decode identity from the access token's payload. Trusted because it came from our sealed cookie. */
export function decodeUser(accessToken: string): SessionUser | null {
	try {
		const payload = JSON.parse(
			new TextDecoder().decode(base64UrlDecode(accessToken.split('.')[1]))
		);
		const role = payload.role;
		const roles = Array.isArray(role) ? role : role ? [role] : [];
		return {
			id: payload.sub,
			email: payload.email,
			roles,
			providerId: payload.provider_id ?? null
		};
	} catch {
		return null;
	}
}

export async function setSessionCookie(cookies: Cookies, session: Session, secret: string) {
	const value = await seal(session, secret);
	cookies.set(SESSION_COOKIE, value, {
		path: '/',
		httpOnly: true,
		secure: !dev, // http://localhost in dev; always Secure in prod
		sameSite: 'lax',
		maxAge: Math.max(0, session.refreshExp - Math.floor(Date.now() / 1000))
	});
}

export function clearSessionCookie(cookies: Cookies) {
	cookies.delete(SESSION_COOKIE, { path: '/' });
}

// ── base64url over raw bytes (btoa/atob exist in both the Workers and Node runtimes) ──────────
function base64UrlEncode(bytes: Uint8Array): string {
	let binary = '';
	for (const b of bytes) binary += String.fromCharCode(b);
	return btoa(binary).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}

function base64UrlDecode(value: string): Uint8Array {
	const binary = atob(value.replace(/-/g, '+').replace(/_/g, '/'));
	const bytes = new Uint8Array(binary.length);
	for (let i = 0; i < binary.length; i++) bytes[i] = binary.charCodeAt(i);
	return bytes;
}

// Web Crypto wants a plain ArrayBuffer-backed BufferSource; a subarray's buffer is typed as the
// wider ArrayBufferLike, so copy the exact window into a fresh ArrayBuffer.
function toArrayBuffer(bytes: Uint8Array): ArrayBuffer {
	return bytes.buffer.slice(bytes.byteOffset, bytes.byteOffset + bytes.byteLength) as ArrayBuffer;
}

<script lang="ts">
	import '../app.css';
	import { resolve } from '$app/paths';

	let { data, children } = $props();
	const user = $derived(data.user);
	const isProvider = $derived(user?.roles.includes('provider') ?? false);
	const isAdmin = $derived(user?.roles.includes('admin') ?? false);
</script>

<div class="flex min-h-screen flex-col">
	<header
		class="sticky top-0 z-40 border-b border-line bg-surface/90 backdrop-blur supports-[backdrop-filter]:bg-surface/75"
	>
		<nav class="mx-auto flex h-16 max-w-6xl items-center justify-between gap-4 px-4">
			<a href={resolve('/')} class="flex items-center gap-2" aria-label="LessonDesk home">
				<span
					class="flex size-8 items-center justify-center rounded-lg bg-brand-600 text-white"
					aria-hidden="true"
				>
					<!-- graduation-cap (Lucide) -->
					<svg
						viewBox="0 0 24 24"
						fill="none"
						stroke="currentColor"
						stroke-width="2"
						class="size-5"
					>
						<path
							stroke-linecap="round"
							stroke-linejoin="round"
							d="M21.42 10.92a1 1 0 0 0 0-1.84l-8.58-3.91a2 2 0 0 0-1.66 0L2.6 9.08a1 1 0 0 0 0 1.83l8.58 3.91a2 2 0 0 0 1.66 0z"
						/>
						<path
							stroke-linecap="round"
							stroke-linejoin="round"
							d="M22 10v6M6 12.5V16a6 3 0 0 0 12 0v-3.5"
						/>
					</svg>
				</span>
				<span class="font-display text-lg font-semibold tracking-tight">LessonDesk</span>
			</a>

			<div class="flex items-center gap-1 text-sm sm:gap-2">
				<a
					href={resolve('/')}
					class="rounded-lg px-3 py-2 font-medium text-ink-muted transition-colors hover:bg-brand-50 hover:text-ink"
					>Browse</a
				>
				{#if user}
					<a
						href={resolve('/dashboard')}
						class="rounded-lg px-3 py-2 font-medium text-ink-muted transition-colors hover:bg-brand-50 hover:text-ink"
						>{isProvider ? 'Provider hub' : 'Become a provider'}</a
					>
					{#if isAdmin}
						<a
							href={resolve('/admin')}
							class="rounded-lg px-3 py-2 font-medium text-ink-muted transition-colors hover:bg-brand-50 hover:text-ink"
							>Admin</a
						>
					{/if}
					<a
						href={resolve('/account')}
						class="rounded-lg px-3 py-2 font-medium text-ink-muted transition-colors hover:bg-brand-50 hover:text-ink"
						>My bookings</a
					>
					<form method="POST" action="/logout" class="ml-1">
						<button
							type="submit"
							title={user.email}
							class="rounded-lg border border-line px-3 py-2 text-sm font-medium text-ink-muted transition-colors hover:border-brand-500 hover:text-ink"
						>
							Sign out
						</button>
					</form>
				{:else}
					<a
						href={resolve('/auth')}
						class="ml-1 rounded-lg bg-brand-600 px-4 py-2 font-semibold text-white shadow-sm transition-colors hover:bg-brand-700"
						>Sign in</a
					>
				{/if}
			</div>
		</nav>
	</header>

	<main class="mx-auto w-full max-w-6xl flex-1 px-4 py-8">
		{@render children()}
	</main>

	<footer class="mt-12 border-t border-line bg-surface">
		<div
			class="mx-auto flex max-w-6xl flex-col items-center justify-between gap-3 px-4 py-6 text-sm text-ink-muted sm:flex-row"
		>
			<p class="flex items-center gap-2">
				<svg
					viewBox="0 0 24 24"
					fill="none"
					stroke="currentColor"
					stroke-width="2"
					class="size-4 text-accent-600"
					aria-hidden="true"
				>
					<path
						stroke-linecap="round"
						stroke-linejoin="round"
						d="M20 13c0 5-3.5 7.5-7.66 8.95a1 1 0 0 1-.67-.01C7.5 20.5 4 18 4 13V6a1 1 0 0 1 1-1c2 0 4.5-1.2 6.24-2.72a1.17 1.17 0 0 1 1.52 0C14.51 3.81 17 5 19 5a1 1 0 0 1 1 1z"
					/>
				</svg>
				Payments held securely until your lesson is delivered
			</p>
			<p>Payouts via Paystack · South Africa · ZAR</p>
		</div>
	</footer>
</div>

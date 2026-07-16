<script lang="ts">
	import '../app.css';
	import { resolve } from '$app/paths';

	let { data, children } = $props();
	const user = $derived(data.user);
	const isProvider = $derived(user?.roles.includes('provider') ?? false);
	const isAdmin = $derived(user?.roles.includes('admin') ?? false);
</script>

<div class="min-h-screen flex flex-col">
	<header class="border-b border-line bg-surface">
		<nav class="mx-auto max-w-6xl px-4 h-14 flex items-center justify-between">
			<a href={resolve('/')} class="font-semibold">Service Marketplace</a>
			<div class="flex items-center gap-4 text-sm text-ink-muted">
				<a href={resolve('/')} class="hover:text-ink">Browse</a>
				{#if user}
					<a href={resolve('/dashboard')} class="hover:text-ink"
						>{isProvider ? 'Provider' : 'Become a provider'}</a
					>
				{/if}
				{#if isAdmin}
					<a href={resolve('/admin')} class="hover:text-ink">Admin</a>
				{/if}
				{#if user}
					<a href={resolve('/account')} class="hover:text-ink">Account</a>
					<span class="hidden text-ink-muted/70 sm:inline">·</span>
					<span class="hidden max-w-[16ch] truncate text-ink-muted/90 sm:inline" title={user.email}
						>{user.email}</span
					>
					<form method="POST" action="/logout">
						<button
							type="submit"
							class="rounded-md border border-line px-2.5 py-1 text-xs font-medium hover:border-brand-500 hover:text-ink"
						>
							Sign out
						</button>
					</form>
				{:else}
					<a
						href={resolve('/auth')}
						class="rounded-md bg-brand-600 px-3 py-1.5 font-medium text-white hover:bg-brand-700"
						>Sign in</a
					>
				{/if}
			</div>
		</nav>
	</header>
	<main class="mx-auto w-full max-w-6xl flex-1 px-4 py-8">
		{@render children()}
	</main>
</div>

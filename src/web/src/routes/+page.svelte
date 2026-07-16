<script lang="ts">
	import { resolve } from '$app/paths';

	let { data } = $props();
	const page = $derived(data.page);
	const hasPrev = $derived(page.offset > 0);
	const hasNext = $derived(page.offset + page.limit < page.total);

	// Same-route, query-only navigation for pagination. resolve() is typed to route literals and
	// can't carry a query string, so these hrefs are plain (the app has no base path).
	function pageUrl(offset: number) {
		const parts: string[] = [];
		if (data.q) parts.push(`q=${encodeURIComponent(data.q)}`);
		if (data.category) parts.push(`category=${encodeURIComponent(data.category)}`);
		if (offset) parts.push(`offset=${offset}`);
		return parts.length ? `/?${parts.join('&')}` : '/';
	}
	const money = (v: number | null, c: string) => (v == null ? '' : `${c === 'ZAR' ? 'R' : ''}${v}`);
</script>

<section class="mb-8">
	<h1 class="text-2xl font-semibold tracking-tight">Find a tutor</h1>
	<p class="mt-1 text-sm text-ink-muted">Browse providers, pick a slot, and book a lesson.</p>

	<form method="GET" class="mt-5 flex flex-wrap gap-2">
		<input
			name="q"
			value={data.q}
			placeholder="Search by name…"
			class="min-w-[14rem] flex-1 rounded-lg border border-line bg-surface px-3 py-2.5 text-sm outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-500/30"
		/>
		<input
			name="category"
			value={data.category}
			placeholder="Category (e.g. Music)"
			class="w-48 rounded-lg border border-line bg-surface px-3 py-2.5 text-sm outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-500/30"
		/>
		<button
			type="submit"
			class="rounded-lg bg-brand-600 px-4 py-2.5 text-sm font-semibold text-white transition hover:bg-brand-700"
			>Search</button
		>
		{#if data.q || data.category}
			<a
				href={resolve('/')}
				class="rounded-lg border border-line px-4 py-2.5 text-sm font-medium text-ink-muted hover:text-ink"
				>Clear</a
			>
		{/if}
	</form>
</section>

{#if page.items.length === 0}
	<p class="rounded-card border border-line bg-surface p-8 text-center text-sm text-ink-muted">
		No providers match yet. As tutors set up payouts and list services, they'll appear here.
	</p>
{:else}
	<div class="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
		{#each page.items as p (p.id)}
			<a
				href={resolve(`/providers/${p.id}`)}
				class="group flex flex-col rounded-card border border-line bg-surface p-5 shadow-sm transition hover:border-brand-500 hover:shadow"
			>
				<div class="flex items-start justify-between gap-2">
					<h2 class="font-semibold group-hover:text-brand-700">{p.displayName}</h2>
					{#if p.reviewCount > 0}
						<span class="shrink-0 text-xs text-ink-muted">★ {p.avgRating.toFixed(1)}</span>
					{/if}
				</div>
				<p class="mt-1 text-sm text-ink-muted">
					{p.category ?? 'Tutor'}{#if p.location}<span> · {p.location}</span>{/if}
				</p>
				<div class="mt-4 flex items-center justify-between text-sm">
					<span class="text-ink-muted"
						>{p.serviceCount} service{p.serviceCount === 1 ? '' : 's'}</span
					>
					{#if p.fromPrice != null}
						<span class="font-medium">from {money(p.fromPrice, p.currency)}</span>
					{/if}
				</div>
			</a>
		{/each}
	</div>

	{#if hasPrev || hasNext}
		<!-- eslint-disable svelte/no-navigation-without-resolve -->
		<div class="mt-8 flex items-center justify-between text-sm">
			{#if hasPrev}
				<a href={pageUrl(page.offset - page.limit)} class="text-brand-600 hover:text-brand-700"
					>← Previous</a
				>
			{:else}<span></span>{/if}
			<span class="text-ink-muted"
				>{page.offset + 1}–{Math.min(page.offset + page.limit, page.total)} of {page.total}</span
			>
			{#if hasNext}
				<a href={pageUrl(page.offset + page.limit)} class="text-brand-600 hover:text-brand-700"
					>Next →</a
				>
			{:else}<span></span>{/if}
		</div>
		<!-- eslint-enable svelte/no-navigation-without-resolve -->
	{/if}
{/if}

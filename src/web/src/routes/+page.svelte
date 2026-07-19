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
	const initials = (name: string) =>
		name
			.split(/\s+/)
			.slice(0, 2)
			.map((w) => w[0]?.toUpperCase() ?? '')
			.join('');

	const categories = ['Mathematics', 'Music', 'Languages', 'Science', 'Coding'];
</script>

<!-- Hero — the search bar is the CTA (Marketplace/Directory pattern) -->
<section class="mx-auto max-w-3xl pt-6 pb-10 text-center sm:pt-12">
	<h1 class="font-display text-3xl font-semibold tracking-tight sm:text-4xl">
		Learn from trusted local tutors
	</h1>
	<p class="mx-auto mt-3 max-w-xl text-ink-muted">
		Book lessons with verified providers. Your payment is held securely and only released once your
		lesson is delivered.
	</p>

	<form
		method="GET"
		class="mx-auto mt-7 flex max-w-2xl items-center gap-2 rounded-2xl border border-line bg-surface p-2 shadow-sm focus-within:border-brand-500 focus-within:ring-2 focus-within:ring-brand-500/25"
	>
		<svg
			viewBox="0 0 24 24"
			fill="none"
			stroke="currentColor"
			stroke-width="2"
			class="ml-2 size-5 shrink-0 text-ink-muted"
			aria-hidden="true"
		>
			<circle cx="11" cy="11" r="8" /><path stroke-linecap="round" d="m21 21-4.3-4.3" />
		</svg>
		<label for="q" class="sr-only">Search tutors</label>
		<input
			id="q"
			name="q"
			value={data.q}
			placeholder="Search tutors — maths, guitar, coding…"
			class="min-w-0 flex-1 bg-transparent px-1 py-2.5 text-sm outline-none placeholder:text-ink-muted/60"
		/>
		{#if data.category}<input type="hidden" name="category" value={data.category} />{/if}
		<button
			type="submit"
			class="rounded-xl bg-brand-600 px-5 py-2.5 text-sm font-semibold text-white transition-colors hover:bg-brand-700"
			>Search</button
		>
	</form>

	<!-- Popular categories -->
	<div
		class="mt-5 flex flex-wrap items-center justify-center gap-2"
		aria-label="Popular categories"
	>
		<!-- eslint-disable svelte/no-navigation-without-resolve -->
		{#each categories as c (c)}
			<a
				href={data.category === c ? '/' : `/?category=${encodeURIComponent(c)}`}
				class="rounded-full border px-3.5 py-1.5 text-sm font-medium transition-colors {data.category ===
				c
					? 'border-brand-600 bg-brand-600 text-white'
					: 'border-line bg-surface text-ink-muted hover:border-brand-500 hover:text-ink'}">{c}</a
			>
		{/each}
		<!-- eslint-enable svelte/no-navigation-without-resolve -->
		{#if data.q || (data.category && !categories.includes(data.category))}
			<a href={resolve('/')} class="px-2 text-sm font-medium text-brand-600 hover:text-brand-700"
				>Clear</a
			>
		{/if}
	</div>
</section>

{#if page.items.length === 0}
	<div
		class="mx-auto max-w-lg rounded-card border border-line bg-surface p-10 text-center shadow-sm"
	>
		<svg
			viewBox="0 0 24 24"
			fill="none"
			stroke="currentColor"
			stroke-width="1.5"
			class="mx-auto size-10 text-ink-muted/50"
			aria-hidden="true"
		>
			<circle cx="11" cy="11" r="8" /><path stroke-linecap="round" d="m21 21-4.3-4.3" />
		</svg>
		<p class="mt-3 font-medium">No tutors match that search</p>
		<p class="mt-1 text-sm text-ink-muted">
			Try a different subject, or clear the filters to browse everyone.
		</p>
	</div>
{:else}
	<div class="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
		{#each page.items as p (p.id)}
			<a
				href={resolve(`/providers/${p.id}`)}
				class="group flex flex-col rounded-card border border-line bg-surface p-5 shadow-sm transition-all duration-200 hover:-translate-y-0.5 hover:border-brand-500 hover:shadow-md"
			>
				<div class="flex items-center gap-3">
					<span
						class="flex size-11 shrink-0 items-center justify-center rounded-full bg-brand-100 font-display text-sm font-semibold text-brand-700"
						aria-hidden="true">{initials(p.displayName)}</span
					>
					<div class="min-w-0">
						<h2 class="truncate font-display font-semibold group-hover:text-brand-700">
							{p.displayName}
						</h2>
						<p class="truncate text-sm text-ink-muted">
							{p.category ?? 'Tutor'}{#if p.location}<span> · {p.location}</span>{/if}
						</p>
					</div>
				</div>
				<div class="mt-4 flex items-center justify-between border-t border-line pt-3 text-sm">
					<span class="flex items-center gap-1 text-ink-muted">
						{#if p.reviewCount > 0}
							<svg
								viewBox="0 0 24 24"
								fill="currentColor"
								class="size-4 text-amber-500"
								aria-hidden="true"
							>
								<path
									d="M12 17.3 6.2 20.5l1.1-6.4L2.6 9.6l6.5-.9L12 2.8l2.9 5.9 6.5.9-4.7 4.5 1.1 6.4z"
								/>
							</svg>
							{p.avgRating.toFixed(1)} ({p.reviewCount})
						{:else}
							{p.serviceCount} service{p.serviceCount === 1 ? '' : 's'}
						{/if}
					</span>
					{#if p.fromPrice != null}
						<span class="font-semibold">from {money(p.fromPrice, p.currency)}</span>
					{/if}
				</div>
			</a>
		{/each}
	</div>

	{#if hasPrev || hasNext}
		<!-- eslint-disable svelte/no-navigation-without-resolve -->
		<div class="mt-8 flex items-center justify-between text-sm">
			{#if hasPrev}
				<a
					href={pageUrl(page.offset - page.limit)}
					class="rounded-lg px-3 py-2 font-medium text-brand-600 hover:bg-brand-50">← Previous</a
				>
			{:else}<span></span>{/if}
			<span class="text-ink-muted"
				>{page.offset + 1}–{Math.min(page.offset + page.limit, page.total)} of {page.total}</span
			>
			{#if hasNext}
				<a
					href={pageUrl(page.offset + page.limit)}
					class="rounded-lg px-3 py-2 font-medium text-brand-600 hover:bg-brand-50">Next →</a
				>
			{:else}<span></span>{/if}
		</div>
		<!-- eslint-enable svelte/no-navigation-without-resolve -->
	{/if}
{/if}

<!-- Trust strip (Trust & Authority: make the safety story visible) -->
<section class="mt-14 grid gap-4 sm:grid-cols-3">
	{#each [{ title: 'Escrow-protected payments', body: 'We hold your payment and only release it to the tutor after your lesson is delivered.', icon: 'shield' }, { title: 'Verified payout accounts', body: 'Every provider has a verified South African bank account before they can list.', icon: 'bank' }, { title: 'Fair cancellation', body: 'Cancel 24 hours or more before your lesson for a full refund.', icon: 'clock' }] as item (item.title)}
		<div class="rounded-card border border-line bg-surface p-5">
			<span
				class="flex size-9 items-center justify-center rounded-lg bg-brand-50 text-brand-600"
				aria-hidden="true"
			>
				{#if item.icon === 'shield'}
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
							d="M20 13c0 5-3.5 7.5-7.66 8.95a1 1 0 0 1-.67-.01C7.5 20.5 4 18 4 13V6a1 1 0 0 1 1-1c2 0 4.5-1.2 6.24-2.72a1.17 1.17 0 0 1 1.52 0C14.51 3.81 17 5 19 5a1 1 0 0 1 1 1z"
						/>
					</svg>
				{:else if item.icon === 'bank'}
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
							d="M3 21h18M4 18h16M6 18v-7M10 18v-7M14 18v-7M18 18v-7M12 3l8 5H4z"
						/>
					</svg>
				{:else}
					<svg
						viewBox="0 0 24 24"
						fill="none"
						stroke="currentColor"
						stroke-width="2"
						class="size-5"
					>
						<circle cx="12" cy="12" r="10" /><path
							stroke-linecap="round"
							stroke-linejoin="round"
							d="M12 6v6l4 2"
						/>
					</svg>
				{/if}
			</span>
			<h3 class="mt-3 font-display text-sm font-semibold">{item.title}</h3>
			<p class="mt-1 text-sm text-ink-muted">{item.body}</p>
		</div>
	{/each}
</section>

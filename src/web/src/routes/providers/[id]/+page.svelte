<script lang="ts">
	import { resolve } from '$app/paths';

	type Service = {
		id: string;
		title: string;
		description: string | null;
		durationMinutes: number;
		price: number;
		currency: string;
		bookingMode: string;
	};

	let { data } = $props();
	const provider = $derived(data.provider);
	const services = $derived(data.services as Service[]);
	const selected = $derived(services.find((s) => s.id === data.serviceId) ?? null);

	const money = (v: number, c: string) => `${c === 'ZAR' ? 'R' : ''}${v}`;

	// Group generated UTC slots by the visitor's local date for the calendar.
	const days = $derived.by(() => {
		const groups: { date: string; times: { iso: string; label: string }[] }[] = [];
		const indexByKey: Record<string, number> = {};
		for (const s of data.slots) {
			const d = new Date(s.startUtc);
			const key = d.toDateString();
			if (!(key in indexByKey)) {
				indexByKey[key] = groups.length;
				groups.push({
					date: d.toLocaleDateString(undefined, {
						weekday: 'short',
						month: 'short',
						day: 'numeric'
					}),
					times: []
				});
			}
			groups[indexByKey[key]].times.push({
				iso: s.startUtc,
				label: d.toLocaleTimeString(undefined, { hour: '2-digit', minute: '2-digit' })
			});
		}
		return groups;
	});
</script>

<a href={resolve('/')} class="text-sm text-brand-600 hover:text-brand-700">← Back to browse</a>

<header class="mt-4">
	<div class="flex items-start justify-between gap-3">
		<h1 class="text-2xl font-semibold tracking-tight">{provider.displayName}</h1>
		{#if provider.reviewCount > 0}
			<span class="shrink-0 text-sm text-ink-muted"
				>★ {provider.avgRating.toFixed(1)} ({provider.reviewCount})</span
			>
		{/if}
	</div>
	<p class="mt-1 text-sm text-ink-muted">
		{provider.category ?? 'Tutor'}{#if provider.location}<span> · {provider.location}</span>{/if}
	</p>
	{#if provider.bio}
		<p class="mt-3 max-w-2xl text-sm">{provider.bio}</p>
	{/if}
</header>

<div class="mt-8 grid gap-8 lg:grid-cols-[1fr_1.2fr]">
	<!-- Services -->
	<section>
		<h2 class="text-lg font-semibold">Services</h2>
		{#if services.length === 0}
			<p class="mt-3 text-sm text-ink-muted">This provider hasn't listed any services yet.</p>
		{:else}
			<div class="mt-3 space-y-2">
				{#each services as s (s.id)}
					<a
						href={resolve(`/providers/${provider.id}?serviceId=${s.id}`)}
						class="block rounded-lg border p-4 transition {s.id === data.serviceId
							? 'border-brand-500 bg-brand-500/[0.04]'
							: 'border-line bg-surface hover:border-brand-500'}"
					>
						<div class="flex items-center justify-between">
							<span class="font-medium">{s.title}</span>
							<span class="text-sm font-medium">{money(s.price, s.currency)}</span>
						</div>
						<p class="mt-0.5 text-xs text-ink-muted">
							{s.durationMinutes} min · {s.bookingMode === 'Instant'
								? 'Instant booking'
								: 'Request to book'}
						</p>
						{#if s.description}
							<p class="mt-2 text-sm text-ink-muted">{s.description}</p>
						{/if}
					</a>
				{/each}
			</div>
		{/if}
	</section>

	<!-- Availability -->
	<section>
		<h2 class="text-lg font-semibold">
			Availability{#if selected}<span class="text-ink-muted"> · {selected.title}</span>{/if}
		</h2>
		<p class="mt-1 text-xs text-ink-muted">Times shown in your local timezone · next 2 weeks</p>

		{#if !selected}
			<p class="mt-3 text-sm text-ink-muted">Select a service to see open slots.</p>
		{:else if days.length === 0}
			<p class="mt-3 rounded-lg border border-line bg-surface p-4 text-sm text-ink-muted">
				No open slots in the next two weeks.
			</p>
		{:else}
			<div class="mt-3 space-y-4">
				{#each days as day (day.date)}
					<div>
						<h3 class="text-sm font-medium">{day.date}</h3>
						<div class="mt-2 flex flex-wrap gap-2">
							{#each day.times as t (t.iso)}
								<span
									class="rounded-md border border-line bg-surface px-2.5 py-1 text-sm text-ink-muted"
									title="Booking arrives in the next step">{t.label}</span
								>
							{/each}
						</div>
					</div>
				{/each}
			</div>
			<p class="mt-4 text-xs text-ink-muted">Booking &amp; payment arrive in the next chunk.</p>
		{/if}
	</section>
</div>

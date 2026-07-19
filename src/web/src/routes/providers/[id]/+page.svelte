<script lang="ts">
	import { enhance } from '$app/forms';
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

	let { data, form } = $props();
	const provider = $derived(data.provider);
	const services = $derived(data.services as Service[]);
	const selected = $derived(services.find((s) => s.id === data.serviceId) ?? null);
	const signedIn = $derived(!!data.user);

	let selectedSlot = $state<string | null>(null);
	let booking = $state(false);

	const money = (v: number, c: string) => `${c === 'ZAR' ? 'R' : ''}${v}`;
	const initials = (name: string) =>
		name
			.split(/\s+/)
			.slice(0, 2)
			.map((w) => w[0]?.toUpperCase() ?? '')
			.join('');
	const slotLabel = (iso: string) =>
		new Date(iso).toLocaleString(undefined, {
			weekday: 'short',
			month: 'short',
			day: 'numeric',
			hour: '2-digit',
			minute: '2-digit'
		});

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

<a
	href={resolve('/')}
	class="inline-flex items-center gap-1 text-sm font-medium text-brand-600 hover:text-brand-700"
>
	<svg
		viewBox="0 0 24 24"
		fill="none"
		stroke="currentColor"
		stroke-width="2"
		class="size-4"
		aria-hidden="true"
	>
		<path stroke-linecap="round" stroke-linejoin="round" d="m15 18-6-6 6-6" />
	</svg>
	Back to browse
</a>

<header class="mt-5 flex items-start gap-4">
	<span
		class="flex size-14 shrink-0 items-center justify-center rounded-2xl bg-brand-100 font-display text-lg font-semibold text-brand-700"
		aria-hidden="true">{initials(provider.displayName)}</span
	>
	<div class="min-w-0">
		<div class="flex flex-wrap items-center gap-x-3 gap-y-1">
			<h1 class="font-display text-2xl font-semibold tracking-tight">{provider.displayName}</h1>
			{#if provider.reviewCount > 0}
				<span class="flex items-center gap-1 text-sm text-ink-muted">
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
					{provider.avgRating.toFixed(1)} ({provider.reviewCount})
				</span>
			{/if}
		</div>
		<p class="mt-0.5 text-sm text-ink-muted">
			{provider.category ?? 'Tutor'}{#if provider.location}<span> · {provider.location}</span>{/if}
		</p>
		{#if provider.bio}
			<p class="mt-2 max-w-2xl text-sm">{provider.bio}</p>
		{/if}
	</div>
</header>

<div class="mt-8 grid items-start gap-8 lg:grid-cols-[1fr_1.2fr]">
	<!-- Services -->
	<section>
		<h2 class="font-display text-lg font-semibold">Services</h2>
		{#if services.length === 0}
			<p class="mt-3 text-sm text-ink-muted">This provider hasn't listed any services yet.</p>
		{:else}
			<div class="mt-3 space-y-2">
				{#each services as s (s.id)}
					<a
						href={resolve(`/providers/${provider.id}?serviceId=${s.id}`)}
						class="block rounded-card border p-4 transition-colors duration-200 {s.id ===
						data.serviceId
							? 'border-brand-500 bg-brand-50'
							: 'border-line bg-surface hover:border-brand-500'}"
					>
						<div class="flex items-center justify-between gap-2">
							<span class="font-medium">{s.title}</span>
							<span class="shrink-0 text-sm font-semibold">{money(s.price, s.currency)}</span>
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

	<!-- Availability + booking (sticky on desktop so the CTA stays in view) -->
	<section class="lg:sticky lg:top-24">
		<h2 class="font-display text-lg font-semibold">
			Availability{#if selected}<span class="font-sans font-normal text-ink-muted">
					· {selected.title}</span
				>{/if}
		</h2>
		<p class="mt-1 text-xs text-ink-muted">Times shown in your local timezone · next 2 weeks</p>

		{#if form?.booked}
			<div
				class="mt-4 rounded-card border border-line bg-surface p-5 shadow-sm"
				role="status"
				aria-live="polite"
			>
				{#if form.booked.status === 'Confirmed'}
					<h3 class="flex items-center gap-2 font-display font-semibold text-accent-600">
						<svg
							viewBox="0 0 24 24"
							fill="none"
							stroke="currentColor"
							stroke-width="2"
							class="size-5"
							aria-hidden="true"
						>
							<circle cx="12" cy="12" r="10" /><path
								stroke-linecap="round"
								stroke-linejoin="round"
								d="m9 12 2 2 4-4"
							/>
						</svg>
						Booking confirmed
					</h3>
					<p class="mt-1 text-sm text-ink-muted">
						You're booked for {slotLabel(form.booked.startUtc)}.
					</p>
				{:else}
					<h3 class="font-display font-semibold text-brand-700">Request sent</h3>
					<p class="mt-1 text-sm text-ink-muted">
						{provider.displayName} has been asked to approve {slotLabel(form.booked.startUtc)}.
						You'll see the outcome under My bookings.
					</p>
				{/if}
				<a
					href={resolve('/account')}
					class="mt-3 inline-block text-sm font-medium text-brand-600 hover:text-brand-700"
					>View my bookings</a
				>
			</div>
		{:else if !selected}
			<p class="mt-3 text-sm text-ink-muted">Select a service to see open slots.</p>
		{:else if days.length === 0}
			<p class="mt-3 rounded-card border border-line bg-surface p-4 text-sm text-ink-muted">
				No open slots in the next two weeks.
			</p>
		{:else}
			{#if form?.bookError}
				<p class="mt-3 rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700" role="alert">
					{form.bookError}
				</p>
			{/if}

			<div class="mt-3 space-y-4">
				{#each days as day (day.date)}
					<div>
						<h3 class="text-sm font-semibold">{day.date}</h3>
						<div class="mt-2 flex flex-wrap gap-2">
							{#each day.times as t (t.iso)}
								{#if signedIn}
									<button
										type="button"
										aria-pressed={selectedSlot === t.iso}
										onclick={() => (selectedSlot = selectedSlot === t.iso ? null : t.iso)}
										class="min-h-11 rounded-lg border px-3.5 text-sm font-medium transition-colors duration-200 {selectedSlot ===
										t.iso
											? 'border-brand-600 bg-brand-600 text-white'
											: 'border-line bg-surface hover:border-brand-500'}">{t.label}</button
									>
								{:else}
									<a
										href={resolve('/auth')}
										title="Sign in to book"
										class="flex min-h-11 items-center rounded-lg border border-line bg-surface px-3.5 text-sm font-medium text-ink-muted transition-colors hover:border-brand-500"
										>{t.label}</a
									>
								{/if}
							{/each}
						</div>
					</div>
				{/each}
			</div>

			{#if !signedIn}
				<p class="mt-4 text-sm text-ink-muted">
					<a href={resolve('/auth')} class="font-medium text-brand-600 hover:text-brand-700"
						>Sign in</a
					> to book a slot.
				</p>
			{:else if selectedSlot && selected}
				<form
					method="POST"
					action="?/book"
					class="mt-5 rounded-card border border-brand-500/40 bg-surface p-5 shadow-sm"
					use:enhance={() => {
						booking = true;
						return async ({ update }) => {
							await update();
							booking = false;
							selectedSlot = null;
						};
					}}
				>
					<input type="hidden" name="serviceId" value={selected.id} />
					<input type="hidden" name="startUtc" value={selectedSlot} />
					<p class="text-sm">
						<span class="font-semibold">{selected.title}</span> · {slotLabel(selectedSlot)} ·
						<span class="font-semibold">{money(selected.price, selected.currency)}</span>
					</p>
					<label class="mt-3 block text-sm font-medium"
						>Note to {provider.displayName} (optional)<textarea
							name="customerNote"
							rows="2"
							maxlength="500"
							placeholder="Anything they should know?"
							class="mt-1 w-full rounded-lg border border-line bg-canvas px-3 py-2 text-sm outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-500/25"
						></textarea></label
					>
					<button
						type="submit"
						disabled={booking}
						class="mt-3 w-full rounded-lg bg-accent-500 px-4 py-2.5 text-sm font-semibold text-white transition-colors duration-200 hover:bg-accent-600 disabled:opacity-60 sm:w-auto"
					>
						{booking
							? 'Booking…'
							: selected.bookingMode === 'Instant'
								? 'Book this slot'
								: 'Request this slot'}
					</button>
					<p class="mt-2 text-xs text-ink-muted">
						Held in escrow — released to the tutor only after your lesson.
					</p>
				</form>
			{/if}
		{/if}
	</section>
</div>

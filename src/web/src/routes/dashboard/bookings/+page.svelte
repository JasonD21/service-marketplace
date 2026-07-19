<script lang="ts">
	import { enhance } from '$app/forms';
	import DashboardNav from '$lib/components/DashboardNav.svelte';

	type Booking = {
		id: string;
		serviceTitle: string;
		startUtc: string;
		endUtc: string;
		status: string;
		price: number;
		currency: string;
		customerNote: string | null;
		cancellationReason: string | null;
	};

	let { data, form } = $props();
	// The shared transition helper erases per-action payload typing — narrow it here.
	const actionError = $derived((form as { error?: string } | null)?.error);
	const bookings = $derived(data.bookings as Booking[]);
	const pending = $derived(bookings.filter((b) => b.status === 'PendingApproval'));
	const upcoming = $derived(
		bookings.filter((b) => b.status === 'Confirmed' && new Date(b.endUtc).getTime() > Date.now())
	);
	const rest = $derived(bookings.filter((b) => !pending.includes(b) && !upcoming.includes(b)));

	const money = (v: number, c: string) => `${c === 'ZAR' ? 'R' : ''}${v}`;
	const when = (iso: string) =>
		new Date(iso).toLocaleString(undefined, {
			weekday: 'short',
			month: 'short',
			day: 'numeric',
			hour: '2-digit',
			minute: '2-digit'
		});
	const btn = 'rounded-md border px-2.5 py-1 text-xs font-medium';
</script>

<DashboardNav active="bookings" />

<h1 class="text-2xl font-semibold tracking-tight">Bookings</h1>

{#if actionError}
	<p class="mt-4 rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700" role="alert">{actionError}</p>
{/if}

{#snippet card(b: Booking, actions: 'pending' | 'upcoming' | 'none')}
	<div class="rounded-card border border-line bg-surface p-4 shadow-sm">
		<div class="flex items-start justify-between gap-3">
			<div>
				<p class="font-medium">{b.serviceTitle}</p>
				<p class="text-sm text-ink-muted">{when(b.startUtc)} · {money(b.price, b.currency)}</p>
				{#if b.customerNote}
					<p class="mt-1 text-xs text-ink-muted">Customer note: {b.customerNote}</p>
				{/if}
				{#if b.cancellationReason}
					<p class="mt-1 text-xs text-ink-muted">Reason: {b.cancellationReason}</p>
				{/if}
			</div>
			<span class="shrink-0 rounded-full bg-line px-2.5 py-1 text-xs font-medium text-ink-muted"
				>{b.status === 'PendingApproval' ? 'Pending' : b.status}</span
			>
		</div>
		{#if actions === 'pending'}
			<div class="mt-3 flex gap-2">
				<form method="POST" action="?/approve" use:enhance>
					<input type="hidden" name="id" value={b.id} />
					<button type="submit" class="{btn} border-green-300 text-green-700 hover:bg-green-50"
						>Approve</button
					>
				</form>
				<form method="POST" action="?/decline" use:enhance>
					<input type="hidden" name="id" value={b.id} />
					<button type="submit" class="{btn} border-red-300 text-red-600 hover:bg-red-50"
						>Decline</button
					>
				</form>
			</div>
		{:else if actions === 'upcoming'}
			<div class="mt-3 flex gap-2">
				<form method="POST" action="?/complete" use:enhance>
					<input type="hidden" name="id" value={b.id} />
					<button type="submit" class="{btn} border-brand-500 text-brand-700 hover:bg-brand-500/10"
						>Mark delivered</button
					>
				</form>
				<form method="POST" action="?/cancel" use:enhance>
					<input type="hidden" name="id" value={b.id} />
					<button type="submit" class="{btn} border-red-300 text-red-600 hover:bg-red-50"
						>Cancel</button
					>
				</form>
			</div>
		{/if}
	</div>
{/snippet}

<section class="mt-6">
	<h2 class="text-lg font-semibold">
		Pending requests {#if pending.length}<span class="text-sm text-ink-muted"
				>({pending.length})</span
			>{/if}
	</h2>
	<div class="mt-3 space-y-2">
		{#each pending as b (b.id)}{@render card(b, 'pending')}{/each}
		{#if pending.length === 0}<p class="text-sm text-ink-muted">Nothing awaiting approval.</p>{/if}
	</div>
</section>

<section class="mt-8">
	<h2 class="text-lg font-semibold">Upcoming</h2>
	<div class="mt-3 space-y-2">
		{#each upcoming as b (b.id)}{@render card(b, 'upcoming')}{/each}
		{#if upcoming.length === 0}<p class="text-sm text-ink-muted">No upcoming bookings.</p>{/if}
	</div>
</section>

<section class="mt-8">
	<h2 class="text-lg font-semibold">History</h2>
	<div class="mt-3 space-y-2">
		{#each rest as b (b.id)}{@render card(b, 'none')}{/each}
		{#if rest.length === 0}<p class="text-sm text-ink-muted">Nothing here yet.</p>{/if}
	</div>
</section>

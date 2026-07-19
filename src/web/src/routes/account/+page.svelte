<script lang="ts">
	import { enhance } from '$app/forms';

	type Booking = {
		id: string;
		serviceTitle: string;
		providerName: string;
		startUtc: string;
		endUtc: string;
		status: string;
		price: number;
		currency: string;
		customerNote: string | null;
		cancellationReason: string | null;
	};

	let { data, form } = $props();
	const bookings = $derived(data.bookings as Booking[]);

	const money = (v: number, c: string) => `${c === 'ZAR' ? 'R' : ''}${v}`;
	const when = (iso: string) =>
		new Date(iso).toLocaleString(undefined, {
			weekday: 'short',
			month: 'short',
			day: 'numeric',
			hour: '2-digit',
			minute: '2-digit'
		});
	const cancellable = (b: Booking) =>
		(b.status === 'Confirmed' || b.status === 'PendingApproval') &&
		new Date(b.startUtc).getTime() > Date.now();

	const badge: Record<string, string> = {
		Confirmed: 'bg-green-50 text-green-700',
		PendingApproval: 'bg-amber-50 text-amber-700',
		Completed: 'bg-brand-500/10 text-brand-700',
		Cancelled: 'bg-line text-ink-muted',
		Declined: 'bg-red-50 text-red-700',
		Expired: 'bg-line text-ink-muted'
	};
	const label: Record<string, string> = {
		PendingApproval: 'Awaiting approval'
	};
</script>

<div class="mx-auto max-w-2xl">
	<h1 class="text-2xl font-semibold tracking-tight">My bookings</h1>
	<p class="mt-1 text-sm text-ink-muted">Signed in as {data.email}</p>

	{#if form?.cancelled}
		<p class="mt-4 rounded-lg bg-green-50 px-3 py-2 text-sm text-green-700" role="status">
			Booking cancelled.
			{#if form.refundEligible}A refund would apply once payments go live.{/if}
		</p>
	{/if}
	{#if form?.cancelError}
		<p class="mt-4 rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700" role="alert">
			{form.cancelError}
		</p>
	{/if}

	{#if bookings.length === 0}
		<div class="mt-6 rounded-card border border-line bg-surface p-10 text-center shadow-sm">
			<svg
				viewBox="0 0 24 24"
				fill="none"
				stroke="currentColor"
				stroke-width="1.5"
				class="mx-auto size-10 text-ink-muted/50"
				aria-hidden="true"
			>
				<rect x="3" y="4" width="18" height="18" rx="2" /><path
					stroke-linecap="round"
					d="M16 2v4M8 2v4M3 10h18"
				/>
			</svg>
			<p class="mt-3 font-medium">No bookings yet</p>
			<p class="mt-1 text-sm text-ink-muted">Browse providers and pick a slot to get started.</p>
		</div>
	{:else}
		<div class="mt-6 space-y-3">
			{#each bookings as b (b.id)}
				<div class="rounded-card border border-line bg-surface p-4 shadow-sm">
					<div class="flex items-start justify-between gap-3">
						<div>
							<p class="font-medium">{b.serviceTitle}</p>
							<p class="text-sm text-ink-muted">
								with {b.providerName} · {when(b.startUtc)} · {money(b.price, b.currency)}
							</p>
							{#if b.customerNote}
								<p class="mt-1 text-xs text-ink-muted">Note: {b.customerNote}</p>
							{/if}
							{#if b.cancellationReason}
								<p class="mt-1 text-xs text-ink-muted">Reason: {b.cancellationReason}</p>
							{/if}
						</div>
						<span
							class="shrink-0 rounded-full px-2.5 py-1 text-xs font-medium {badge[b.status] ??
								'bg-line text-ink-muted'}">{label[b.status] ?? b.status}</span
						>
					</div>
					{#if cancellable(b)}
						<form method="POST" action="?/cancel" class="mt-3" use:enhance>
							<input type="hidden" name="id" value={b.id} />
							<button
								type="submit"
								class="rounded-md border border-line px-2.5 py-1 text-xs font-medium text-red-600 hover:border-red-300"
								>Cancel booking</button
							>
						</form>
					{/if}
				</div>
			{/each}
		</div>
	{/if}
</div>

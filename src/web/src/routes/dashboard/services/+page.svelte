<script lang="ts">
	import { enhance } from '$app/forms';
	import { resolve } from '$app/paths';

	type Service = {
		id: string;
		title: string;
		description: string | null;
		category: string | null;
		durationMinutes: number;
		price: number;
		currency: string;
		bookingMode: string;
		isActive: boolean;
	};

	let { data, form } = $props();
	const services = $derived(data.services as Service[]);

	let editingId = $state<string | null>(null);
	let adding = $state(false);
	const field =
		'mt-1 w-full rounded-lg border border-line bg-canvas px-3 py-2 text-sm outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-500/30';
</script>

<nav class="mb-6 flex gap-4 border-b border-line text-sm">
	<a href={resolve('/dashboard')} class="pb-2 text-ink-muted hover:text-ink">Overview</a>
	<a href={resolve('/dashboard/services')} class="border-b-2 border-brand-600 pb-2 font-medium"
		>Services</a
	>
	<a href={resolve('/dashboard/availability')} class="pb-2 text-ink-muted hover:text-ink"
		>Availability</a
	>
</nav>

<div class="flex items-center justify-between">
	<h1 class="text-2xl font-semibold tracking-tight">Services</h1>
	<button
		type="button"
		onclick={() => {
			adding = !adding;
			editingId = null;
		}}
		class="rounded-lg bg-brand-600 px-3 py-2 text-sm font-semibold text-white hover:bg-brand-700"
		>{adding ? 'Close' : 'Add a service'}</button
	>
</div>

{#if form?.error}
	<p class="mt-4 rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700" role="alert">{form.error}</p>
{/if}

{#snippet serviceForm(s: Partial<Service> | null)}
	<form
		method="POST"
		action="?/save"
		class="space-y-3"
		use:enhance={() =>
			async ({ update }) => {
				await update();
				adding = false;
				editingId = null;
			}}
	>
		{#if s?.id}<input type="hidden" name="id" value={s.id} />{/if}
		<label class="block text-sm font-medium"
			>Title<input name="title" required value={s?.title ?? ''} class={field} /></label
		>
		<label class="block text-sm font-medium"
			>Description<textarea name="description" rows="2" class={field}
				>{s?.description ?? ''}</textarea
			></label
		>
		<div class="grid grid-cols-3 gap-3">
			<label class="block text-sm font-medium"
				>Category<input name="category" value={s?.category ?? ''} class={field} /></label
			>
			<label class="block text-sm font-medium"
				>Duration (min)<input
					name="durationMinutes"
					type="number"
					min="5"
					max="1440"
					required
					value={s?.durationMinutes ?? 60}
					class={field}
				/></label
			>
			<label class="block text-sm font-medium"
				>Price (R)<input
					name="price"
					type="number"
					min="1"
					step="0.01"
					required
					value={s?.price ?? ''}
					class={field}
				/></label
			>
		</div>
		<div class="flex items-center gap-4">
			<label class="block flex-1 text-sm font-medium"
				>Booking mode<select name="bookingMode" value={s?.bookingMode ?? 'Instant'} class={field}>
					<option value="Instant">Instant</option>
					<option value="Request">Request to book</option>
				</select></label
			>
			<label class="mt-6 flex items-center gap-2 text-sm">
				<input type="checkbox" name="isActive" checked={s ? s.isActive : true} /> Active
			</label>
		</div>
		<button
			type="submit"
			class="rounded-lg bg-brand-600 px-4 py-2 text-sm font-semibold text-white hover:bg-brand-700"
			>Save</button
		>
	</form>
{/snippet}

{#if adding}
	<section class="mt-4 rounded-card border border-line bg-surface p-5 shadow-sm">
		{@render serviceForm(null)}
	</section>
{/if}

<div class="mt-6 space-y-2">
	{#if services.length === 0}
		<p class="rounded-card border border-line bg-surface p-6 text-center text-sm text-ink-muted">
			No services yet. Add your first one above.
		</p>
	{/if}
	{#each services as s (s.id)}
		<div class="rounded-card border border-line bg-surface p-4 shadow-sm">
			{#if editingId === s.id}
				{@render serviceForm(s)}
			{:else}
				<div class="flex items-center justify-between gap-3">
					<div>
						<p class="font-medium">
							{s.title}
							{#if !s.isActive}<span
									class="ml-2 rounded bg-line px-1.5 py-0.5 text-xs text-ink-muted">Inactive</span
								>{/if}
						</p>
						<p class="text-xs text-ink-muted">
							{s.durationMinutes} min · R{s.price} · {s.bookingMode}
						</p>
					</div>
					<div class="flex items-center gap-2 text-sm">
						<button
							type="button"
							onclick={() => {
								editingId = s.id;
								adding = false;
							}}
							class="rounded-md border border-line px-2.5 py-1 hover:border-brand-500">Edit</button
						>
						{#if s.isActive}
							<form method="POST" action="?/deactivate" use:enhance>
								<input type="hidden" name="id" value={s.id} />
								<button
									type="submit"
									class="rounded-md border border-line px-2.5 py-1 text-red-600 hover:border-red-300"
									>Deactivate</button
								>
							</form>
						{/if}
					</div>
				</div>
			{/if}
		</div>
	{/each}
</div>

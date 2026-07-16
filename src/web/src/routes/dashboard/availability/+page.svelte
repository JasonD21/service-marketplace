<script lang="ts">
	import { enhance } from '$app/forms';
	import { resolve } from '$app/paths';

	type Rule = {
		id: string;
		dayOfWeek: string;
		startTime: string;
		endTime: string;
		timeZone: string;
		isActive: boolean;
	};
	type Exception = {
		id: string;
		date: string;
		type: string;
		startTime: string | null;
		endTime: string | null;
		reason: string | null;
	};

	let { data, form } = $props();
	const rules = $derived(data.rules as Rule[]);
	const exceptions = $derived(data.exceptions as Exception[]);

	const days = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'];
	const hhmm = (t: string) => t.slice(0, 5);
	const field =
		'mt-1 rounded-lg border border-line bg-canvas px-3 py-2 text-sm outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-500/30';
</script>

<nav class="mb-6 flex gap-4 border-b border-line text-sm">
	<a href={resolve('/dashboard')} class="pb-2 text-ink-muted hover:text-ink">Overview</a>
	<a href={resolve('/dashboard/services')} class="pb-2 text-ink-muted hover:text-ink">Services</a>
	<a href={resolve('/dashboard/availability')} class="border-b-2 border-brand-600 pb-2 font-medium"
		>Availability</a
	>
</nav>

<h1 class="text-2xl font-semibold tracking-tight">Availability</h1>
<p class="mt-1 text-sm text-ink-muted">
	Weekly hours in your timezone, plus one-off blackouts and extra windows. Customers see open slots
	in their own timezone.
</p>

<div class="mt-6 grid gap-8 lg:grid-cols-2">
	<!-- Weekly rules -->
	<section>
		<h2 class="text-lg font-semibold">Weekly hours</h2>
		<div class="mt-3 space-y-2">
			{#each rules as r (r.id)}
				<div class="flex items-center justify-between rounded-lg border border-line bg-surface p-3">
					<span class="text-sm"
						>{r.dayOfWeek}
						<span class="text-ink-muted">{hhmm(r.startTime)}–{hhmm(r.endTime)} · {r.timeZone}</span
						></span
					>
					<form method="POST" action="?/deleteRule" use:enhance>
						<input type="hidden" name="id" value={r.id} />
						<button type="submit" class="text-xs text-red-600 hover:underline">Remove</button>
					</form>
				</div>
			{/each}
			{#if rules.length === 0}<p class="text-sm text-ink-muted">No weekly hours yet.</p>{/if}
		</div>

		{#if form?.ruleError}
			<p class="mt-3 rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">{form.ruleError}</p>
		{/if}
		<form method="POST" action="?/addRule" class="mt-4 space-y-3" use:enhance>
			<div class="grid grid-cols-2 gap-3">
				<label class="text-sm font-medium"
					>Day<select name="dayOfWeek" class="{field} w-full">
						{#each days as d (d)}<option value={d}>{d}</option>{/each}
					</select></label
				>
				<label class="text-sm font-medium"
					>Timezone<input
						name="timeZone"
						value="Africa/Johannesburg"
						class="{field} w-full"
					/></label
				>
				<label class="text-sm font-medium"
					>Start<input name="startTime" type="time" required class="{field} w-full" /></label
				>
				<label class="text-sm font-medium"
					>End<input name="endTime" type="time" required class="{field} w-full" /></label
				>
			</div>
			<button
				type="submit"
				class="rounded-lg bg-brand-600 px-4 py-2 text-sm font-semibold text-white hover:bg-brand-700"
				>Add weekly hours</button
			>
		</form>
	</section>

	<!-- Exceptions -->
	<section>
		<h2 class="text-lg font-semibold">Date overrides</h2>
		<div class="mt-3 space-y-2">
			{#each exceptions as e (e.id)}
				<div class="flex items-center justify-between rounded-lg border border-line bg-surface p-3">
					<span class="text-sm"
						>{e.date}
						<span
							class="ml-1 rounded px-1.5 py-0.5 text-xs {e.type === 'Blackout'
								? 'bg-red-50 text-red-700'
								: 'bg-green-50 text-green-700'}">{e.type}</span
						>
						{#if e.startTime}<span class="text-ink-muted"
								>{hhmm(e.startTime)}–{hhmm(e.endTime ?? '')}</span
							>{/if}</span
					>
					<form method="POST" action="?/deleteException" use:enhance>
						<input type="hidden" name="id" value={e.id} />
						<button type="submit" class="text-xs text-red-600 hover:underline">Remove</button>
					</form>
				</div>
			{/each}
			{#if exceptions.length === 0}<p class="text-sm text-ink-muted">No overrides yet.</p>{/if}
		</div>

		{#if form?.exceptionError}
			<p class="mt-3 rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">{form.exceptionError}</p>
		{/if}
		<form method="POST" action="?/addException" class="mt-4 space-y-3" use:enhance>
			<div class="grid grid-cols-2 gap-3">
				<label class="text-sm font-medium"
					>Date<input name="date" type="date" required class="{field} w-full" /></label
				>
				<label class="text-sm font-medium"
					>Type<select name="type" class="{field} w-full">
						<option value="Blackout">Blackout (remove)</option>
						<option value="ExtraWindow">Extra window (add)</option>
					</select></label
				>
				<label class="text-sm font-medium"
					>Start (optional)<input name="startTime" type="time" class="{field} w-full" /></label
				>
				<label class="text-sm font-medium"
					>End (optional)<input name="endTime" type="time" class="{field} w-full" /></label
				>
			</div>
			<input name="reason" placeholder="Reason (optional)" class="{field} w-full" />
			<button
				type="submit"
				class="rounded-lg bg-brand-600 px-4 py-2 text-sm font-semibold text-white hover:bg-brand-700"
				>Add override</button
			>
		</form>
	</section>
</div>

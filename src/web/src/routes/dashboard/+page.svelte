<script lang="ts">
	import { enhance } from '$app/forms';
	import { resolve } from '$app/paths';

	type PayoutAccount = {
		bankName: string | null;
		accountNumberLast4: string | null;
		accountName: string | null;
	};
	type ProviderProfile = {
		displayName: string;
		bio: string | null;
		category: string | null;
		location: string | null;
		defaultBookingMode: string;
		status: string;
		payoutReady: boolean;
		payoutAccount: PayoutAccount | null;
	};

	let { data, form } = $props();

	const profile = $derived(data.profile as ProviderProfile | null);
	const payoutReady = $derived(data.status.payoutReady);

	let bankCode = $state('');
	const bankName = $derived(data.banks.find((b) => b.code === bankCode)?.name ?? '');
	let editingPayout = $state(false);
	let savingPayout = $state(false);
	let savingProfile = $state(false);
</script>

<div class="mx-auto max-w-2xl">
	<h1 class="text-2xl font-semibold tracking-tight">Provider dashboard</h1>
	<p class="mt-1 text-sm text-ink-muted">Signed in as {data.email}</p>

	{#if payoutReady}
		<nav class="mt-4 flex gap-4 border-b border-line text-sm">
			<a href={resolve('/dashboard')} class="border-b-2 border-brand-600 pb-2 font-medium"
				>Overview</a
			>
			<a href={resolve('/dashboard/services')} class="pb-2 text-ink-muted hover:text-ink"
				>Services</a
			>
			<a href={resolve('/dashboard/availability')} class="pb-2 text-ink-muted hover:text-ink"
				>Availability</a
			>
		</nav>
	{/if}

	{#if !payoutReady || editingPayout}
		<!-- Become a provider / payout setup -->
		<section class="mt-6 rounded-card border border-line bg-surface p-6 shadow-sm">
			<h2 class="text-lg font-semibold">
				{payoutReady ? 'Update payout details' : 'Set up payouts to get started'}
			</h2>
			<p class="mt-1 text-sm text-ink-muted">
				We pay your earnings out to this South African bank account. Funds for a booking are held
				until you deliver the lesson, then released to you (minus the platform fee).
			</p>

			{#if form?.payoutError}
				<p class="mt-4 rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700" role="alert">
					{form.payoutError}
				</p>
			{/if}

			<form
				method="POST"
				action="?/payout"
				class="mt-5 space-y-4"
				use:enhance={() => {
					savingPayout = true;
					return async ({ update }) => {
						await update();
						savingPayout = false;
						editingPayout = false;
					};
				}}
			>
				<div>
					<label for="displayName" class="block text-sm font-medium">Public name</label>
					<input
						id="displayName"
						name="displayName"
						required
						value={form?.values?.displayName ?? profile?.displayName ?? ''}
						placeholder="e.g. Thabo — Maths Tutor"
						class="mt-1 w-full rounded-lg border border-line bg-canvas px-3 py-2.5 text-sm outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-500/30"
					/>
				</div>
				<div>
					<label for="bankCode" class="block text-sm font-medium">Bank</label>
					<select
						id="bankCode"
						name="bankCode"
						required
						bind:value={bankCode}
						class="mt-1 w-full rounded-lg border border-line bg-canvas px-3 py-2.5 text-sm outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-500/30"
					>
						<option value="" disabled>Select your bank…</option>
						{#each data.banks as bank (bank.code)}
							<option value={bank.code}>{bank.name}</option>
						{/each}
					</select>
					<input type="hidden" name="bankName" value={bankName} />
				</div>
				<div>
					<label for="accountNumber" class="block text-sm font-medium">Account number</label>
					<input
						id="accountNumber"
						name="accountNumber"
						inputmode="numeric"
						required
						value={form?.values?.accountNumber ?? ''}
						placeholder="Digits only"
						class="mt-1 w-full rounded-lg border border-line bg-canvas px-3 py-2.5 text-sm outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-500/30"
					/>
				</div>
				<div class="flex items-center gap-3">
					<button
						type="submit"
						disabled={savingPayout}
						class="rounded-lg bg-brand-600 px-4 py-2.5 text-sm font-semibold text-white transition hover:bg-brand-700 disabled:opacity-60"
					>
						{savingPayout ? 'Saving…' : payoutReady ? 'Update payout account' : 'Become a provider'}
					</button>
					{#if payoutReady}
						<button
							type="button"
							onclick={() => (editingPayout = false)}
							class="text-sm text-ink-muted hover:text-ink">Cancel</button
						>
					{/if}
				</div>
			</form>
		</section>
	{/if}

	{#if payoutReady && !editingPayout}
		<!-- Payout summary -->
		<section class="mt-6 rounded-card border border-line bg-surface p-6 shadow-sm">
			<div class="flex items-start justify-between">
				<div>
					<h2 class="text-lg font-semibold">Payout account</h2>
					<p class="mt-1 text-sm text-ink-muted">
						{profile?.payoutAccount?.bankName} ···· {profile?.payoutAccount?.accountNumberLast4}
						{#if profile?.payoutAccount?.accountName}
							<span class="block text-xs">{profile.payoutAccount.accountName}</span>
						{/if}
					</p>
				</div>
				<span class="rounded-full bg-green-50 px-2.5 py-1 text-xs font-medium text-green-700"
					>{profile?.status}</span
				>
			</div>
			<button
				type="button"
				onclick={() => (editingPayout = true)}
				class="mt-4 text-sm font-medium text-brand-600 hover:text-brand-700"
				>Edit bank details</button
			>
		</section>

		<!-- Profile editor -->
		<section class="mt-6 rounded-card border border-line bg-surface p-6 shadow-sm">
			<h2 class="text-lg font-semibold">Your public profile</h2>
			{#if form?.profileOk}
				<p class="mt-3 rounded-lg bg-green-50 px-3 py-2 text-sm text-green-700" role="status">
					Profile saved.
				</p>
			{/if}
			{#if form?.profileError}
				<p class="mt-3 rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700" role="alert">
					{form.profileError}
				</p>
			{/if}

			<form
				method="POST"
				action="?/profile"
				class="mt-5 space-y-4"
				use:enhance={() => {
					savingProfile = true;
					return async ({ update }) => {
						await update();
						savingProfile = false;
					};
				}}
			>
				<div>
					<label for="p-displayName" class="block text-sm font-medium">Public name</label>
					<input
						id="p-displayName"
						name="displayName"
						required
						value={profile?.displayName ?? ''}
						class="mt-1 w-full rounded-lg border border-line bg-canvas px-3 py-2.5 text-sm outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-500/30"
					/>
				</div>
				<div>
					<label for="p-bio" class="block text-sm font-medium">Bio</label>
					<textarea
						id="p-bio"
						name="bio"
						rows="3"
						placeholder="Tell customers about your experience."
						class="mt-1 w-full rounded-lg border border-line bg-canvas px-3 py-2.5 text-sm outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-500/30"
						>{profile?.bio ?? ''}</textarea
					>
				</div>
				<div class="grid grid-cols-2 gap-4">
					<div>
						<label for="p-category" class="block text-sm font-medium">Category</label>
						<input
							id="p-category"
							name="category"
							value={profile?.category ?? ''}
							placeholder="e.g. Mathematics"
							class="mt-1 w-full rounded-lg border border-line bg-canvas px-3 py-2.5 text-sm outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-500/30"
						/>
					</div>
					<div>
						<label for="p-location" class="block text-sm font-medium">Location</label>
						<input
							id="p-location"
							name="location"
							value={profile?.location ?? ''}
							placeholder="e.g. Cape Town"
							class="mt-1 w-full rounded-lg border border-line bg-canvas px-3 py-2.5 text-sm outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-500/30"
						/>
					</div>
				</div>
				<div>
					<label for="p-mode" class="block text-sm font-medium">Default booking mode</label>
					<select
						id="p-mode"
						name="defaultBookingMode"
						value={profile?.defaultBookingMode ?? 'Instant'}
						class="mt-1 w-full rounded-lg border border-line bg-canvas px-3 py-2.5 text-sm outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-500/30"
					>
						<option value="Instant">Instant — book without approval</option>
						<option value="Request">Request — you approve each booking</option>
					</select>
				</div>
				<button
					type="submit"
					disabled={savingProfile}
					class="rounded-lg bg-brand-600 px-4 py-2.5 text-sm font-semibold text-white transition hover:bg-brand-700 disabled:opacity-60"
				>
					{savingProfile ? 'Saving…' : 'Save profile'}
				</button>
			</form>
		</section>
	{/if}
</div>

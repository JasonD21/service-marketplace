<script lang="ts">
	import { enhance } from '$app/forms';
	import { page } from '$app/state';
	import { resolve } from '$app/paths';

	let { form } = $props();

	let submitting = $state(false);
	let demoSubmitting = $state<string | null>(null);

	const linkErrors: Record<string, string> = {
		invalid: 'That sign-in link is invalid or has expired. Request a fresh one below.',
		missing: 'That link was incomplete. Request a new one below.',
		config: 'Sign-in is temporarily unavailable. Please try again shortly.'
	};
	const linkError = $derived(linkErrors[page.url.searchParams.get('error') ?? '']);

	const doors = [
		{ persona: 'customer', label: 'Customer', hint: 'Browse & book a lesson' },
		{ persona: 'provider', label: 'Provider', hint: 'Run a tutor dashboard' },
		{ persona: 'admin', label: 'Admin', hint: 'Operate the marketplace' }
	];
</script>

<div class="mx-auto flex max-w-md flex-col items-center py-6">
	{#if form?.sent}
		<!-- Inbox confirmation state -->
		<div
			class="w-full rounded-card border border-line bg-surface p-8 text-center shadow-sm"
			role="status"
			aria-live="polite"
		>
			<div
				class="mx-auto mb-5 flex size-12 items-center justify-center rounded-full bg-brand-50 text-brand-600"
			>
				<svg
					viewBox="0 0 24 24"
					fill="none"
					stroke="currentColor"
					stroke-width="1.8"
					class="size-6"
					aria-hidden="true"
				>
					<path
						stroke-linecap="round"
						stroke-linejoin="round"
						d="M3 7l9 6 9-6M4 5h16a1 1 0 011 1v12a1 1 0 01-1 1H4a1 1 0 01-1-1V6a1 1 0 011-1z"
					/>
				</svg>
			</div>
			<h1 class="font-display text-xl font-semibold">Check your inbox</h1>
			<p class="mt-2 text-sm text-ink-muted">
				If <span class="font-medium text-ink">{form.email}</span> has an account, a single-use sign-in
				link is on its way. It expires in a few minutes.
			</p>
			<a
				href={resolve('/auth')}
				class="mt-6 inline-block text-sm font-medium text-brand-600 hover:text-brand-700"
			>
				Use a different email
			</a>
		</div>
	{:else}
		<!-- Sign-in card -->
		<div class="w-full rounded-card border border-line bg-surface p-8 shadow-sm">
			<h1 class="font-display text-2xl font-semibold tracking-tight">Welcome</h1>
			<p class="mt-1 text-sm text-ink-muted">
				Sign in or create an account — just your email, no password.
			</p>

			{#if linkError}
				<p class="mt-4 rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700" role="alert">
					{linkError}
				</p>
			{/if}
			{#if form?.error}
				<p class="mt-4 rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700" role="alert">
					{form.error}
				</p>
			{/if}

			<form
				method="POST"
				action="?/request"
				class="mt-6 space-y-3"
				use:enhance={() => {
					submitting = true;
					return async ({ update }) => {
						await update();
						submitting = false;
					};
				}}
			>
				<label for="email" class="block text-sm font-medium">Email address</label>
				<input
					id="email"
					name="email"
					type="email"
					autocomplete="email"
					required
					placeholder="you@example.com"
					value={form?.email ?? ''}
					class="w-full rounded-lg border border-line bg-canvas px-3 py-2.5 text-sm outline-none placeholder:text-ink-muted/60 focus:border-brand-500 focus:ring-2 focus:ring-brand-500/25"
				/>
				<button
					type="submit"
					disabled={submitting}
					class="w-full rounded-lg bg-brand-600 px-4 py-2.5 text-sm font-semibold text-white transition-colors duration-200 hover:bg-brand-700 disabled:opacity-60"
				>
					{submitting ? 'Sending…' : 'Continue with email'}
				</button>
			</form>

			<!-- Demo doors -->
			<div class="mt-8">
				<div class="flex items-center gap-3 text-xs text-ink-muted">
					<span class="h-px flex-1 bg-line"></span>
					<span>or explore the demo</span>
					<span class="h-px flex-1 bg-line"></span>
				</div>
				<form
					method="POST"
					action="?/demo"
					class="mt-4 grid gap-2"
					use:enhance={({ formData }) => {
						demoSubmitting = String(formData.get('persona'));
						return async ({ update }) => {
							await update();
							demoSubmitting = null;
						};
					}}
				>
					{#each doors as door (door.persona)}
						<button
							type="submit"
							name="persona"
							value={door.persona}
							disabled={demoSubmitting !== null}
							class="flex min-h-11 items-center justify-between gap-3 rounded-lg border border-line bg-surface px-4 py-2.5 text-left text-sm transition-colors duration-200 hover:border-brand-500 hover:bg-brand-50 disabled:opacity-60"
						>
							<span class="flex items-center gap-2.5 font-medium">
								<span
									class="flex size-7 items-center justify-center rounded-full bg-brand-50 text-brand-600"
									aria-hidden="true"
								>
									{#if door.persona === 'customer'}
										<svg
											viewBox="0 0 24 24"
											fill="none"
											stroke="currentColor"
											stroke-width="2"
											class="size-4"
										>
											<circle cx="12" cy="8" r="4" /><path
												stroke-linecap="round"
												d="M4 21c0-4 3.6-6 8-6s8 2 8 6"
											/>
										</svg>
									{:else if door.persona === 'provider'}
										<svg
											viewBox="0 0 24 24"
											fill="none"
											stroke="currentColor"
											stroke-width="2"
											class="size-4"
										>
											<path
												stroke-linecap="round"
												stroke-linejoin="round"
												d="M21.42 10.92a1 1 0 0 0 0-1.84l-8.58-3.91a2 2 0 0 0-1.66 0L2.6 9.08a1 1 0 0 0 0 1.83l8.58 3.91a2 2 0 0 0 1.66 0z"
											/>
											<path stroke-linecap="round" d="M22 10v6M6 12.5V16a6 3 0 0 0 12 0v-3.5" />
										</svg>
									{:else}
										<svg
											viewBox="0 0 24 24"
											fill="none"
											stroke="currentColor"
											stroke-width="2"
											class="size-4"
										>
											<path
												stroke-linecap="round"
												stroke-linejoin="round"
												d="M12 20h9M16.5 3.5a2.1 2.1 0 0 1 3 3L7 19l-4 1 1-4Z"
											/>
										</svg>
									{/if}
								</span>
								{door.label}
							</span>
							<span class="text-xs text-ink-muted"
								>{demoSubmitting === door.persona ? 'Opening…' : door.hint}</span
							>
						</button>
					{/each}
				</form>
			</div>
		</div>
	{/if}
</div>

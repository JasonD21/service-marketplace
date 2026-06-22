<script lang="ts">
	import '../app.css';
	let { children } = $props();
</script>

<div class="min-h-screen flex flex-col">
	<header class="border-b border-line bg-surface">
		<nav class="mx-auto max-w-6xl px-4 h-14 flex items-center justify-between">
			<a href="/" class="font-semibold">Service Marketplace</a>
			<div class="flex gap-4 text-sm text-ink-muted">
				<a href="/">Browse</a>
				<a href="/dashboard">Provider</a>
				<a href="/account">Account</a>
				<a href="/auth">Sign in</a>
			</div>
		</nav>
	</header>
	<main class="mx-auto w-full max-w-6xl flex-1 px-4 py-8">
		{@render children()}
	</main>
</div>

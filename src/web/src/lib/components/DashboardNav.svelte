<script lang="ts">
	import { resolve } from '$app/paths';

	let { active }: { active: 'overview' | 'services' | 'availability' | 'bookings' } = $props();

	const tabs = [
		{ id: 'overview', label: 'Overview', href: '/dashboard' },
		{ id: 'services', label: 'Services', href: '/dashboard/services' },
		{ id: 'availability', label: 'Availability', href: '/dashboard/availability' },
		{ id: 'bookings', label: 'Bookings', href: '/dashboard/bookings' }
	] as const;
</script>

<nav
	class="mb-6 flex gap-1 overflow-x-auto border-b border-line text-sm"
	aria-label="Provider dashboard"
>
	{#each tabs as t (t.id)}
		<a
			href={resolve(t.href)}
			aria-current={active === t.id ? 'page' : undefined}
			class="whitespace-nowrap px-3 pt-1 pb-2.5 font-medium transition-colors duration-200 {active ===
			t.id
				? 'border-b-2 border-brand-600 text-ink'
				: 'text-ink-muted hover:text-ink'}">{t.label}</a
		>
	{/each}
</nav>

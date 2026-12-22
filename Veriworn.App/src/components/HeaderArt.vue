<template>
  <!--
    Behind the top banner: a pitch's mown stripes, very faint and in the header's own text colour, so they suit each
    company's branding. The empty part pushes the menu to the right. Decoration only: it takes no clicks.
  -->
  <div class="wp-header-pitch" aria-hidden="true" />
  <div class="wp-header-space" aria-hidden="true" />
</template>

<style scoped>
.wp-header-pitch, .wp-header-space { pointer-events: none; }
/* The mown stripes. They start clear of the logo, which may have a background of its own. */
.wp-header-pitch { position: absolute; inset: 0; overflow: hidden; }
.wp-header-pitch::before { content: ''; position: absolute; inset: 0 0 0 330px;
  background: repeating-linear-gradient(90deg, color-mix(in srgb, var(--wp-header-text) 2.5%, transparent) 0 90px, transparent 90px 180px); }
@media (max-width: 899px) { .wp-header-pitch { display: none; } }
.wp-header-space { flex: 1 1 0; min-width: 0; }
</style>

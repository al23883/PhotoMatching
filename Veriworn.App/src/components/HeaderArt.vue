<template>
  <!--
    The artwork behind the top banner, after the sign-in page: a pitch marked out faintly, with the ticked V in its centre
    circle. The centre sits in the free space between the logo and the menu, so nothing is written over it. The lines are in
    the header's own text colour, so they suit each company's branding. Decoration only: it takes no clicks.
  -->
  <div class="wp-header-pitch" aria-hidden="true" />
  <div class="wp-header-centre" aria-hidden="true">
    <div class="wp-header-circle"><BrandMark :height="78" tone="onDark" class="wp-header-mark" /></div>
  </div>
</template>

<script setup>
import BrandMark from './BrandMark.vue'
</script>

<style scoped>
.wp-header-pitch, .wp-header-centre { pointer-events: none; --wp-chalk: color-mix(in srgb, var(--wp-header-text) 13%, transparent); }
/* The mown stripes. They start clear of the logo, which may have a background of its own. */
.wp-header-pitch { position: absolute; inset: 0; overflow: hidden; }
.wp-header-pitch::before { content: ''; position: absolute; inset: 0 0 0 330px;
  background: repeating-linear-gradient(90deg, color-mix(in srgb, var(--wp-header-text) 2.5%, transparent) 0 90px, transparent 90px 180px); }
@media (max-width: 899px) { .wp-header-pitch { display: none; } }
/* The banner's free space. The centre shows only where it is clear of the logo and the menu. */
.wp-header-centre { flex: 1 1 0; min-width: 0; height: 96px; overflow: visible clip; container-type: inline-size; }
.wp-header-circle { display: none; position: relative; left: 50%; width: 190px; height: 190px; margin: -47px 0 0 -95px; align-items: center; justify-content: center; border: 1.5px solid var(--wp-chalk); border-radius: 50%; }
.wp-header-circle::before { content: ''; position: absolute; left: 50%; top: 0; bottom: 0; width: 1.5px; background: linear-gradient(var(--wp-chalk) 28%, transparent 28% 72%, var(--wp-chalk) 72%); }
.wp-header-mark { position: relative; opacity: 0.17; }
@container (min-width: 220px) { .wp-header-circle { display: flex; } }
</style>

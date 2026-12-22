<template>
  <q-drawer :model-value="modelValue" side="right" overlay bordered :width="420" class="wp-help-drawer"
            @update:model-value="(v) => $emit('update:modelValue', v)">
    <div v-if="help" class="wp-help">
      <div class="wp-help-head">
        <span class="wp-sec-icon wp-sec-icon--sm"><q-icon :name="help.icon" /></span>
        <div class="col">
          <div class="wp-help-eyebrow">{{ topic ? 'Section Guide' : 'Guide' }}</div>
          <div class="wp-help-title">{{ help.title }}</div>
        </div>
        <q-btn flat round dense icon="close" aria-label="Close the guide" @click="$emit('update:modelValue', false)" />
      </div>

      <q-scroll-area ref="scroller" class="wp-help-scroll">
        <div class="wp-help-body">
          <q-btn v-if="topic" flat dense no-caps color="primary" icon="arrow_back" :label="`${stepTitle} Guide`" class="wp-help-back"
                 @click="$emit('update:topic', null)" />
          <p class="wp-help-intro">{{ help.intro }}</p>

          <div class="wp-help-key">
            <q-icon name="tips_and_updates" />
            <div><b>{{ help.tip.title }}</b><div>{{ help.tip.text }}</div></div>
          </div>

          <section v-for="s in help.sections" :key="s.heading" class="wp-help-sect">
            <h4><q-icon :name="s.icon" />{{ s.heading }}</h4>
            <ul>
              <li v-for="(p, i) in s.points" :key="i">{{ p }}</li>
            </ul>
          </section>

          <div v-for="(t, i) in help.tips" :key="i" class="wp-help-note">
            <q-icon name="lightbulb" />{{ t }}
          </div>

          <!-- The guide with screenshots, opened at this step in a new tab so nothing here is lost -->
          <div v-if="!topic && GUIDE_FOR_STEP[step]" class="wp-help-links">
            <a class="wp-help-link" :href="`/help?step=${GUIDE_FOR_STEP[step]}`" target="_blank" rel="noopener">
              <q-icon name="menu_book" class="wp-help-link-icon" />
              <span class="col">See This Step With Screenshots</span>
              <q-icon name="open_in_new" class="wp-help-link-chev" />
            </a>
          </div>

          <!-- On a step with questionnaire sections, a guide to each of them -->
          <div v-if="!topic && guidedSections.length" class="wp-help-links">
            <div class="wp-help-eyebrow q-mb-sm">Section Guides</div>
            <button v-for="(s, i) in guidedSections" :key="s.key" type="button" class="wp-help-link" @click="$emit('update:topic', s.key)">
              <span class="wp-help-link-num">{{ i + 1 }}</span>
              <q-icon :name="s.icon" class="wp-help-link-icon" />
              <span class="col">{{ s.title }}</span>
              <q-icon name="chevron_right" class="wp-help-link-chev" />
            </button>
          </div>
          <div v-if="topic && neighbours.next" class="wp-help-links">
            <button type="button" class="wp-help-link" @click="$emit('update:topic', neighbours.next.key)">
              <span class="col"><span class="wp-help-eyebrow">Next Section</span><br>{{ neighbours.next.title }}</span>
              <q-icon name="chevron_right" class="wp-help-link-chev" />
            </button>
          </div>
        </div>
      </q-scroll-area>
    </div>
  </q-drawer>
</template>

<script setup>
import { ref, computed, watch } from 'vue'
import { stepHelp, sectionHelp } from '../../constants/stepHelp.js'
import { GUIDE_FOR_STEP } from '../../constants/userGuide.js'

// topic: a questionnaire section's key for its guide, or null for the step's guide.
// sectionList: the questionnaire sections on screen ({ key, title, icon }), listed under the guide.
const props = defineProps({
  modelValue: Boolean,
  step: { type: String, required: true },
  topic: { type: String, default: null },
  sectionList: { type: Array, default: () => [] },
})
defineEmits(['update:modelValue', 'update:topic'])
const help = computed(() => (props.topic && sectionHelp[props.topic]) || stepHelp[props.step])
const stepTitle = computed(() => stepHelp[props.step]?.title ?? '')
const guidedSections = computed(() => props.sectionList.filter((s) => sectionHelp[s.key]))
const scroller = ref(null)
watch(() => [props.topic, props.step], () => scroller.value?.setScrollPosition('vertical', 0))
const neighbours = computed(() => {
  const i = guidedSections.value.findIndex((s) => s.key === props.topic)
  return { next: i >= 0 ? guidedSections.value[i + 1] ?? null : null }
})
</script>

<style scoped>
.wp-help {
  display: flex;
  flex-direction: column;
  height: 100%;
}
.wp-help-head {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 16px 16px 14px 20px;
  border-bottom: 1px solid var(--wp-line);
}
.wp-help-eyebrow {
  font-size: 11px;
  font-weight: 700;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--wp-muted);
}
.wp-help-title {
  font-family: var(--wp-display);
  font-size: 20px;
  font-weight: 700;
  line-height: 1.2;
}
.wp-help-scroll {
  flex: 1;
}
.wp-help-body {
  padding: 18px 20px 28px;
}
.wp-help-intro {
  margin: 0 0 16px;
  font-size: 14px;
  line-height: 1.55;
  color: var(--wp-text);
}
.wp-help-key {
  display: flex;
  gap: 10px;
  padding: 12px 14px;
  margin-bottom: 22px;
  border-radius: 10px;
  font-size: 13.5px;
  line-height: 1.5;
  background: color-mix(in srgb, var(--wp-teal, #0B7A46) 12%, var(--wp-surface, #fff));
  border: 1px solid color-mix(in srgb, var(--wp-teal, #0B7A46) 45%, transparent);
}
.wp-help-key > .q-icon {
  flex: none;
  font-size: 20px;
  color: var(--wp-teal-deep, #0B7A46);
}
.wp-help-sect + .wp-help-sect {
  margin-top: 20px;
}
.wp-help-sect h4 {
  display: flex;
  align-items: center;
  gap: 8px;
  margin: 0 0 8px;
  font-size: 15px;
  font-weight: 700;
  line-height: 1.3;
}
.wp-help-sect h4 .q-icon {
  font-size: 18px;
  color: var(--q-primary);
}
.wp-help-sect ul {
  margin: 0;
  padding-left: 20px;
}
.wp-help-sect li {
  font-size: 13.5px;
  line-height: 1.55;
  color: var(--wp-text);
}
.wp-help-sect li + li {
  margin-top: 6px;
}
.wp-help-sect li::marker {
  color: var(--wp-muted);
}
.wp-help-note {
  display: flex;
  gap: 8px;
  margin-top: 22px;
  padding-top: 14px;
  border-top: 1px solid var(--wp-line);
  font-size: 13px;
  line-height: 1.5;
  color: var(--wp-muted);
}
.wp-help-back {
  margin: -6px 0 10px -8px;
  font-weight: 600;
}
.wp-help-links {
  margin-top: 24px;
  padding-top: 16px;
  border-top: 1px solid var(--wp-line);
}
.wp-help-link {
  display: flex;
  align-items: center;
  gap: 10px;
  width: 100%;
  padding: 9px 10px;
  border: 1px solid var(--wp-line);
  border-radius: 10px;
  background: var(--wp-surface);
  font: inherit;
  font-size: 14px;
  font-weight: 600;
  text-align: left;
  color: var(--wp-text);
  text-decoration: none;
  cursor: pointer;
  transition: background .15s, border-color .15s;
}
.wp-help-link + .wp-help-link {
  margin-top: 6px;
}
.wp-help-link:hover {
  border-color: color-mix(in srgb, var(--q-primary) 40%, transparent);
  background: color-mix(in srgb, var(--q-primary) 5%, var(--wp-surface));
}
.wp-help-link-num {
  flex: none;
  display: grid;
  place-items: center;
  width: 22px;
  height: 22px;
  border-radius: 50%;
  border: 2px solid var(--q-primary);
  color: var(--q-primary);
  font-size: 11.5px;
  font-weight: 700;
}
.wp-help-link-icon {
  font-size: 18px;
  color: var(--q-primary);
}
.wp-help-link-chev {
  font-size: 20px;
  color: var(--wp-muted);
}
.wp-help-note .q-icon {
  flex: none;
  font-size: 18px;
  color: var(--wp-teal-deep, #0B7A46);
}
</style>

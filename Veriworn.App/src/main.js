import { createApp } from 'vue'
import { Quasar, Dialog, Notify } from 'quasar'
import '@fontsource/space-grotesk/500.css'
import '@fontsource/space-grotesk/600.css'
import '@fontsource/space-grotesk/700.css'
import '@fontsource-variable/inter'
import '@fontsource-variable/figtree'
import '@fontsource/barlow-condensed/600.css'
import '@fontsource/barlow-condensed/700.css'
import '@fontsource/barlow-condensed/800.css'
import '@fontsource/jetbrains-mono/400.css'
import '@fontsource/graduate/400.css'
import '@fontsource/barlow/400.css'
import '@fontsource/barlow/400-italic.css'
import '@fontsource/barlow/500.css'
import '@fontsource/barlow/600.css'
import '@fontsource/barlow/700.css'
import '@quasar/extras/material-icons/material-icons.css'
import 'quasar/src/css/index.sass'
import './css/app.sass'
import './css/polish.css'
import './css/company-style.css'
import App from './App.vue'
import { router } from './router/index.js'
import Breadcrumbs from './components/Breadcrumbs.vue'
import PageHeader from './components/PageHeader.vue'
import EmptyState from './components/EmptyState.vue'
import PageSkeleton from './components/PageSkeleton.vue'

createApp(App)
  .component('Breadcrumbs', Breadcrumbs)
  .component('PageHeader', PageHeader)
  .component('EmptyState', EmptyState)
  .component('PageSkeleton', PageSkeleton)
  .use(router)
  .use(Quasar, { plugins: { Dialog, Notify }, config: { dark: false } })
  .mount('#app')

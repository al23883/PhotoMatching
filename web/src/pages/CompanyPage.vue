<template>
  <div class="page" v-if="company">
    <Breadcrumbs :items="[{ label: 'Company' }, { label: company.name }]" />
    <PageHeader eyebrow="Company" icon="business" :title="company.name" :tab-title="`${company.name} · Company`"
      :subtitle="canManage ? 'Your company’s details, brand and how its reports and certificates look. Everyone in the company shares its shirts, photo libraries and reports.'
        : 'Only the company’s owners and admins can change these settings.'">
      <q-badge outline color="primary" :label="`You: ${company.myRole}`" class="q-mr-sm" />
    </PageHeader>

    <q-tabs v-model="tab" inline-label no-caps align="left" class="q-mb-md wp-tabs-dark" active-color="primary" indicator-color="primary">
      <q-tab name="details" icon="badge" label="Details & Contact" />
      <q-tab name="brand" icon="palette" label="Logo & Colours" />
      <q-tab name="report" icon="description" label="Report Template" />
      <q-tab name="certificate" icon="workspace_premium" label="Certificate Template" />
      <q-tab name="members" icon="group" :label="`Members${members.length ? ` (${members.length})` : ''}`" />
    </q-tabs>

    <!-- ===================== Details ===================== -->
    <q-card v-if="tab === 'details'">
      <q-card-section>
        <q-form class="row q-col-gutter-md" @submit.prevent="saveDetails">
          <div class="col-12 col-md-6 column" style="gap: 10px">
            <div class="wp-csec-title"><q-icon name="business" />The Company</div>
            <q-input v-model="form.name" class="wp-field" outlined label="Company / Trading Name" :readonly="!canManage"
              :rules="[(v) => !!String(v || '').trim() || 'The company needs a name']" hint="Shown next to your logo on reports and certificates" />
            <q-input v-model="form.legalName" class="wp-field" outlined label="Registered Name (Optional)" :readonly="!canManage" hint="If it differs, e.g. “Acme Shirts Ltd”" />
            <q-input v-model="form.tagline" class="wp-field" outlined label="Tagline (Optional)" :readonly="!canManage" hint="A short line under your name, e.g. “Match-worn specialists since 1998”" />
            <q-input v-model="form.registrationNumber" class="wp-field" outlined label="Company / VAT Number (Optional)" :readonly="!canManage" hint="Printed in the small print" />
          </div>
          <div class="col-12 col-md-6 column" style="gap: 10px">
            <div class="wp-csec-title"><q-icon name="contact_mail" />Contact Details</div>
            <q-input v-model="form.email" class="wp-field" outlined type="email" label="Email" :readonly="!canManage" />
            <q-input v-model="form.phone" class="wp-field" outlined label="Phone" :readonly="!canManage" />
            <q-input v-model="form.website" class="wp-field" outlined label="Website" placeholder="www.example.com" :readonly="!canManage" />
            <q-input v-model="form.address" class="wp-field" outlined type="textarea" autogrow label="Address" hint="One line per row" :readonly="!canManage" />
          </div>
          <div v-if="canManage" class="col-12 row justify-end">
            <q-btn color="primary" unelevated icon="save" label="Save Details" type="submit" :loading="saving === 'details'" :disable="!detailsChanged" />
          </div>
        </q-form>
      </q-card-section>
    </q-card>

    <!-- ===================== Logo & colours ===================== -->
    <div v-else-if="tab === 'brand'" class="row q-col-gutter-lg">
      <div class="col-12 col-lg-6">
        <q-card class="q-mb-lg">
          <q-card-section>
            <div class="wp-csec-title"><q-icon name="branding_watermark" />Logo</div>
            <div class="wp-logo-drop" :class="{ 'wp-logo-drop--over': over, 'cursor-pointer': canManage }"
              @click="canManage && logoInput.click()" @dragover.prevent="canManage && (over = true)" @dragleave="over = false" @drop.prevent="dropLogo">
              <img v-if="company.hasLogo" :src="logoUrl" alt="Company logo" />
              <div v-else class="wp-logo-empty">
                <q-icon name="add_photo_alternate" size="36px" />
                <div class="text-weight-bold q-mt-xs">{{ canManage ? 'Drop Your Logo Here' : 'No Logo Yet' }}</div>
                <div v-if="canManage" class="text-caption">or click to choose a file</div>
              </div>
              <q-inner-loading :showing="saving === 'logo'" />
            </div>
            <input ref="logoInput" type="file" accept="image/png,image/jpeg,image/webp" hidden @change="(e) => { chooseLogo(e.target.files[0]); e.target.value = '' }" />
            <PhotoCropper :file="logoCrop" title="Crop Your Logo" skippable @done="(f) => { logoCrop = null; uploadLogo(f) }" @cancel="logoCrop = null" />
            <div class="text-caption text-grey-6 q-mt-sm">
              A PNG with a transparent background looks best, at least 400 pixels wide. JPEG and WebP work too, up to 5 MB.
            </div>
            <div v-if="canManage" class="row q-gutter-sm q-mt-sm">
              <q-btn color="primary" unelevated :icon="company.hasLogo ? 'swap_horiz' : 'upload'" :label="company.hasLogo ? 'Replace Logo' : 'Upload Logo'" @click="logoInput.click()" />
              <q-btn v-if="company.hasLogo" flat color="negative" icon="delete" label="Remove" @click="removeLogo" />
            </div>
          </q-card-section>
        </q-card>

        <q-card>
          <q-card-section>
            <div class="wp-csec-title"><q-icon name="palette" />Brand Colours</div>
            <div class="text-caption text-grey-6 q-mb-md">
              The primary colour is used for headings, borders, badges and the certificate seal. The secondary colour is the
              report cover. Leave either blank to keep Testimonial’s colours.
            </div>
            <div class="row q-col-gutter-md">
              <div v-for="c in colourFields" :key="c.key" class="col-12 col-sm-6">
                <q-input v-model="form[c.key]" class="wp-field" outlined :label="c.label" placeholder="#123D26" :readonly="!canManage"
                  :rules="[(v) => !v || /^#([0-9a-f]{6}|[0-9a-f]{8})$/i.test(v) || 'Use a hex colour like #123D26']">
                  <template #prepend><span class="wp-swatch" :style="{ background: form[c.key] || c.fallback }" /></template>
                  <template v-if="canManage" #append>
                    <q-icon v-if="form[c.key]" name="close" class="cursor-pointer q-mr-xs" @click="form[c.key] = ''"><q-tooltip>Use the default</q-tooltip></q-icon>
                    <q-icon name="colorize" class="cursor-pointer">
                      <q-popup-proxy cover transition-show="scale" transition-hide="scale">
                        <q-color v-model="form[c.key]" no-header-tabs default-view="palette" format-model="hex" />
                      </q-popup-proxy>
                    </q-icon>
                  </template>
                </q-input>
              </div>
            </div>
            <div v-if="canManage" class="row justify-end">
              <q-btn color="primary" unelevated icon="save" label="Save Colours" :loading="saving === 'details'" :disable="!detailsChanged" @click="saveDetails" />
            </div>
          </q-card-section>
        </q-card>
      </div>
      <div class="col-12 col-lg-6">
        <div class="wp-csec-title"><q-icon name="visibility" />How It Looks</div>
        <div class="wp-preview-scale wp-preview-scale--cover">
          <FinalReport :run="sampleRun" :b="{ ...sampleDoc, includeCover: true }" paper class="wp-preview-cover-only" />
        </div>
      </div>
    </div>

    <!-- ===================== Report template ===================== -->
    <div v-else-if="tab === 'report'" class="row q-col-gutter-lg">
      <div class="col-12 col-lg-6 column" style="gap: 16px">
        <TemplateSaveBar :dirty="templatesChanged" :can-manage="canManage" :saving="saving === 'templates'" @save="saveTemplates" @reset="resetTemplate('report')" />

        <q-card>
          <q-card-section>
            <div class="wp-csec-title"><q-icon name="checklist" />What’s On The Report</div>
            <div class="column">
              <q-toggle v-model="rt.showLogo" :disable="!canManage" color="primary" label="Show The Company Logo" />
              <q-toggle v-model="rt.showCompanyName" :disable="!canManage" color="primary" label="Show The Company Name Next To The Logo" />
              <q-toggle v-model="rt.showProductBrand" :disable="!canManage" color="primary" label="Show The Testimonial Brand" />
              <q-toggle v-model="rt.showContact" :disable="!canManage" color="primary" label="Show Contact Details At The End" />
              <q-toggle v-model="rt.includeCover" :disable="!canManage" color="primary" label="New Reports Start With A Cover Page" />
              <q-toggle v-model="rt.includeMethod" :disable="!canManage" color="primary" :label="`New Reports End With “${rt.headings.method}”`" />
            </div>
          </q-card-section>
        </q-card>

        <q-card>
          <q-card-section class="column" style="gap: 10px">
            <div class="wp-csec-title"><q-icon name="format_paint" />Look</div>
            <q-select v-model="rt.coverStyle" :options="coverStyles" emit-value map-options outlined dense class="wp-field" label="Cover Background" :readonly="!canManage" />
            <div class="row q-col-gutter-sm">
              <q-select v-model="rt.headingFont" :options="documentFonts" emit-value map-options outlined dense class="wp-field col-12 col-sm-6" label="Heading Font" :readonly="!canManage" />
              <q-select v-model="rt.bodyFont" :options="documentFonts" emit-value map-options outlined dense class="wp-field col-12 col-sm-6" label="Text Font" :readonly="!canManage" />
            </div>
          </q-card-section>
        </q-card>

        <q-card>
          <q-card-section class="column" style="gap: 10px">
            <div class="wp-csec-title"><q-icon name="edit_note" />Wording</div>
            <PlaceholderHelp />
            <div class="row q-col-gutter-sm">
              <q-input v-model="rt.kicker" class="wp-field col-12 col-sm-6" outlined dense label="Document Type Line" :readonly="!canManage" />
              <q-input v-model="rt.preparedByLabel" class="wp-field col-12 col-sm-3" outlined dense label="“Prepared By” Label" :readonly="!canManage" />
              <q-input v-model="rt.refPrefix" class="wp-field col-12 col-sm-3" outlined dense label="Reference Prefix" :readonly="!canManage" :hint="`e.g. ${rt.refPrefix}000123`" />
            </div>
            <q-input v-model="rt.introText" class="wp-field" outlined dense autogrow type="textarea" label="Introduction Under The Title (Optional)" :readonly="!canManage" />
            <q-input v-model="rt.signatureStatement" class="wp-field" outlined dense autogrow type="textarea" label="Signature Statement (New Reports)" :readonly="!canManage" />
            <q-input v-model="rt.methodText" class="wp-field" outlined dense autogrow type="textarea" :label="`“${rt.headings.method}” Text`" :readonly="!canManage" />
            <q-input v-model="rt.disclaimer" class="wp-field" outlined dense autogrow type="textarea" label="Small Print At The End (Optional)" :readonly="!canManage" />
            <q-input v-model="rt.footerText" class="wp-field" outlined dense label="Footer On Every PDF Page" :readonly="!canManage" />
          </q-card-section>
        </q-card>

        <q-card>
          <q-card-section>
            <div class="wp-csec-title"><q-icon name="title" />Section Headings</div>
            <div class="row q-col-gutter-sm">
              <q-input v-for="h in headingFields" :key="h.key" v-model="rt.headings[h.key]" class="wp-field col-12 col-sm-6" outlined dense
                :label="h.label" :readonly="!canManage" />
            </div>
          </q-card-section>
        </q-card>
      </div>
      <div class="col-12 col-lg-6">
        <div class="wp-csec-title"><q-icon name="visibility" />Preview <span class="text-caption text-grey-6 q-ml-sm">(with example content)</span></div>
        <div class="wp-preview-sticky">
          <div class="wp-preview-scale">
            <FinalReport :run="sampleRun" :b="sampleDoc" paper />
          </div>
        </div>
      </div>
    </div>

    <!-- ===================== Certificate template ===================== -->
    <div v-else-if="tab === 'certificate'" class="wp-stack">
      <div>
        <div class="wp-csec-title"><q-icon name="visibility" />Preview <span class="text-caption text-grey-6 q-ml-sm">(with example content)</span></div>
        <CertificateOfAuthenticity :branding="sampleDoc.branding" :cert="sampleDoc.certificate" :title="sampleDoc.title" :subtitle="sampleDoc.subtitle"
          :signature="sampleDoc.signature" :image-id="null" :report-ref="reportRef(sampleRun, sampleDoc)" class="wp-cert-preview" />
      </div>
      <TemplateSaveBar :dirty="templatesChanged" :can-manage="canManage" :saving="saving === 'templates'" @save="saveTemplates" @reset="resetTemplate('certificate')" />
      <div class="row q-col-gutter-lg">
        <div class="col-12 col-md-4 column" style="gap: 16px">
          <q-card>
            <q-card-section>
              <div class="wp-csec-title"><q-icon name="checklist" />What’s On It</div>
              <div class="column">
                <q-toggle v-model="ct.showLogo" :disable="!canManage" color="primary" label="Company Logo" />
                <q-toggle v-model="ct.showCompanyName" :disable="!canManage" color="primary" label="Company Name" />
                <q-toggle v-model="ct.showProductBrand" :disable="!canManage" color="primary" label="Testimonial Brand" />
                <q-toggle v-model="ct.showPhoto" :disable="!canManage" color="primary" label="Shirt Photo" />
                <q-toggle v-model="ct.showSeal" :disable="!canManage" color="primary" label="Seal" />
                <q-toggle v-model="ct.showContact" :disable="!canManage" color="primary" label="Contact Details In The Small Print" />
              </div>
            </q-card-section>
          </q-card>
          <q-card>
            <q-card-section class="column" style="gap: 10px">
              <div class="wp-csec-title"><q-icon name="format_paint" />Look</div>
              <div class="row q-col-gutter-sm">
                <q-input v-for="c in certColourFields" :key="c.key" v-model="ct[c.key]" class="wp-field col-6" outlined dense :label="c.label" :readonly="!canManage">
                  <template #prepend><span class="wp-swatch" :style="{ background: ct[c.key] }" /></template>
                  <template v-if="canManage" #append>
                    <q-icon name="colorize" class="cursor-pointer">
                      <q-popup-proxy cover transition-show="scale" transition-hide="scale">
                        <q-color v-model="ct[c.key]" no-header-tabs format-model="hex" />
                      </q-popup-proxy>
                    </q-icon>
                  </template>
                </q-input>
              </div>
              <q-select v-model="ct.border" :options="borders" emit-value map-options outlined dense class="wp-field" label="Border" :readonly="!canManage" />
              <q-select v-model="ct.photoShape" :options="photoShapes" emit-value map-options outlined dense class="wp-field" label="Photo Shape" :readonly="!canManage" />
              <q-select v-model="ct.headingFont" :options="documentFonts" emit-value map-options outlined dense class="wp-field" label="Heading Font" :readonly="!canManage" />
              <q-select v-model="ct.bodyFont" :options="documentFonts" emit-value map-options outlined dense class="wp-field" label="Text Font" :readonly="!canManage" />
              <div class="text-caption text-grey-6">The seal and border use the company’s primary colour (Logo &amp; Colours tab).</div>
            </q-card-section>
          </q-card>
        </div>
        <div class="col-12 col-md-8">
          <q-card>
            <q-card-section class="column" style="gap: 10px">
              <div class="wp-csec-title"><q-icon name="edit_note" />Wording</div>
              <PlaceholderHelp />
              <div class="row q-col-gutter-sm">
                <q-input v-model="ct.title" class="wp-field col-12 col-sm-7" outlined dense label="Title" :readonly="!canManage" />
                <q-input v-model="ct.kicker" class="wp-field col-12 col-sm-5" outlined dense label="Line Under The Title" :readonly="!canManage" />
              </div>
              <q-input v-model="ct.statement" class="wp-field" outlined dense autogrow type="textarea" label="Statement (New Certificates)" :readonly="!canManage"
                hint="Each certificate can still be reworded in the report builder" />
              <div class="row q-col-gutter-sm">
                <q-input v-model="ct.commentsLabel" class="wp-field col-12 col-sm-4" outlined dense label="Comments Label" :readonly="!canManage" />
                <q-input v-model="ct.sealText" class="wp-field col-12 col-sm-4" outlined dense autogrow type="textarea" label="Seal Text" :readonly="!canManage" />
                <q-input v-model="ct.signatureLabel" class="wp-field col-12 col-sm-4" outlined dense label="Signature Line (Unsigned)" :readonly="!canManage" />
              </div>
              <div class="row q-col-gutter-sm">
                <q-input v-model="ct.numberPrefix" class="wp-field col-12 col-sm-3" outlined dense label="Number Prefix" :readonly="!canManage" :hint="`e.g. ${ct.numberPrefix}000123`" />
                <q-input v-model="ct.numberLabel" class="wp-field col-12 col-sm-3" outlined dense label="Number Label" :readonly="!canManage" />
                <q-input v-model="ct.issuedLabel" class="wp-field col-12 col-sm-3" outlined dense label="Date Label" :readonly="!canManage" />
                <q-input v-model="ct.reportLabel" class="wp-field col-12 col-sm-3" outlined dense label="Report Label" :readonly="!canManage" />
              </div>
              <q-input v-model="ct.smallPrint" class="wp-field" outlined dense autogrow type="textarea" label="Small Print" :readonly="!canManage" />
            </q-card-section>
          </q-card>
        </div>
      </div>
    </div>

    <!-- ===================== Members ===================== -->
    <q-card v-else-if="tab === 'members'">
      <q-card-section>
        <div class="row items-center q-mb-sm">
          <div class="wp-csec-title q-mb-none"><q-icon name="group" />Members</div>
          <q-space />
          <q-btn v-if="canManage" color="primary" unelevated icon="person_add" label="Add Member" @click="openAdd" />
        </div>
        <div class="text-caption text-grey-6 q-mb-md">
          Everyone here shares the company’s shirts, photo libraries and reports. <b>Admins</b> and <b>owners</b> can also change
          the branding and templates and manage members; only owners can delete the company. To add someone, they need an
          account first: ask them to sign up, then add them by email.
        </div>
        <q-list separator bordered class="rounded-borders">
          <q-item v-for="m in members" :key="m.userId">
            <q-item-section avatar><q-avatar color="primary" text-color="black" size="34px">{{ (m.displayName || m.email || '?')[0].toUpperCase() }}</q-avatar></q-item-section>
            <q-item-section>
              <q-item-label>{{ m.displayName || m.email }} <span v-if="m.userId === auth.user.id" class="text-grey-6">(you)</span></q-item-label>
              <q-item-label caption>{{ m.email }} · joined {{ new Date(m.joinedUtc).toLocaleDateString('en-GB', { dateStyle: 'medium' }) }}</q-item-label>
            </q-item-section>
            <q-item-section side>
              <div class="row items-center no-wrap" style="gap: 6px">
                <q-select v-if="canManage" :model-value="m.role" :options="roles" dense outlined options-dense class="wp-field" style="min-width: 130px"
                  @update:model-value="(r) => setRole(m, r)" />
                <q-badge v-else outline color="primary" :label="m.role" />
                <q-btn v-if="canManage || m.userId === auth.user.id" flat round dense color="negative"
                  :icon="m.userId === auth.user.id ? 'logout' : 'person_remove'" @click="removeMember(m)">
                  <q-tooltip>{{ m.userId === auth.user.id ? 'Leave this company' : 'Remove from the company' }}</q-tooltip>
                </q-btn>
              </div>
            </q-item-section>
          </q-item>
        </q-list>
        <div v-if="company.myRole === 'Owner'" class="q-mt-lg">
          <q-btn flat color="negative" icon="delete_forever" label="Delete This Company" @click="deleteCompany" />
          <div class="text-caption text-grey-6">Only an empty company (no shirts, libraries or reports) can be deleted.</div>
        </div>
      </q-card-section>
    </q-card>

    <q-dialog v-model="addDialog">
      <q-card class="wp-form-card" style="width: 460px; max-width: 94vw">
        <div class="wp-form-head">
          <div>
            <div class="wp-form-title">Add A Member</div>
            <div class="wp-form-sub">They must already have an account.</div>
          </div>
          <q-btn flat round dense icon="close" class="wp-form-close" v-close-popup />
        </div>
        <q-card-section class="wp-form-body column" style="gap: 12px">
          <q-input v-model="add.email" class="wp-field" outlined type="email" label="Their Email" autofocus />
          <q-select v-model="add.role" :options="roles" outlined class="wp-field" label="Role" />
        </q-card-section>
        <div class="wp-form-actions">
          <q-btn flat icon="close" label="Cancel" v-close-popup />
          <q-btn color="primary" unelevated icon="person_add" label="Add" :loading="saving === 'member'" :disable="!add.email.trim()" @click="addMember" />
        </div>
      </q-card>
    </q-dialog>
  </div>
  <PageSkeleton v-else />
</template>

<script setup>
import { ref, computed, watch, onMounted, defineComponent, h } from 'vue'
import { useRouter } from 'vue-router'
import { useQuasar, QBtn, QIcon, QBanner, QChip } from 'quasar'
import { api, dialogButtons } from '../lib.js'
import { auth, refreshMe } from '../auth.js'
import { item, reportRef } from '../reportDoc.js'
import { reportTemplate, certificateTemplate, reportDefaults, certificateDefaults, changedOnly, documentFonts, placeholders, fill } from '../branding.js'
import FinalReport from '../components/FinalReport.vue'
import CertificateOfAuthenticity from '../components/CertificateOfAuthenticity.vue'
import PhotoCropper from '../components/PhotoCropper.vue'

const props = defineProps({ id: String })
const $q = useQuasar()
const router = useRouter()
const tab = ref('details')
const company = ref(null)
const members = ref([])
const form = ref({})
const rt = ref(reportDefaults())      // report template being edited
const ct = ref(certificateDefaults()) // certificate template being edited
const savedTemplates = ref('')
const saving = ref(null)
const canManage = computed(() => !!company.value?.canManage)

const detailKeys = ['name', 'legalName', 'tagline', 'registrationNumber', 'email', 'phone', 'website', 'address', 'primaryColor', 'secondaryColor']
const colourFields = [
  { key: 'primaryColor', label: 'Primary Colour', fallback: '#B8F04A' },
  { key: 'secondaryColor', label: 'Secondary Colour', fallback: '#0A0F0C' },
]
const certColourFields = [{ key: 'paperColor', label: 'Paper' }, { key: 'inkColor', label: 'Text' }]
const coverStyles = [
  { value: 'secondary', label: 'Secondary Brand Colour' }, { value: 'primary', label: 'Primary Brand Colour' },
  { value: 'dark', label: 'Testimonial Dark' }, { value: 'light', label: 'White' },
]
const borders = [{ value: 'double', label: 'Double Line' }, { value: 'single', label: 'Single Line' }, { value: 'none', label: 'No Border' }]
const photoShapes = [{ value: 'circle', label: 'Circle' }, { value: 'rounded', label: 'Rounded Square' }, { value: 'square', label: 'Square' }]
const roles = ['Member', 'Admin', 'Owner']
const headingFields = [
  { key: 'shortAnswer', label: 'The Short Answer' }, { key: 'events', label: 'Where It Was Worn' },
  { key: 'photos', label: 'Photo Evidence' }, { key: 'caveats', label: 'Worth Knowing' },
  { key: 'nextSteps', label: 'Making The Case Stronger' }, { key: 'provenance', label: 'Provenance' },
  { key: 'signed', label: 'Signed' }, { key: 'method', label: 'How This Works' }, { key: 'contact', label: 'Contact' },
]

// The {company}-style words, shown above the wording fields.
const PlaceholderHelp = defineComponent(() => () => h('div', { class: 'wp-placeholders' }, [
  h('span', { class: 'text-caption text-grey-6' }, 'You can use: '),
  ...placeholders.map((p) => h(QChip, { dense: true, square: true, size: 'sm', outline: true, color: 'primary', label: p.key, title: p.help })),
]))
// Save / reset bar for the templates.
const TemplateSaveBar = defineComponent({
  props: { dirty: Boolean, canManage: Boolean, saving: Boolean },
  emits: ['save', 'reset'],
  setup: (p, { emit }) => () => p.canManage ? h(QBanner, { dense: true, rounded: true, class: p.dirty ? 'wp-savebar wp-savebar--dirty' : 'wp-savebar' }, {
    avatar: () => h(QIcon, { name: p.dirty ? 'edit' : 'cloud_done', color: p.dirty ? 'warning' : 'positive' }),
    default: () => (p.dirty ? 'You have unsaved changes to the templates.' : 'Templates saved. New reports and certificates use them.'),
    action: () => [
      h(QBtn, { flat: true, noCaps: true, icon: 'restart_alt', label: 'Reset To Defaults', color: 'grey-6', onClick: () => emit('reset') }),
      h(QBtn, { unelevated: true, icon: 'save', label: 'Save Templates', color: 'primary', loading: p.saving, disable: !p.dirty, onClick: () => emit('save') }),
    ],
  }) : null,
})

const logoUrl = computed(() => `/api/companies/${company.value?.id}/logo?v=${company.value?.logoVersion || ''}`)
const detailsChanged = computed(() => company.value && detailKeys.some((k) => (form.value[k] || '') !== (company.value[k] || '')))
const templatesJson = () => JSON.stringify({ report: changedOnly(reportDefaults(), rt.value), certificate: changedOnly(certificateDefaults(), ct.value) })
const templatesChanged = computed(() => templatesJson() !== savedTemplates.value)

function setCompany(c) {
  company.value = c
  form.value = Object.fromEntries(detailKeys.map((k) => [k, c[k] || '']))
  rt.value = reportTemplate(c.reportTemplate)
  ct.value = certificateTemplate(c.certificateTemplate)
  savedTemplates.value = templatesJson()
}

async function load() {
  setCompany(await api.get(`/api/companies/${props.id}`))
  members.value = await api.get(`/api/companies/${props.id}/members`)
}

// ---- Saving ----
async function saveDetails() {
  if (form.value.primaryColor && !/^#([0-9a-f]{6}|[0-9a-f]{8})$/i.test(form.value.primaryColor)) return
  if (form.value.secondaryColor && !/^#([0-9a-f]{6}|[0-9a-f]{8})$/i.test(form.value.secondaryColor)) return
  saving.value = 'details'
  try {
    const keepTemplates = { rt: rt.value, ct: ct.value }
    setCompany(await api.put(`/api/companies/${props.id}`, form.value))
    // Unsaved template edits survive saving the details.
    rt.value = keepTemplates.rt; ct.value = keepTemplates.ct
    refreshMe()
    $q.notify({ type: 'positive', icon: 'check', message: 'Saved' })
  } finally { saving.value = null }
}
async function saveTemplates() {
  saving.value = 'templates'
  try {
    const keepForm = { ...form.value }
    setCompany(await api.put(`/api/companies/${props.id}/templates`, JSON.parse(templatesJson())))
    form.value = keepForm
    $q.notify({ type: 'positive', icon: 'check', message: 'Templates saved. New reports will use them; use “Reload From Company” in the report builder to update an existing one.' })
  } finally { saving.value = null }
}
function resetTemplate(which) {
  $q.dialog({ title: 'Reset To The Defaults?', message: `This puts the ${which} template back to Testimonial’s standard wording and layout. Nothing is saved until you press “Save Templates”.`,
    ...dialogButtons('Reset', 'restart_alt', 'negative') })
    .onOk(() => { if (which === 'report') rt.value = reportDefaults(); else ct.value = certificateDefaults() })
}

// ---- Logo ----
const over = ref(false)
const logoInput = ref(null)
const logoCrop = ref(null)
function chooseLogo(file) {
  if (!file || !canManage.value) return
  if (!file.type.startsWith('image/')) { $q.notify({ type: 'negative', message: 'That isn’t an image. Please choose a PNG, JPEG or WebP file.' }); return }
  logoCrop.value = file
}
function dropLogo(e) { over.value = false; chooseLogo(e.dataTransfer.files[0]) }
async function uploadLogo(file) {
  if (!file) return
  saving.value = 'logo'
  const fd = new FormData(); fd.append('file', file)
  try {
    const c = await api.putForm(`/api/companies/${props.id}/logo`, fd)
    company.value = { ...company.value, hasLogo: c.hasLogo, logoVersion: c.logoVersion }
    refreshMe()
    $q.notify({ type: 'positive', icon: 'check', message: 'Logo saved' })
  } finally { saving.value = null }
}
function removeLogo() {
  $q.dialog({ title: 'Remove The Logo?', message: 'New reports won’t show a logo. Reports already built keep theirs.', ...dialogButtons('Remove', 'delete', 'negative') })
    .onOk(async () => {
      const c = await api.del(`/api/companies/${props.id}/logo`)
      company.value = { ...company.value, hasLogo: c.hasLogo, logoVersion: c.logoVersion }
      refreshMe()
    })
}

// ---- Members ----
const addDialog = ref(false)
const add = ref({ email: '', role: 'Member' })
function openAdd() { add.value = { email: '', role: 'Member' }; addDialog.value = true }
async function addMember() {
  saving.value = 'member'
  try {
    members.value = await api.post(`/api/companies/${props.id}/members`, { email: add.value.email.trim(), role: add.value.role })
    addDialog.value = false
    $q.notify({ type: 'positive', icon: 'person_add', message: `Added ${add.value.email.trim()}` })
  } finally { saving.value = null }
}
async function setRole(m, role) {
  try { members.value = await api.put(`/api/companies/${props.id}/members/${m.userId}`, { role }) } catch { members.value = [...members.value] }
  if (m.userId === auth.user.id) { await refreshMe(); await load() }
}
function removeMember(m) {
  const self = m.userId === auth.user.id
  $q.dialog({
    title: self ? `Leave ${company.value.name}?` : `Remove ${m.displayName || m.email}?`,
    message: self ? 'You’ll no longer see its shirts, photo libraries and reports.' : 'They’ll no longer see the company’s shirts, photo libraries and reports. Nothing is deleted.',
    ...dialogButtons(self ? 'Leave' : 'Remove', self ? 'logout' : 'person_remove', 'negative'),
  }).onOk(async () => {
    members.value = await api.del(`/api/companies/${props.id}/members/${m.userId}`)
    if (self) { await refreshMe(); router.push('/') }
  })
}
function deleteCompany() {
  $q.dialog({ title: `Delete ${company.value.name}?`, message: 'This can’t be undone. Only an empty company can be deleted.', ...dialogButtons('Delete', 'delete_forever', 'negative') })
    .onOk(async () => { await api.del(`/api/companies/${props.id}`); await refreshMe(); router.push('/') })
}

// ---- Previews: the documents with example content and the settings being edited ----
const today = new Date().toISOString().slice(0, 10)
const sampleRun = { id: 123, companyId: null, finishedUtc: new Date().toISOString(), comparisons: [], games: [], referenceImages: [] }
const sampleDoc = computed(() => {
  const branding = {
    companyId: company.value?.id, name: form.value.name, legalName: form.value.legalName, tagline: form.value.tagline,
    registrationNumber: form.value.registrationNumber, email: form.value.email, phone: form.value.phone, website: form.value.website,
    address: form.value.address, primary: form.value.primaryColor, secondary: form.value.secondaryColor,
    logo: company.value?.hasLogo ? logoUrl.value : '', report: rt.value, certificate: ct.value,
  }
  const doc = {
    title: 'Example Shirt: 2003/04 Home, #9', subtitle: 'Example FC · 2003/04 · Home · #9 · SMITH',
    headline: 'Very likely worn in Example FC v Sample Town, 14 March 2004.',
    includeCover: rt.value.includeCover, includeMethod: rt.value.includeMethod, branding,
    summary: [item('Seven distinctive details match', 'The lettering, a pulled thread under the badge and a crease on the left sleeve all appear in the match photos.')],
    events: [item('Example FC v Sample Town, 14 Mar 2004', 'Three photos from this game show the same details.', { confidence: 'Strong' })],
    photos: [], caveats: [item('', 'Two photos were too blurred to check the sleeve.')], nextSteps: [item('', 'Look for photos of the back of the shirt from the same game.')],
    provenance: [],
    certificate: { issue: true, number: `${ct.value.numberPrefix}000123`, issuedOn: today, game: 'Example FC v Sample Town, 14 March 2004', statement: ct.value.statement },
    signature: { include: true, name: auth.user?.displayName || 'Your Name', role: 'Examiner', date: today, image: '' },
  }
  doc.signature.statement = fill(rt.value.signatureStatement, { company: branding.name, shirt: doc.title, reportRef: reportRef(sampleRun, doc) })
  return doc
})

watch(() => props.id, load)
onMounted(load)
</script>

<style scoped>
.wp-csec-title { display: flex; align-items: center; gap: 8px; font-family: var(--wp-display); font-weight: 700; font-size: 20px; margin-bottom: 12px; }
.wp-csec-title .q-icon { color: var(--q-primary); font-size: 20px; }
.wp-logo-drop { position: relative; display: flex; align-items: center; justify-content: center; height: 180px; padding: 20px; border-radius: 10px;
  background: #fff; border: 2px dashed rgba(0, 0, 0, 0.12); transition: border-color 0.2s, box-shadow 0.2s; }
.wp-logo-drop.cursor-pointer:hover, .wp-logo-drop--over { border-color: var(--q-primary); box-shadow: 0 0 0 4px var(--wp-lime-soft); }
.wp-logo-drop img { max-width: 100%; max-height: 100%; object-fit: contain; }
.wp-logo-empty { text-align: center; color: #5B655F; }
.wp-swatch { display: inline-block; width: 22px; height: 22px; border-radius: 6px; border: 1px solid rgba(255, 255, 255, 0.25); }
.wp-placeholders { display: flex; flex-wrap: wrap; align-items: center; gap: 2px; margin-top: -4px; }
.wp-savebar { background: rgba(61, 214, 140, 0.08); border-left: 4px solid var(--q-positive); }
.wp-savebar--dirty { background: rgba(245, 165, 36, 0.1); border-left-color: var(--q-warning); }
/* The A4 report preview, shrunk to fit beside the settings. */
.wp-preview-sticky { position: sticky; top: 80px; max-height: calc(100vh - 100px); overflow: auto; border-radius: 12px; background: #E9ECE6; padding: 14px; }
.wp-preview-scale { zoom: 0.62; }
.wp-preview-scale--cover { zoom: 0.5; border-radius: 12px; overflow: hidden; }
.wp-preview-cover-only :deep(.wp-final-sheet) { display: none; }
.wp-preview-cover-only :deep(.wp-final-cover) { margin: 0 !important; }
.wp-cert-preview :deep(.wp-cert) { width: min(100%, 1000px); }
/* Block layout: a flex column would squash the certificate preview (its height comes from its width). */
.wp-stack > * + * { margin-top: 16px; }
.wp-stack > .row { margin-top: 0; padding-top: 16px; }
</style>

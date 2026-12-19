<template>
  <div class="page" v-if="profile">
    <Breadcrumbs :items="[{ label: 'My Profile' }]" />
    <PageHeader eyebrow="Account" icon="badge" title="My Profile"
      subtitle="Your details, password and signatures. Your company’s logo, colours and templates are in its settings." />

    <div class="row q-col-gutter-lg">
      <!-- ===== Details + how things are used ===== -->
      <div class="col-12 col-lg-4">
        <q-card class="q-mb-lg">
          <q-card-section>
            <div class="wp-psec-title"><q-icon name="person" />Your Details</div>
            <q-form class="column" style="gap: 10px" @submit.prevent="saveDetails">
              <q-input v-model="form.displayName" class="wp-field" outlined label="Your Name" hint="Fills in the name under your signature" />
              <q-input :model-value="profile.email" class="wp-field" outlined label="Email" readonly hint="The email you sign in with" />
              <div class="row justify-end q-mt-sm">
                <q-btn color="primary" unelevated icon="save" label="Save Details" type="submit" :loading="saving === 'details'" :disable="!detailsChanged" />
              </div>
            </q-form>
          </q-card-section>
        </q-card>

        <ChangePasswordCard class="q-mb-lg" />

        <q-card>
          <q-card-section>
            <div class="wp-psec-title"><q-icon name="tune" />On New Reports</div>
            <div class="text-caption text-grey-6 q-mb-sm">
              What the report builder starts with. You can still change any of it on each report.
            </div>
            <q-list>
              <q-item tag="label" class="q-px-none">
                <q-item-section>
                  <q-item-label>Sign With My Default Signature</q-item-label>
                  <q-item-label caption>New reports are signed automatically, ready to check and download.</q-item-label>
                </q-item-section>
                <q-item-section side><q-toggle v-model="form.useDefaultSignature" color="primary" @update:model-value="saveSettings" /></q-item-section>
              </q-item>
            </q-list>
          </q-card-section>
        </q-card>
      </div>

      <!-- ===== Company branding (moved here from the profile) and signatures ===== -->
      <div class="col-12 col-lg-8">
        <q-card class="q-mb-lg">
          <q-card-section class="row items-center no-wrap" style="gap: 14px">
            <q-icon name="business" size="32px" color="primary" />
            <div class="col">
              <div class="text-weight-bold">Your Logo, Colours And Templates Belong To Your Company</div>
              <div class="text-caption text-grey-6">
                Reports and certificates use the branding of the company they belong to<span v-if="company">, currently {{ company.name }}</span>.
              </div>
            </div>
            <q-btn v-if="company" color="primary" unelevated no-caps icon="tune" label="Company Branding" :to="`/company/${company.id}`" />
          </q-card-section>
        </q-card>

        <!-- ===== Signatures ===== -->
        <q-card>
          <q-card-section>
            <div class="row items-center q-mb-sm">
              <div class="wp-psec-title q-mb-none"><q-icon name="draw" />Your Signatures</div>
              <q-space />
              <q-btn color="primary" unelevated icon="add" label="Add Signature" @click="openAdd" />
            </div>
            <div class="text-caption text-grey-6 q-mb-md">
              Keep as many as you like, for example your full signature and your initials, or one for each person who signs.
              The default is used automatically on new reports. In the report builder you can pick any of them.
            </div>

            <EmptyState v-if="!profile.signatures.length" icon="draw" title="Add Your First Signature"
              text="Draw it here, or upload a photo or scan of it on white paper. We'll remove the paper background for you.">
              <q-btn color="primary" unelevated icon="add" label="Add Signature" @click="openAdd" />
            </EmptyState>

            <div v-else class="wp-sigs">
              <div v-for="s in profile.signatures" :key="s.id" class="wp-sig" :class="{ 'wp-sig--default': s.isDefault }">
                <div class="wp-sig-paper"><img :src="`/api/profile/signatures/${s.id}/file`" :alt="s.label" /></div>
                <div class="wp-sig-body">
                  <div class="row items-center no-wrap">
                    <div class="wp-sig-label ellipsis">{{ s.label }}</div>
                    <q-badge v-if="s.isDefault" color="primary" label="Default" class="q-ml-sm" />
                  </div>
                  <div class="text-caption text-grey-5 ellipsis">{{ [s.signerName, s.signerRole].filter(Boolean).join(' · ') || 'No name or role' }}</div>
                </div>
                <div class="wp-sig-actions">
                  <q-btn v-if="!s.isDefault" flat dense no-caps size="sm" icon="star_outline" label="Make Default" @click="makeDefault(s)" />
                  <q-space />
                  <q-btn flat dense round size="sm" icon="edit" @click="openEdit(s)"><q-tooltip>Edit</q-tooltip></q-btn>
                  <q-btn flat dense round size="sm" icon="delete" color="negative" @click="removeSignature(s)"><q-tooltip>Delete</q-tooltip></q-btn>
                </div>
              </div>
            </div>
          </q-card-section>
        </q-card>
      </div>
    </div>

    <!-- ===== Add / edit a signature ===== -->
    <q-dialog v-model="sigDialog" :persistent="saving === 'sig'">
      <q-card class="wp-form-card" style="width: 620px; max-width: 94vw">
        <div class="wp-form-head">
          <div>
            <div class="wp-form-title">{{ sig.id ? 'Edit Signature' : 'Add A Signature' }}</div>
            <div class="wp-form-sub">{{ sig.id ? 'Change its name, or who it belongs to.' : 'Draw it, or upload a photo or scan of it.' }}</div>
          </div>
          <q-btn flat round dense icon="close" class="wp-form-close" v-close-popup />
        </div>
        <q-card-section class="wp-form-body column" style="gap: 12px">
          <template v-if="!sig.id">
            <q-btn-toggle v-model="sig.mode" spread no-caps unelevated toggle-color="primary" color="white" class="wp-view-toggle" :options="[
              { label: 'Draw It', value: 'draw', icon: 'gesture' },
              { label: 'Upload An Image', value: 'upload', icon: 'upload' }]" />
            <SignaturePad v-if="sig.mode === 'draw'" v-model="sig.drawn" />
            <template v-else>
              <div class="wp-logo-drop wp-sig-drop" :class="{ 'wp-logo-drop--over': over === 'sig' }"
                @click="sigInput.click()" @dragover.prevent="over = 'sig'" @dragleave="over = null" @drop.prevent="dropSig">
                <img v-if="sig.preview" :src="sig.preview" alt="" />
                <div v-else class="wp-logo-empty">
                  <q-icon name="add_photo_alternate" size="32px" />
                  <div class="text-weight-bold q-mt-xs">Drop A Photo Or Scan Here</div>
                  <div class="text-caption">or click to choose a file</div>
                </div>
              </div>
              <input ref="sigInput" type="file" accept="image/png,image/jpeg,image/webp" hidden @change="(e) => { chooseSig(e.target.files[0]); e.target.value = '' }" />
              <PhotoCropper :file="sigCrop" title="Crop Your Signature" skippable @done="(f) => { sigCrop = null; pickSig(f) }" @cancel="sigCrop = null" />
              <q-checkbox v-model="sig.removeBackground" dense color="primary" label="Remove The Paper Background">
                <q-tooltip max-width="260px">Makes the paper transparent and keeps just the ink, so the signature sits cleanly on the report. Untick it if your image already has a transparent background.</q-tooltip>
              </q-checkbox>
            </template>
          </template>
          <div v-else class="wp-sig-paper wp-sig-paper--big"><img :src="`/api/profile/signatures/${sig.id}/file`" alt="" /></div>

          <q-input v-model="sig.label" class="wp-field" outlined label="Name For This Signature" placeholder="Full Signature"
            :error="!!sigError.label" :error-message="sigError.label" @update:model-value="sigError.label = ''" />
          <div class="row q-col-gutter-sm">
            <q-input v-model="sig.signerName" class="wp-field col-12 col-sm-6" outlined label="Name Printed Under It" :placeholder="profile.displayName || ''"
              hint="Your full name: needed to sign off authentication reports" />
            <q-input v-model="sig.signerRole" class="wp-field col-12 col-sm-6" outlined label="Role" placeholder="Owner, Examiner…"
              hint="Needed to sign off authentication reports" />
          </div>
          <q-checkbox v-if="!sig.id || !sig.wasDefault" v-model="sig.isDefault" dense color="primary" label="Make This My Default Signature" />
          <div v-if="sigError.image" class="wp-auth-alert"><q-icon name="error_outline" size="20px" /><div>{{ sigError.image }}</div></div>
        </q-card-section>
        <div class="wp-form-actions">
          <q-btn flat icon="close" label="Cancel" v-close-popup />
          <q-btn color="primary" unelevated icon="save" :label="sig.id ? 'Save Changes' : 'Save Signature'" :loading="saving === 'sig'" @click="saveSignature" />
        </div>
      </q-card>
    </q-dialog>
  </div>
  <PageSkeleton v-else />
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { useQuasar } from 'quasar'
import { api, dialogButtons } from '../lib.js'
import { auth, currentCompany } from '../auth.js'
import ChangePasswordCard from '../components/ChangePasswordCard.vue'
import SignaturePad from '../components/SignaturePad.vue'
import PhotoCropper from '../components/PhotoCropper.vue'

const $q = useQuasar()
const profile = ref(null)
const form = ref({})
const saving = ref(null)
const over = ref(null)
const sigInput = ref(null)
const sigDialog = ref(false)
const sig = ref({})
const sigError = ref({})

const company = computed(() => currentCompany())
const detailsChanged = computed(() => (form.value.displayName || '') !== (profile.value.displayName || ''))

function setProfile(p) {
  profile.value = p
  form.value = { displayName: p.displayName || '', useDefaultSignature: p.useDefaultSignature }
  if (auth.user) auth.user.displayName = p.displayName
}
const payload = () => ({ ...form.value })

async function saveDetails() {
  saving.value = 'details'
  try { setProfile(await api.put('/api/profile', payload())); $q.notify({ type: 'positive', icon: 'check', message: 'Your details are saved' }) }
  finally { saving.value = null }
}
async function saveSettings() {
  // Keep any unsaved name edits as they are; save just the switches against the saved details.
  const keep = { displayName: form.value.displayName }
  const p = await api.put('/api/profile', { ...payload(), displayName: profile.value.displayName })
  setProfile(p)
  form.value = { ...form.value, ...keep }
  $q.notify({ type: 'positive', icon: 'check', message: 'Saved', timeout: 1200 })
}

// ---- Signatures ----
function openAdd() {
  sig.value = { mode: 'draw', drawn: '', file: null, preview: '', removeBackground: true,
    label: profile.value.signatures.length ? '' : 'Full Signature', signerName: profile.value.displayName || '', signerRole: '',
    isDefault: !profile.value.signatures.length }
  sigError.value = {}
  sigDialog.value = true
}
function openEdit(s) {
  sig.value = { id: s.id, label: s.label, signerName: s.signerName || '', signerRole: s.signerRole || '', isDefault: s.isDefault, wasDefault: s.isDefault }
  sigError.value = {}
  sigDialog.value = true
}
function pickSig(file) {
  if (!file) return
  if (!file.type.startsWith('image/')) { sigError.value = { image: 'That isn’t an image. Please choose a PNG, JPEG or WebP file.' }; return }
  sigError.value = {}
  sig.value.file = file
  sig.value.preview = URL.createObjectURL(file)
}
// Choosing or dropping a signature image opens the cropper first.
const sigCrop = ref(null)
function chooseSig(file) {
  if (!file) return
  if (!file.type.startsWith('image/')) { sigError.value = { image: 'That isn’t an image. Please choose a PNG, JPEG or WebP file.' }; return }
  sigCrop.value = file
}
function dropSig(e) { over.value = null; chooseSig(e.dataTransfer.files[0]) }

async function saveSignature() {
  const s = sig.value
  sigError.value = {}
  if (!s.label?.trim()) sigError.value.label = 'Give it a name, e.g. “Full Signature” or “Initials”'
  if (!s.id && s.mode === 'draw' && !s.drawn) sigError.value.image = 'Sign in the box first.'
  if (!s.id && s.mode === 'upload' && !s.file) sigError.value.image = 'Choose an image of your signature first.'
  if (Object.keys(sigError.value).length) return
  saving.value = 'sig'
  try {
    if (s.id) {
      setProfile(await api.put(`/api/profile/signatures/${s.id}`, { label: s.label, signerName: s.signerName, signerRole: s.signerRole, isDefault: s.isDefault }))
    } else {
      const fd = new FormData()
      if (s.mode === 'draw') fd.append('drawn', s.drawn)
      else { fd.append('file', s.file); fd.append('removeBackground', s.removeBackground ? 'true' : 'false') }
      fd.append('label', s.label); fd.append('signerName', s.signerName || ''); fd.append('signerRole', s.signerRole || '')
      fd.append('isDefault', s.isDefault ? 'true' : 'false')
      // Show problems with the image in the dialog, not as a toast.
      const res = await fetch('/api/profile/signatures', { method: 'POST', body: fd })
      if (!res.ok) { sigError.value = { image: (await res.text()) || 'That signature couldn’t be saved. Please try again.' }; return }
      setProfile(await res.json())
    }
    sigDialog.value = false
    $q.notify({ type: 'positive', icon: 'check', message: s.id ? 'Signature updated' : 'Signature saved' })
  } finally { saving.value = null }
}
async function makeDefault(s) {
  setProfile(await api.put(`/api/profile/signatures/${s.id}`, { label: s.label, signerName: s.signerName, signerRole: s.signerRole, isDefault: true }))
  $q.notify({ type: 'positive', icon: 'star', message: `“${s.label}” is now your default signature` })
}
function removeSignature(s) {
  $q.dialog({ title: `Delete “${s.label}”?`, message: 'Reports you’ve already signed with it keep their signature.', ...dialogButtons('Delete', 'delete', 'negative') })
    .onOk(async () => setProfile(await api.del(`/api/profile/signatures/${s.id}`)))
}

onMounted(async () => setProfile(await api.get('/api/profile')))
</script>

<style scoped>
.wp-psec-title { display: flex; align-items: center; gap: 8px; font-family: var(--wp-display); font-weight: 700; font-size: 22px; margin-bottom: 12px; }
.wp-psec-title .q-icon { color: var(--q-primary); font-size: 22px; }
/* Logos and signatures are shown on white, the way they'll print. */
.wp-logo-drop { position: relative; display: flex; align-items: center; justify-content: center; height: 200px; padding: 20px; border-radius: 10px;
  background: #fff; border: 2px dashed rgba(0, 0, 0, 0.12); cursor: pointer; transition: border-color 0.2s, box-shadow 0.2s; }
.wp-logo-drop:hover, .wp-logo-drop--over { border-color: var(--q-primary); box-shadow: 0 0 0 4px var(--wp-lime-soft); }
.wp-logo-drop img { max-width: 100%; max-height: 100%; object-fit: contain; }
.wp-logo-empty { text-align: center; color: #5B655F; }
.wp-sig-drop { height: 170px; }
.wp-sigs { display: grid; grid-template-columns: repeat(auto-fill, minmax(240px, 1fr)); gap: 12px; }
.wp-sig { border: 1px solid var(--wp-line); border-radius: 10px; overflow: hidden; background: var(--wp-surface-2); display: flex; flex-direction: column; }
.wp-sig--default { border-color: rgba(var(--wp-lime-rgb), 0.55); box-shadow: 0 0 0 1px rgba(var(--wp-lime-rgb), 0.3); }
.wp-sig-paper { height: 110px; background: #fff; display: flex; align-items: center; justify-content: center; padding: 12px 16px; }
.wp-sig-paper img { max-width: 100%; max-height: 100%; object-fit: contain; }
.wp-sig-paper--big { height: 150px; border-radius: 10px; }
.wp-sig-body { padding: 10px 12px 4px; }
.wp-sig-label { font-weight: 600; }
.wp-sig-actions { display: flex; align-items: center; gap: 2px; padding: 2px 6px 6px; }
</style>

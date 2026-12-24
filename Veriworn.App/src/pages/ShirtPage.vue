<template>
  <div class="page" v-if="shirt">
    <Breadcrumbs :items="[{ label: 'Shirts', to: companyPath('/shirts') }, { label: shirt.title || `Shirt #${shirt.id}` }]" />
    <PageHeader back="/" icon="checkroom" :title="shirt.title || `Shirt #${shirt.id}`" :image="shirtCover(shirt)" :issued="shirt"
      :subtitle="[shirt.club, shirt.season, shirt.kitType, shirt.playerName, shirt.squadNumber && `#${shirt.squadNumber}`].filter(Boolean).join(' · ') || 'Add the shirt’s details and photos, then search for the games it was worn in.'">
      <q-btn flat color="negative" icon="delete" label="Delete" @click="remove" />
      <q-btn v-if="canManageCompany()" outline color="primary" icon="smart_toy" label="AI Log" @click="aiLog = { shirtId: shirt.id }">
        <q-tooltip max-width="260px">Every request sent to the AI for this shirt (its fingerprint and all its results) and what came back.</q-tooltip>
      </q-btn>
      <q-btn v-if="shirt.issuedReference" outline color="primary" icon="workspace_premium" label="Certificate & Report" :to="companyPath(`/shirts/${shirt.id}/setup/documents`)" />
      <q-btn color="primary" unelevated icon="photo_library" label="Search Library" @click="runDialog = true" :disable="!shirt.images.length">
        <q-tooltip v-if="!shirt.images.length">Add photos of the shirt first</q-tooltip>
      </q-btn>
    </PageHeader>

    <div class="row q-col-gutter-md">
      <!-- Details -->
      <div class="col-12 col-md-4">
        <q-card>
          <q-card-section class="text-subtitle1 text-weight-medium row items-center"><span class="wp-sec-icon wp-sec-icon--sm q-mr-sm"><q-icon name="checkroom" /></span>Shirt Details</q-card-section>
          <q-card-section class="q-pt-none wp-edit-fields">
            <q-input dense outlined class="wp-field" v-model="form.title" label="Title" />
            <q-checkbox v-model="form.isCountry" dense color="primary" label="National Team (Country) Shirt" @update:model-value="clubOrCountryChanged" />
            <q-select dense outlined class="wp-field" v-model="form.club" :label="form.isCountry ? 'Country' : 'Club'"
              use-input input-debounce="0" :options="clubOptions" @filter="filterClubs"
              new-value-mode="add-unique" fill-input hide-selected clearable>
              <template #prepend><ClubSwatch v-if="form.club" :club="form.club" :size="14" /></template>
              <template #option="scope">
                <q-item v-bind="scope.itemProps">
                  <q-item-section avatar style="min-width: 0"><ClubSwatch :club="scope.opt" /></q-item-section>
                  <q-item-section>{{ scope.opt }}</q-item-section>
                </q-item>
              </template>
            </q-select>
            <div class="row q-col-gutter-sm">
              <q-select class="col-6 wp-field" dense outlined v-model="form.season" label="Season" :options="seasons" clearable options-dense />
              <q-select class="col-6 wp-field" dense outlined v-model="form.kitType" label="Kit" :options="lookups.kitTypes" clearable />
            </div>
            <q-select dense outlined class="wp-field" v-model="form.manufacturer" label="Manufacturer"
              use-input input-debounce="0" :options="mfrOptions" @filter="filterMfr"
              new-value-mode="add-unique" fill-input hide-selected clearable />
            <div class="row q-col-gutter-sm">
              <q-input class="col-6 wp-field" dense outlined v-model="form.playerName" label="Player" />
              <q-input class="col-6 wp-field" dense outlined v-model="form.squadNumber" label="Squad Number" />
            </div>
            <div class="row q-col-gutter-sm">
              <q-input class="col-6 wp-field" dense outlined v-model="form.nameOnBack" label="Name On Back" input-class="text-uppercase" />
              <q-select class="col-6 wp-field" dense outlined v-model="form.sleeveLength" label="Sleeves" :options="sleeveOptions"
                emit-value map-options clearable />
            </div>
            <div class="text-caption text-grey-5">Players in match photos whose shirt has the other sleeve length are ruled out automatically. A short sleeve over a long base layer counts as short. Left blank, it's read from the photos when the shirt is analysed.</div>
            <AiLookFor v-model="form.notes" compact :error="v.error('notes')" :error-message="v.message('notes')"
              :analysed="shirt.fingerprintStatus === 'Ready'" @blur="v.touch('notes')" />
          </q-card-section>
          <q-card-actions align="right"><q-btn flat color="primary" icon="save" label="Save Details" @click="save" /></q-card-actions>
        </q-card>
      </div>

      <!-- Reference photos -->
      <div class="col-12 col-md-8">
        <q-card>
          <q-card-section class="row items-center">
            <div class="text-subtitle1 text-weight-medium row items-center"><span class="wp-sec-icon wp-sec-icon--sm q-mr-sm"><q-icon name="photo_library" /></span>Reference Photos</div>
            <q-space />
            <q-select dense outlined v-model="uploadView" :options="views" :option-label="viewLabel" label="View" style="width: 190px" class="q-mr-sm" />
            <q-btn color="primary" unelevated icon="upload" label="Add Photos" @click="fileInput.click()" :loading="uploading" />
            <input ref="fileInput" type="file" accept="image/*" multiple hidden @change="queuePhotos" />
          </q-card-section>
          <q-card-section class="q-pt-none">
            <!-- Chosen photos wait here so they can be cropped before they're uploaded -->
            <div v-if="pending.length" class="wp-pending">
              <div class="row items-center q-mb-sm">
                <q-icon name="schedule_send" color="primary" size="20px" class="q-mr-sm" />
                <div class="text-weight-bold">Ready To Upload ({{ pending.length }})</div>
                <div class="text-caption text-grey-5 q-ml-sm gt-xs">Crop any of them first if you like: just the shirt, without the background.</div>
                <q-space />
                <q-btn flat dense no-caps icon="close" label="Cancel" class="q-mr-xs" :disable="uploading" @click="clearPending" />
                <q-btn color="primary" unelevated dense no-caps icon="upload" class="q-px-md" :loading="uploading"
                  :label="`Upload ${pending.length} Photo${pending.length === 1 ? '' : 's'}`" @click="uploadPending" />
              </div>
              <div class="wp-pending-grid">
                <div v-for="(p, i) in pending" :key="p.key" class="wp-pending-item">
                  <img :src="p.url" alt="" @click="cropIndex = i" />
                  <q-badge v-if="p.cropped" color="primary" label="Cropped" class="wp-pending-badge" />
                  <div class="wp-pending-actions">
                    <q-select v-model="p.view" :options="views" :option-label="viewLabel" dense borderless options-dense class="wp-pending-view" />
                    <q-btn flat dense round size="sm" icon="crop" @click="cropIndex = i"><q-tooltip>Crop</q-tooltip></q-btn>
                    <q-btn flat dense round size="sm" icon="close" color="negative" @click="removePending(i)"><q-tooltip>Don't Upload This One</q-tooltip></q-btn>
                  </div>
                </div>
              </div>
            </div>
            <!-- Crop or rotate a photo that's already uploaded: the server applies it and moves the detail boxes too -->
            <PhotoCropper :file="editing?.file || null" title="Crop Or Rotate This Photo" geometry-only :note="editing?.note"
              @done="(_, g) => saveEdit(g)" @cancel="editing = null" />
            <PhotoCropper :file="cropIndex !== null ? pending[cropIndex]?.file : null" title="Crop Shirt Photo"
              @done="cropped" @cancel="cropIndex = null" />

            <div class="text-caption text-grey-5 q-mb-sm">
              Best results: sharp, evenly lit photos of the front, back, both sides and close-ups of the name, number, badge,
              sponsor and any marks. Photograph the shirt flat and, if possible, on a mannequin too (closer to how it looks when worn).
            </div>
            <!-- Photo check: size, sharpness, lighting and missing views, measured in code (no AI cost) -->
            <div v-if="photoAdvice.length" class="wp-photo-advice q-mb-md">
              <div class="row items-center q-mb-xs">
                <q-icon name="tips_and_updates" color="warning" size="20px" class="q-mr-sm" />
                <div class="text-weight-bold">Better Photos Mean Better Matching</div>
              </div>
              <ul class="q-my-none q-pl-lg">
                <li v-for="(a, i) in photoAdvice" :key="i" class="text-body2">{{ a }}</li>
              </ul>
            </div>
            <div class="row q-col-gutter-sm">
              <div v-for="(img, i) in shirt.images" :key="img.id" class="col-6 col-sm-4 col-md-3">
                <div class="wp-photo-tile cursor-pointer" style="position: relative" @click="viewerIndex = i">
                  <q-badge v-if="img.id === defaultImageId" color="primary" label="Thumbnail" style="position: absolute; top: 6px; left: 6px; z-index: 1" />
                  <q-badge v-if="problemsFor(img.id).length" color="warning" text-color="white" style="position: absolute; top: 6px; right: 6px; z-index: 1">
                    <q-icon name="warning" size="14px" class="q-mr-xs" />Check
                    <q-tooltip max-width="280px"><div v-for="(p, k) in problemsFor(img.id)" :key="k">{{ p }}</div></q-tooltip>
                  </q-badge>
                  <!-- contain, not cover: the whole photo is shown at its own aspect ratio -->
                  <q-img :src="apiUrl(`/api/shirt-images/${img.id}/file${ver(img.id)}`)" ratio="1" fit="contain" class="wp-photo-tile-img" />
                  <div class="row items-center q-px-sm q-py-xs">
                    <span class="text-caption text-weight-medium">{{ viewLabel(img.view) }}</span>
                    <q-space />
                    <q-btn flat dense round size="sm" :icon="img.id === defaultImageId ? 'star' : 'star_border'"
                      :color="img.id === defaultImageId ? 'primary' : 'grey-7'" @click.stop="makeDefault(img)">
                      <q-tooltip>{{ img.id === defaultImageId ? 'This photo is the shirt’s thumbnail' : 'Use as the shirt’s thumbnail' }}</q-tooltip>
                    </q-btn>
                    <q-btn flat dense round size="sm" icon="crop" color="grey-7" :loading="editingId === img.id" @click.stop="startEdit(img)">
                      <q-tooltip>Crop or rotate this photo</q-tooltip>
                    </q-btn>
                    <q-btn flat dense round size="sm" icon="close" @click.stop="removeImage(img)"><q-tooltip>Remove photo</q-tooltip></q-btn>
                  </div>
                </div>
              </div>
              <div v-if="!shirt.images.length" class="col-12 text-grey-6 q-pa-lg text-center">No photos yet.</div>
            </div>
          </q-card-section>
        </q-card>
      </div>

      <!-- Identifying details -->
      <div class="col-12">
        <q-card>
          <q-card-section class="row items-center">
            <div>
              <div class="text-subtitle1 text-weight-medium row items-center"><span class="wp-sec-icon wp-sec-icon--sm q-mr-sm"><q-icon name="fingerprint" /></span>What Identifies This Shirt</div>
              <div class="text-caption text-grey-5">
                The details that identify this individual shirt. Marks, damage, print flaws and where a
                random pattern falls carry the most weight; where the badge, sponsor, name or number sits counts for little. Edit, verify or add your own — verified and manual
                details are kept when the shirt is re-analysed. This happens automatically when you find matches.
              </div>
            </div>
            <q-space />
            <q-btn flat icon="add" label="Add Detail" @click="editFeature()" class="q-mr-sm" />
            <q-btn outline color="primary" icon="auto_awesome" :label="shirt.fingerprintStatus === 'Ready' ? 'Re-Analyse' : 'Analyse Shirt'"
                   :loading="building" :disable="!shirt.images.length" @click="buildFingerprint" />
          </q-card-section>
          <q-card-section v-if="shirt.fingerprintError" class="q-pt-none text-negative">{{ shirt.fingerprintError }}</q-card-section>
          <q-card-section v-if="shirt.observedKit" class="q-pt-none">
            <div class="wp-panel rounded-borders q-pa-sm text-body2">
              <q-icon name="visibility" class="q-mr-xs" /><b>Kit seen in the photos:</b> {{ shirt.observedKit }}
              <div class="text-caption text-grey-5">Searches use this. If it disagrees with the details you typed, the photos win.</div>
            </div>
          </q-card-section>
          <q-card-section v-if="shirt.fingerprintSummary" class="q-pt-none pre-wrap text-body2">{{ shirt.fingerprintSummary }}</q-card-section>
          <q-table flat class="wp-table" :rows="shirt.features" :columns="featureColumns" row-key="id" :pagination="{ rowsPerPage: 10 }" :rows-per-page-options="[10, 25, 50, 0]"
                   no-data-label="No details yet — analyse the shirt or add them by hand.">
            <template #body-cell-permanence="p">
              <q-td :props="p"><q-badge :color="permColor(p.value)">{{ splitWords(p.value) }}</q-badge></q-td>
            </template>
            <template #body-cell-description="p">
              <q-td :props="p" style="white-space: normal; min-width: 320px" :class="{ 'text-strike text-grey-6': p.row.disabled }">
                {{ p.value }}
                <q-icon v-if="p.row.userVerified" name="verified" color="positive" class="q-ml-xs"><q-tooltip>Verified by examiner</q-tooltip></q-icon>
                <q-icon v-if="p.row.createdByUser" name="person" color="primary" class="q-ml-xs"><q-tooltip>Added by hand</q-tooltip></q-icon>
              </q-td>
            </template>
            <template #body-cell-actions="p">
              <q-td :props="p" style="white-space: nowrap">
                <q-btn v-if="p.row.refImageId && p.row.refBox" flat dense round icon="center_focus_strong" size="sm" @click="locate(p.row)">
                  <q-tooltip>Show on the reference photo</q-tooltip>
                </q-btn>
                <q-btn flat dense round icon="edit" size="sm" @click="editFeature(p.row)" />
              </q-td>
            </template>
          </q-table>
        </q-card>
      </div>
      <div v-if="GRADING_ENABLED" class="col-12">
        <GradingPanel :shirt-id="shirt.id" />
      </div>

      <div class="col-12">
        <ShirtDocuments :shirt-id="Number(shirt.id)" />
      </div>

      <div class="col-12">
        <q-card>
          <q-card-section class="row items-center">
            <div>
              <div class="text-subtitle1 text-weight-medium row items-center"><span class="wp-sec-icon wp-sec-icon--sm q-mr-sm"><q-icon name="fact_check" /></span>Results For This Shirt</div>
              <div class="text-caption text-grey-6">Every photo-library search for this shirt, newest first.</div>
            </div>
            <q-space />
            <q-btn flat color="primary" icon="photo_library" label="New Search" @click="runDialog = true" :disable="!shirt.images.length" />
          </q-card-section>
          <q-table flat class="wp-table wp-table--links" :rows="reports" :columns="reportColumns" row-key="id" :pagination="{ rowsPerPage: 10 }"
                   :rows-per-page-options="[10, 25, 0]" no-data-label="No results yet. Use Search Library to search for the games this shirt was worn in.">
            <template #body-cell-id="p">
              <q-td :props="p"><router-link :to="companyPath(`/results/${p.row.id}`)" class="text-weight-medium wp-stretch">Results #{{ p.row.id }}</router-link></q-td>
            </template>
            <template #body-cell-status="p">
              <q-td :props="p">
                <q-badge :color="reportStatusColor(p.value)">{{ p.value }}</q-badge>
                <q-spinner-dots v-if="!reportFinished(p.row)" color="primary" size="16px" class="q-ml-xs" />
              </q-td>
            </template>
            <template #body-cell-matches="p">
              <q-td :props="p">
                <span v-if="reportFinished(p.row)" :class="p.value ? 'text-weight-bold text-primary' : 'text-grey-6'">{{ p.value }}</span>
                <span v-else class="text-grey-5">—</span>
              </q-td>
            </template>
            <template #body-cell-actions="p">
              <q-td :props="p" class="text-right">
                <q-btn flat round dense size="sm" icon="chevron_right" color="primary" class="wp-above" aria-label="Open the results" :to="companyPath(`/results/${p.row.id}`)"><q-tooltip>Open the results</q-tooltip></q-btn>
              </q-td>
            </template>
          </q-table>
        </q-card>
      </div>
    </div>

    <!-- Feature edit dialog -->
    <q-dialog v-model="featureDialog">
      <q-card style="min-width: 480px">
        <q-card-section class="text-h6">{{ featureForm.id ? `Feature #${featureForm.id}` : 'New Feature' }}</q-card-section>
        <q-card-section class="q-gutter-sm">
          <div class="row q-col-gutter-sm">
            <q-select class="col-6" v-model="featureForm.category" :options="categories" label="Category" :option-label="splitWords" />
            <q-select class="col-6" v-model="featureForm.permanence" :options="permanences" label="Permanence" :option-label="splitWords" />
          </div>
          <q-input v-model="featureForm.region" label="Where (Relative To Seams, Collar, Lettering...)" />
          <q-input v-model="featureForm.description" label="What" type="textarea" autogrow />
          <q-select v-model="featureForm.area" :options="FEATURE_AREAS" emit-value map-options label="Comparison Area" hint="Only these areas are compared. Kit design is the same on every shirt, so it never counts towards a match." />
          <q-select v-model="featureForm.bestViewsList" :options="angles" multiple label="Visible From" />
          <q-toggle v-model="featureForm.userVerified" label="Verified By Examiner" />
          <q-toggle v-model="featureForm.disabled" label="Exclude From Matching" />
        </q-card-section>
        <q-card-actions>
          <q-btn v-if="featureForm.id" flat color="negative" icon="delete" label="Delete" @click="deleteFeature" />
          <q-space />
          <q-btn flat icon="close" label="Cancel" v-close-popup />
          <q-btn color="primary" unelevated icon="save" label="Save" @click="saveFeature" :disable="!featureForm.description" />
        </q-card-actions>
      </q-card>
    </q-dialog>

    <!-- Find matches dialog -->
    <q-dialog v-model="runDialog">
      <q-card class="wp-form-card" style="width: 560px; max-width: 94vw">
        <div class="wp-form-head">
          <div>
            <div class="wp-form-title">Search Library</div>
            <div class="wp-form-sub">Give us the match photos to search. The games should all be from the same season as the shirt. We'll read the shirt and check every candidate for you.</div>
          </div>
          <q-btn flat round dense icon="close" class="wp-form-close" v-close-popup />
        </div>

        <q-card-section class="wp-form-body">
          <q-btn-toggle v-model="source" spread no-caps unelevated toggle-color="primary" color="white" text-color="grey-7"
            class="wp-view-toggle q-mb-md" :options="[
              { label: 'Upload Your Own Photos', value: 'upload', icon: 'cloud_upload' },
              { label: 'Use A Saved Set', value: 'existing', icon: 'photo_library' }]" />

          <div v-if="source === 'upload'">
            <MatchPhotoPicker v-model="matchFiles" confirm />
            <div v-if="uploadProgress !== null" class="q-mt-md">
              <div class="text-caption text-grey-7 q-mb-xs">{{ uploadStage }}</div>
              <q-linear-progress :value="uploadProgress" color="primary" rounded size="8px" />
            </div>
          </div>
          <div v-else>
            <q-select class="wp-field" outlined v-model="libraryId" :options="libraries" option-value="id" option-label="name"
              emit-value map-options label="Saved Photo Set" />
            <div v-if="!libraries.length" class="text-caption text-grey-5 q-mt-sm">
              No saved sets yet — switch to “Upload your own photos”.
            </div>
            <LibraryPhotoViews :library-id="libraryId" class="q-mt-sm" />
          </div>

          <q-select class="wp-field q-mt-md" outlined v-model="model" :options="AI_MODELS" emit-value map-options label="AI Model"
                    hint="Used to study the shirt, check each candidate in detail and write the summary.">
            <template #option="scope">
              <q-item v-bind="scope.itemProps">
                <q-item-section>
                  <q-item-label>{{ scope.opt.label }}</q-item-label>
                  <q-item-label caption>{{ scope.opt.caption }}</q-item-label>
                </q-item-section>
              </q-item>
            </template>
          </q-select>

          <q-expansion-item dense dense-toggle icon="tune" label="Advanced" class="q-mt-md wp-panel rounded-borders">
            <div class="q-pa-sm">
              <q-toggle v-model="economy" color="primary" label="Economy Mode (On By Default)" />
              <div class="text-caption text-grey-5 q-ml-sm">
                {{ economy ? 'Cheaper batch processing; can take minutes to a few hours, good for overnight runs.' : 'Full analysis of every candidate, results in minutes. Best for most sets.' }}
              </div>
              <q-input v-model.number="costCap" type="number" min="0" step="1" dense outlined clearable class="wp-field q-mt-md"
                       label="Stop At This Cost (US $, Optional)" prefix="$"
                       hint="When the run has spent this much, it stops scanning and comparing and writes the summary from what it has." />
            </div>
          </q-expansion-item>

          <!-- What it's likely to cost: from the number of photos and the mode chosen -->
          <div v-if="estimate" class="wp-estimate q-mt-md">
            <q-icon name="payments" class="q-mr-sm" />
            <div>
              <div>Estimated cost: <b>{{ dollars(estimate.low) }} to {{ dollars(estimate.high) }}</b> for {{ estimatePhotos }} photo{{ estimatePhotos === 1 ? '' : 's' }}</div>
              <div class="text-caption text-grey-6">
                A rough guide: it depends on how many players in your kit the photos show. Photos checked in earlier runs of this shirt are reused for free.
                <span v-if="costCap"> Capped at {{ dollars(Number(costCap)) }}.</span>
              </div>
            </div>
          </div>
        </q-card-section>

        <div class="wp-form-actions">
          <q-btn flat icon="close" label="Cancel" v-close-popup />
          <q-btn color="primary" unelevated icon="play_arrow" :label="starting ? 'Starting…' : 'Start Analysis'"
            :loading="starting" :disable="source === 'upload' ? !matchFiles.length : !libraryId" @click="startRun" />
        </div>
      </q-card>
    </q-dialog>

    <PhotoViewer :photos="viewerPhotos" v-model:index="viewerIndex" />
    <AiLogDialog :filter="aiLog" :title="shirt.title || `Shirt #${shirt.id}`" @close="aiLog = null" />
  </div>
  <PageSkeleton v-else />
</template>

<script setup>
import { companyPath, apiUrl } from '../stores/companyAddress.js'
import { ref, computed, watch, onMounted, onBeforeUnmount } from 'vue'
import { useRouter, useRoute } from 'vue-router'
import { useQuasar } from 'quasar'
import { api } from '../services/api.js'
import { shirtCover } from '../utils/shirtCover.js'
import { removalWarning, checkPhotosBeforeRun } from '../utils/shirtPhotos.js'
import { categories, permanences, views, angles, viewLabel, seasons, splitWords, parseBox, uploadPhotoSet, photoSetLabel, dialogButtons, estimateRunCost, dollars, AI_MODELS, DEFAULT_AI_MODEL, featureNo, numberFeatures, FEATURE_AREAS, areaLabel } from '../utils/lib.js'
import { lookups, clubOrCountryOptions } from '../stores/lookups.js'
import ClubSwatch from '../components/ClubSwatch.vue'
import AiLookFor from '../components/AiLookFor.vue'
import { useValidation, required, scrollToFirstError } from '../composables/validation.js'
import ShirtDocuments from '../components/ShirtDocuments.vue'
import PhotoViewer from '../components/PhotoViewer.vue'
import MatchPhotoPicker from '../components/MatchPhotoPicker.vue'
import LibraryPhotoViews from '../components/LibraryPhotoViews.vue'
import PhotoCropper from '../components/PhotoCropper.vue'
import GradingPanel from '../components/GradingPanel.vue'
import { GRADING_ENABLED } from '../constants/features.js'
import AiLogDialog from '../components/AiLogDialog.vue'
import { canManageCompany } from '../stores/auth.js'

const props = defineProps({ id: String })
const router = useRouter()
const route = useRoute()
const $q = useQuasar()

const shirt = ref(null)
const aiLog = ref(null) // the AI log dialog's filter, or null when closed
const form = ref({})
const clubOptions = ref([])
function filterClubs(val, update) {
  update(() => {
    const n = (val || '').toLowerCase()
    const all = clubOrCountryOptions(form.value.isCountry)
    clubOptions.value = n ? all.filter((c) => c.toLowerCase().includes(n)) : all
  })
}
// Switching between club and country clears a pick that isn't in the other list.
function clubOrCountryChanged(isCountry) {
  if (form.value.club && !clubOrCountryOptions(isCountry).includes(form.value.club)) form.value.club = ''
}
const mfrOptions = ref([])
function filterMfr(val, update) {
  update(() => {
    const n = (val || '').toLowerCase()
    mfrOptions.value = n ? lookups.manufacturers.filter((m) => m.toLowerCase().includes(n)) : lookups.manufacturers
  })
}
const uploadView = ref('Front')
const fileInput = ref(null)
const uploading = ref(false)
const building = ref(false)
const viewerIndex = ref(null)
// When set, the viewer highlights this feature: the photo it's on gets its box (spotlit), other features faint.
const located = ref(null)
const viewerPhotos = computed(() => (shirt.value?.images ?? []).map((img) => ({
  src: apiUrl(`/api/shirt-images/${img.id}/file${ver(img.id)}`),
  title: located.value ? `${featureNo(located.value.id)} ${splitWords(located.value.category)} · ${viewLabel(img.view)}` : viewLabel(img.view),
  subtitle: located.value ? located.value.description : img.originalFileName,
  boxes: located.value
    ? shirt.value.features.filter((f) => f.refImageId === img.id && parseBox(f.refBox)).map((f) => ({
        key: f.id, label: featureNo(f.id), box: parseBox(f.refBox), tone: 'ref', active: f.id === located.value.id, tooltip: f.description,
      }))
    : [],
})))
function locate(feature) {
  located.value = feature
  viewerIndex.value = shirt.value.images.findIndex((i) => i.id === feature.refImageId)
}
watch(viewerIndex, (i) => { if (i === null) located.value = null })
const featureDialog = ref(false)
const featureForm = ref({})
const runDialog = ref(false)
const libraries = ref([])
const libraryId = ref(null)
const economy = ref(true) // economy mode is on by default
const model = ref(DEFAULT_AI_MODEL)
const costCap = ref(null) // optional: stop the run once it has spent this much (US $)
// The cost estimate in the run dialog: photos chosen to upload, or the saved set's photo count.
const estimatePhotos = computed(() => (source.value === 'upload' ? matchFiles.value.length
  : libraries.value.find((l) => l.id === libraryId.value)?.imageCount ?? 0))
const estimate = computed(() => estimateRunCost(estimatePhotos.value, economy.value, model.value))
const source = ref('upload')
const matchFiles = ref([]) // [{ file, path, top, event }] from MatchPhotoPicker
const starting = ref(false)
const uploadProgress = ref(null)
const uploadStage = ref('')

const featureColumns = [
  { name: 'id', label: '#', field: 'id', align: 'left', format: featureNo, sort: (a, b) => a - b },
  { name: 'category', label: 'Category', field: 'category', align: 'left', format: splitWords },
  { name: 'permanence', label: 'Permanence', field: 'permanence', align: 'left' },
  { name: 'area', label: 'Area', field: 'area', align: 'left', format: areaLabel },
  { name: 'region', label: 'Where', field: 'region', align: 'left', style: 'white-space: normal; max-width: 220px' },
  { name: 'description', label: 'What', field: 'description', align: 'left' },
  { name: 'bestViews', label: 'Views', field: 'bestViews', align: 'left' },
  { name: 'actions', label: '', field: 'id' },
]
const permColor = (p) => ({ Permanent: 'primary', SemiPermanent: 'info', MatchSpecific: 'teal-7' }[p])

// The reference photos' quality check, refreshed whenever the shirt reloads (after uploads, crops and removals).
const photoCheck = ref(null)
const problemsFor = (id) => photoCheck.value?.photos.find((p) => p.imageId === id)?.problems ?? []
const photoAdvice = computed(() => {
  const c = photoCheck.value
  if (!c || !shirt.value?.images.length) return []
  const flagged = c.photos.filter((p) => p.problems.length).length
  return [
    ...(flagged ? [`${flagged} photo${flagged === 1 ? ' has' : 's have'} something to fix: look for the Check badge.`] : []),
    ...c.missingViews.map((v) => `Add ${v.charAt(0).toLowerCase()}${v.slice(1)}`),
  ]
})
async function checkPhotos() {
  try { photoCheck.value = await api.get(`/api/shirts/${props.id}/photo-check`) } catch { photoCheck.value = null }
}

const reports = ref([])
const reportStatusColor = (s) => ({ Completed: 'positive', Failed: 'negative', Queued: 'grey-7' }[s] || 'info')
const reportFinished = (r) => r.status === 'Completed' || r.status === 'Failed'
const reportColumns = [
  { name: 'id', label: 'Results', field: 'id', align: 'left', sortable: true },
  { name: 'createdUtc', label: 'Started', field: 'createdUtc', align: 'left', sortable: true,
    format: (d) => new Date(d).toLocaleString('en-GB', { day: 'numeric', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit' }) },
  { name: 'libraryName', label: 'Photo Set', field: 'libraryName', align: 'left' },
  { name: 'status', label: 'Status', field: 'status', align: 'left' },
  { name: 'totalImages', label: 'Photos', field: 'totalImages', align: 'right' },
  { name: 'matches', label: 'Matching Photos', field: 'matches', align: 'right' },
  { name: 'costUsd', label: 'Cost', field: 'costUsd', align: 'right', format: (v) => dollars(v) },
  { name: 'actions', label: '', field: 'id', align: 'right' },
]
let reportTimer = null
async function loadReports() {
  try { reports.value = await api.get(`/api/runs?shirtId=${props.id}`) } catch { reports.value = [] }
  clearTimeout(reportTimer)
  if (reports.value.some((r) => !reportFinished(r))) reportTimer = setTimeout(loadReports, 10000)
}
onBeforeUnmount(() => clearTimeout(reportTimer))

async function load() {
  loadReports()
  const loaded = await api.get(`/api/shirts/${props.id}`)
  numberFeatures((loaded.features || []).map((f) => f.id))
  shirt.value = loaded
  checkPhotos()
  const s = shirt.value
  form.value = { title: s.title, club: s.club, isCountry: !!s.isCountry, season: s.season, kitType: s.kitType, manufacturer: s.manufacturer,
    playerName: s.playerName, squadNumber: s.squadNumber, nameOnBack: s.nameOnBack, notes: s.notes || '',
    sleeveLength: s.sleeveLength || null }
}
const sleeveOptions = [{ value: 'Long', label: 'Long-Sleeved' }, { value: 'Short', label: 'Short-Sleeved' }]

// Only what the AI should look for is required here: every check is based on it.
const v = useValidation(() => form.value || {}, { notes: [required('What the AI should look for', 'Tell the AI what to look for: every check is based on it')] })
async function save() {
  if (!v.validate()) return scrollToFirstError()
  await api.put(`/api/shirts/${props.id}`, form.value)
  $q.notify({ type: 'positive', message: 'Saved' })
  await load()
}

// ---- Adding photos: choose, optionally crop each one, then upload ----
const pending = ref([]) // [{ key, file, url, view, cropped }]
const cropIndex = ref(null)
function queuePhotos(e) {
  for (const file of e.target.files) {
    if (!file.type.startsWith('image/')) continue
    pending.value.push({ key: `${file.name}-${file.size}-${Math.random()}`, file, url: URL.createObjectURL(file), view: uploadView.value, cropped: false })
  }
  e.target.value = ''
  // A single photo goes straight to cropping; several can be cropped one by one from the strip.
  if (pending.value.length === 1) cropIndex.value = 0
}
function cropped(file) {
  const p = pending.value[cropIndex.value]
  if (p && file !== p.file) {
    URL.revokeObjectURL(p.url)
    Object.assign(p, { file, url: URL.createObjectURL(file), cropped: true })
  }
  cropIndex.value = null
}
function removePending(i) {
  URL.revokeObjectURL(pending.value[i].url)
  pending.value.splice(i, 1)
}
function clearPending() {
  pending.value.forEach((p) => URL.revokeObjectURL(p.url))
  pending.value = []
}
// ---- Crop or rotate a photo that's already uploaded ----
const versions = ref({}) // image id -> bumped after an edit, so the new photo is fetched
const ver = (id) => (versions.value[id] ? `?v=${versions.value[id]}` : '')
const editing = ref(null) // { img, file, note }
const editingId = ref(null)
async function startEdit(img) {
  editingId.value = img.id
  try {
    const res = await fetch(apiUrl(`/api/shirt-images/${img.id}/file${ver(img.id)}`))
    if (!res.ok) throw new Error()
    const blob = await res.blob()
    const pinned = shirt.value.features.filter((f) => f.refImageId === img.id && f.refBox).length
    editing.value = {
      img,
      file: new File([blob], img.originalFileName || 'photo.jpg', { type: blob.type }),
      note: pinned
        ? `${pinned} detail${pinned === 1 ? ' is' : 's are'} marked on this photo. They’ll be moved to match your crop; any you crop out lose their highlight box (the details themselves are kept).`
        : 'The original photo is kept as a backup.',
    }
  } catch {
    $q.notify({ type: 'negative', message: 'That photo couldn’t be opened. Please try again.' })
  } finally { editingId.value = null }
}
async function saveEdit(g) {
  const img = editing.value?.img
  editing.value = null
  if (!img) return
  editingId.value = img.id
  try {
    const r = await api.post(`/api/shirt-images/${img.id}/edit`, g)
    versions.value = { ...versions.value, [img.id]: Date.now() }
    const parts = ['Photo updated']
    if (r.moved) parts.push(`${r.moved} detail box${r.moved === 1 ? '' : 'es'} moved to match`)
    if (r.cutOff) parts.push(`${r.cutOff} cropped out (highlight removed)`)
    $q.notify({ type: 'positive', icon: 'crop', message: parts.join(' · '), timeout: 5000 })
    await load()
  } finally { editingId.value = null }
}

async function uploadPending() {
  uploading.value = true
  try {
    // One request per view, so each photo keeps the view chosen for it.
    const byView = {}
    for (const p of pending.value) (byView[p.view] ??= []).push(p.file)
    for (const [view, files] of Object.entries(byView)) {
      const fd = new FormData()
      fd.append('view', view)
      files.forEach((f) => fd.append('files', f))
      await api.upload(`/api/shirts/${props.id}/images`, fd)
    }
    const n = pending.value.length
    clearPending()
    $q.notify({ type: 'positive', icon: 'check', message: `${n} photo${n === 1 ? '' : 's'} added` })
  } finally { uploading.value = false }
  await load()
}

// The thumbnail shown in the shirts list: the photo picked as default, otherwise the first one.
const defaultImageId = computed(() => shirt.value?.images.find((i) => i.isDefault)?.id ?? shirt.value?.images[0]?.id)
async function makeDefault(img) {
  if (img.id === defaultImageId.value && img.isDefault) return
  await api.post(`/api/shirt-images/${img.id}/default`)
  shirt.value.images.forEach((i) => { i.isDefault = i.id === img.id })
  $q.notify({ type: 'positive', message: `${viewLabel(img.view)} photo is now the thumbnail` })
}

function removeImage(img) {
  $q.dialog({ title: 'Remove Photo?', message: removalWarning(shirt.value, img.id), ...dialogButtons('Remove', 'delete', 'negative') }).onOk(async () => { await api.del(`/api/shirt-images/${img.id}`); await load() })
}

async function buildFingerprint() {
  building.value = true
  try {
    await api.post(`/api/shirts/${props.id}/fingerprint`)
    $q.notify({ type: 'positive', message: 'Shirt analysed' })
  } finally {
    building.value = false
    await load()
  }
}

function editFeature(f) {
  featureForm.value = f
    ? { ...f, bestViewsList: f.bestViews ? f.bestViews.split(',') : [] }
    : { category: 'NamePlacement', permanence: 'Permanent', area: 'NameAndNumberPrint', region: '', description: '', distinctiveness: 3, bestViewsList: ['Back'], userVerified: true, disabled: false }
  featureDialog.value = true
}

async function saveFeature() {
  const f = featureForm.value
  const body = { category: f.category, permanence: f.permanence, region: f.region, description: f.description,
    distinctiveness: f.distinctiveness ?? 3, area: f.area, bestViews: f.bestViewsList.join(','), userVerified: f.userVerified, disabled: f.disabled }
  if (f.id) await api.put(`/api/features/${f.id}`, body)
  else await api.post(`/api/shirts/${props.id}/features`, body)
  featureDialog.value = false
  await load()
}

async function deleteFeature() {
  await api.del(`/api/features/${featureForm.value.id}`)
  featureDialog.value = false
  await load()
}

async function uploadMatchPhotos() {
  try {
    const { id } = await uploadPhotoSet(`${shirt.value.title} — ${photoSetLabel(matchFiles.value)}`, matchFiles.value,
      (p, msg) => { uploadProgress.value = p; uploadStage.value = msg })
    return id
  } finally { uploadProgress.value = null }
}

async function startRun() {
  starting.value = true
  try {
    const go = await checkPhotosBeforeRun($q, props.id)
    if (!go) return
    let libId = libraryId.value
    if (source.value === 'upload') libId = await uploadMatchPhotos()
    const { id } = await api.post('/api/runs', { shirtId: Number(props.id), libraryId: libId, economy: economy.value, model: model.value,
      costCapUsd: Number(costCap.value) > 0 ? Number(costCap.value) : null, reanalyse: go.reanalyse })
    runDialog.value = false
    router.push(companyPath(`/results/${id}`))
  } finally {
    starting.value = false
  }
}

function remove() {
  $q.dialog({ title: 'Delete This Shirt?', message: 'Its photos, results and report are deleted too.', ...dialogButtons('Delete', 'delete', 'negative') })
    .onOk(async () => { await api.del(`/api/shirts/${props.id}`); router.push(companyPath('/shirts')) })
}

onMounted(async () => {
  await load()
  libraries.value = (await api.get('/api/libraries')).sort((a, b) => a.name.localeCompare(b.name))
  if (libraries.value.length === 1) libraryId.value = libraries.value[0].id
  // Arriving from "New shirt": open the search dialog straight away (and drop the flag so a refresh doesn't reopen it).
  if (route.query.find) {
    // Wait for the URL change first: Quasar dialogs close themselves on route changes.
    await router.replace({ path: route.path })
    if (shirt.value.images.length) runDialog.value = true
  }
})
</script>

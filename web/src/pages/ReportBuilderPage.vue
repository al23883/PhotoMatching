<template>
  <div class="page wp-builder-page" v-if="run && b">
    <Breadcrumbs :items="[{ label: 'Reports', to: '/runs' }, { label: `Report #${run.id}`, to: `/runs/${run.id}` }, { label: 'Report Builder' }]" />
    <PageHeader :back="`/runs/${run.id}`" :eyebrow="`Report #${run.id}`" icon="edit_note" title="Report Builder"
      :tab-title="`Report Builder · Report #${run.id}`"
      subtitle="Choose what goes in your final report, rename or rewrite anything, add the shirt's provenance and sign it, then generate the documents. Changes save automatically and don't affect the original report." />

    <!-- The company's branding has changed since this report was built -->
    <q-banner v-if="brandOutdated" rounded dense class="q-mb-md wp-brand-banner">
      <template #avatar><q-icon name="palette" color="primary" /></template>
      <b>{{ runCompany.name }}’s branding has changed since this report was built.</b>
      This report still uses the old logo, colours or templates until you update it. Your wording on this report is kept.
      <template #action>
        <q-btn color="primary" unelevated no-caps icon="sync" label="Use The Latest Branding" :loading="reloadingBrand" @click="reloadBranding" />
      </template>
    </q-banner>

    <!-- Checks: what must be fixed before the documents can be generated -->
    <q-card class="q-mb-md wp-checks" :class="issues.length ? 'wp-checks--todo' : 'wp-checks--ok'">
      <q-card-section class="q-py-sm">
        <template v-if="issues.length">
          <div class="row items-center text-weight-bold q-mb-xs">
            <q-icon name="rule" size="20px" class="q-mr-sm" />
            {{ issues.length }} thing{{ issues.length === 1 ? '' : 's' }} to fix before you can generate the documents
          </div>
          <div v-for="doc in ['report', 'certificate']" :key="doc">
            <template v-if="issues.some((i) => i.doc === doc)">
              <div class="text-caption text-weight-bold text-uppercase q-mt-xs" style="letter-spacing: 0.1em">{{ doc === 'report' ? 'Report' : 'Certificate Of Authenticity' }}</div>
              <div v-for="(i, n) in issues.filter((x) => x.doc === doc)" :key="n" class="wp-check-row">
                <q-icon name="error_outline" size="16px" class="q-mr-xs" />{{ i.message }}
                <q-btn flat dense no-caps size="sm" color="primary" icon-right="arrow_forward" label="Fix" class="q-ml-sm" @click="goTo(i.section)" />
              </div>
            </template>
          </div>
        </template>
        <div v-else class="row items-center text-weight-medium">
          <q-icon name="task_alt" size="20px" class="q-mr-sm" />
          Ready to generate: the report{{ b.certificate.issue ? ' and the certificate of authenticity' : '' }}.
        </div>
      </q-card-section>
    </q-card>

    <q-tabs v-model="tab" inline-label no-caps align="left" class="q-mb-md wp-tabs-dark" active-color="primary" indicator-color="primary">
      <q-tab name="build" icon="tune" label="Build" />
      <q-tab name="preview" icon="visibility" label="Preview Report" />
    </q-tabs>

    <!-- ===================== Build ===================== -->
    <div v-if="tab === 'build'" class="column" style="gap: 16px">
      <q-card id="sec-cover">
        <q-card-section>
          <div class="wp-bsec-title"><q-icon name="title" />Cover And Title</div>
          <div class="column" style="gap: 10px">
            <q-input v-model="b.title" class="wp-field" outlined dense label="Report Title" :error="!!err('title')" :error-message="err('title')" />
            <q-input v-model="b.subtitle" class="wp-field" outlined dense label="Shirt Details Line" />
            <q-input v-model="b.headline" class="wp-field" outlined dense autogrow type="textarea" label="The Short Answer (Headline)"
              :error="!!err('headline')" :error-message="err('headline')" />
            <q-toggle v-model="b.includeCover" color="primary" label="Include The Cover Page" />
          </div>
        </q-card-section>
      </q-card>

      <q-card id="sec-shirt">
        <q-card-section>
          <div class="wp-bsec-title"><q-icon name="checkroom" />Your Shirt</div>
          <q-toggle v-model="b.shirtSection.include" color="primary" label="Include The Shirt’s Details And Photos" />
          <template v-if="b.shirtSection.include">
            <div class="text-caption text-grey-5 q-mt-sm q-mb-sm">Tick the photos of your shirt to show in the report.</div>
            <div v-if="run.referenceImages?.length" class="row q-gutter-sm">
              <div v-for="r in run.referenceImages" :key="r.id" class="wp-shirt-pick" :class="{ 'wp-shirt-pick--on': shirtPhotoOn(r.id) }"
                   @click="toggleShirtPhoto(r.id)">
                <img :src="`/api/shirt-images/${r.id}/file`" :alt="viewLabel(r.view)" />
                <q-checkbox dense color="primary" class="wp-shirt-pick-box" :model-value="shirtPhotoOn(r.id)"
                            @update:model-value="toggleShirtPhoto(r.id)" @click.stop />
                <div class="wp-shirt-pick-view">{{ viewLabel(r.view) }}</div>
              </div>
            </div>
            <div v-else class="text-caption text-grey-5">This shirt has no reference photos.</div>
          </template>
        </q-card-section>
      </q-card>

      <q-card id="sec-summary">
        <q-card-section>
          <div class="wp-bsec-title"><q-icon name="format_list_bulleted" />Summary Points <span class="wp-bsec-count">{{ count(b.summary) }}</span></div>
          <div v-if="err('summary')" class="wp-sec-error"><q-icon name="error_outline" class="q-mr-xs" />{{ err('summary') }}</div>
          <BuilderItem v-for="it in b.summary" :key="it.id" :item="it" title-label="Point" text-label="Explanation" />
          <q-btn flat dense no-caps icon="add" label="Add A Point" color="primary" class="q-mt-sm" @click="addTo(b.summary, { title: 'New point', text: '' })" />
        </q-card-section>
      </q-card>

      <q-card v-if="events.length" id="sec-events">
        <q-card-section>
          <div class="wp-bsec-title"><q-icon name="stadium" />Where Your Shirt Was Worn <span class="wp-bsec-count">{{ count(events) }}</span></div>
          <div v-if="b.excludedGames?.length" class="text-caption text-grey-7 q-mb-sm">
            <q-icon name="block" class="q-mr-xs" />Left out on the evidence page: {{ b.excludedGames.join(', ') }}.
            <router-link :to="`/runs/${run.id}`">Put a game back</router-link>
          </div>
          <div v-if="err('events')" class="wp-sec-error"><q-icon name="error_outline" class="q-mr-xs" />{{ err('events') }}</div>
          <BuilderItem v-for="it in events" :key="it.id" :item="it" title-label="Match" text-label="Why we think so">
            <template #badge><q-badge :color="eventResult(run, it).color" :label="eventResult(run, it).label" class="q-mr-xs" /></template>
          </BuilderItem>
        </q-card-section>
      </q-card>

      <q-card v-if="photos.length" id="sec-photos">
        <q-card-section>
          <div class="wp-bsec-title"><q-icon name="photo_library" />Photo Evidence <span class="wp-bsec-count">{{ count(photos) }}</span></div>
          <div class="text-caption text-grey-7 q-mb-sm">
            Tick the photos to show in the report, then pick which circled matches appear on each one. Drag a circle to move it
            if it isn't quite on the detail. Click a thumbnail to see the photo full size.
          </div>
          <!-- The colour of the circles, for this report only -->
          <div class="wp-ring-colours q-mb-sm">
            <span class="text-caption text-weight-medium q-mr-xs">Circle Colour</span>
            <button v-for="c in circleColours" :key="c.value" type="button" class="wp-ring-swatch"
              :class="{ 'wp-ring-swatch--on': sameColour(b.circleColor, c.value) }" :style="{ background: c.value }"
              :aria-label="c.label" @click="b.circleColor = c.value">
              <q-tooltip>{{ c.label }}</q-tooltip>
            </button>
            <button type="button" class="wp-ring-swatch wp-ring-swatch--custom"
              :class="{ 'wp-ring-swatch--on': !circleColours.some((c) => sameColour(b.circleColor, c.value)) }"
              :style="circleColours.some((c) => sameColour(b.circleColor, c.value)) ? null : { background: b.circleColor }" aria-label="Pick any colour">
              <q-icon name="colorize" size="14px" />
              <q-tooltip>Pick any colour</q-tooltip>
              <q-popup-proxy cover transition-show="scale" transition-hide="scale">
                <q-color v-model="b.circleColor" format-model="hex" no-header-tabs default-view="palette" />
              </q-popup-proxy>
            </button>
          </div>
          <div v-if="err('photos')" class="wp-sec-error"><q-icon name="error_outline" class="q-mr-xs" />{{ err('photos') }}</div>
          <template v-for="g in photoGroups" :key="g.game">
          <div class="wp-bgame">
            <q-icon name="stadium" color="primary" size="18px" />
            <span class="text-weight-bold">{{ g.game }}</span>
            <q-badge :color="g.color" class="q-ml-sm">{{ g.label }} · {{ g.overall ?? '—' }}/100<q-tooltip max-width="340px" class="pre-wrap">{{ g.explanation }}</q-tooltip></q-badge>
            <span class="text-caption text-grey-7 q-ml-sm">{{ g.combined }} photo{{ g.combined === 1 ? '' : 's' }} combined<span v-if="g.setAside"> · {{ g.setAside }} set aside</span></span>
          </div>
          <BuilderItem v-for="it in g.items" :key="it.id" :item="it" :image-id="it.imageId" title-label="Photo Title" text-label="What it shows"
            @view="viewPhoto(it)">
            <template #badge><q-badge :color="verdictColor(it.verdict)" :label="`${verdictLabel(it.verdict)} · ${it.score}`" class="q-mr-xs" /></template>
            <template #below>
              <!-- The game photo goes in as it was taken; the matching details follow one at a time as close-ups. -->
              <q-toggle v-model="it.includeDetails" dense color="primary" :disable="!h.matchingDetails(it.comparisonId).length"
                :label="`List The Matching Details Under The Photo (${h.matchingDetails(it.comparisonId).length})`" />
              <template v-if="comp(it)">
                <div class="text-caption text-weight-medium q-mt-md">Matching Details In The Report</div>
                <div class="text-caption text-grey-7">Each one shows your shirt next to the match photo, with the detail ringed. Tick the ones to show.</div>
                <CloseUpGallery compact selectable :image-id="it.imageId" :landmark-regions="comp(it).landmarkRegions || []"
                  :shirt-landmarks="run.shirtLandmarks" :findings="comp(it).findings" :selected="it.closeups ?? null"
                  movable :moves="it.circleMoves || null" :ring-color="b.circleColor"
                  @toggle="(key, on) => toggleCloseup(it, key, on)" @move="(key, centre) => moveCircle(it, key, centre)" />
              </template>
            </template>
          </BuilderItem>
          </template>
        </q-card-section>
      </q-card>

      <div class="row q-col-gutter-md">
        <div class="col-12 col-md-6">
          <q-card class="full-height">
            <q-card-section>
              <div class="wp-bsec-title"><q-icon name="info" />Worth Knowing <span class="wp-bsec-count">{{ count(b.caveats) }}</span></div>
              <BuilderItem v-for="it in b.caveats" :key="it.id" :item="it" :has-title="false" text-label="Note" />
              <q-btn flat dense no-caps icon="add" label="Add A Note" color="primary" class="q-mt-sm" @click="addTo(b.caveats, { text: '' })" />
            </q-card-section>
          </q-card>
        </div>
        <div class="col-12 col-md-6">
          <q-card class="full-height">
            <q-card-section>
              <div class="wp-bsec-title"><q-icon name="trending_up" />How To Make The Case Stronger <span class="wp-bsec-count">{{ count(b.nextSteps) }}</span></div>
              <BuilderItem v-for="it in b.nextSteps" :key="it.id" :item="it" :has-title="false" text-label="Step" />
              <q-btn flat dense no-caps icon="add" label="Add A Step" color="primary" class="q-mt-sm" @click="addTo(b.nextSteps, { text: '' })" />
            </q-card-section>
          </q-card>
        </div>
      </div>

      <q-card id="sec-provenance">
        <q-card-section>
          <div class="wp-bsec-title"><q-icon name="history_edu" />Provenance</div>
          <div class="text-caption text-grey-7 q-mb-sm">
            Anything else that tells this shirt's story: where and when it was bought, previous owners, letters or
            certificates from the club or player, matchday paperwork, auction lots.
          </div>
          <div v-for="(p, i) in b.provenance" :key="p.id" class="wp-prov">
            <div class="row items-center no-wrap" style="gap: 8px">
              <q-input v-model="p.title" class="wp-field col" outlined dense label="Heading (E.g. Bought From)"
                :error="!!err(`prov-${p.id}`) && !p.title?.trim()" error-message="Add a heading" />
              <q-btn flat round dense icon="delete" color="negative" @click="b.provenance.splice(i, 1)"><q-tooltip>Remove</q-tooltip></q-btn>
            </div>
            <q-input v-model="p.text" class="wp-field q-mt-sm" outlined dense autogrow type="textarea" label="Details"
              :error="!!err(`prov-${p.id}`) && !p.text?.trim()" error-message="Add the details" />
          </div>
          <q-btn outline no-caps icon="add" label="Add Provenance" color="primary" class="q-mt-sm" @click="b.provenance.push({ id: uid(), title: '', text: '' })" />
        </q-card-section>
      </q-card>

      <q-card id="sec-cert" class="wp-cert-card" :class="{ 'wp-cert-card--on': b.certificate.issue }">
        <q-card-section>
          <div class="wp-bsec-title"><q-icon name="workspace_premium" />Certificate Of Authenticity</div>
          <q-checkbox v-model="b.certificate.issue" color="primary" class="text-weight-medium" label="Issue A Certificate Of Authenticity With This Report" />
          <div class="text-caption text-grey-7 q-ml-lg">
            Generated as its own landscape PDF, separate from the report, with your shirt's thumbnail photo, your comments,
            a certificate number and your signature.
          </div>
          <div v-if="b.certificate.issue" class="column q-mt-md" style="gap: 10px">
            <div v-if="err('certPhoto')" class="wp-sec-error"><q-icon name="error_outline" class="q-mr-xs" />{{ err('certPhoto') }}</div>
            <q-input v-model="b.certificate.game" class="wp-field" outlined dense label="Comments"
              placeholder="Anything you want on the certificate, e.g. the game it was worn in"
              :error="!!err('certComments')" :error-message="err('certComments')" />
            <div class="row q-col-gutter-sm">
              <q-input :model-value="b.certificate.number" class="wp-field col-12 col-sm-6" outlined dense readonly label="Certificate Number" />
              <q-input v-model="b.certificate.issuedOn" class="wp-field col-12 col-sm-6" outlined dense type="date" stack-label label="Date Issued"
                :error="!!err('certDate')" :error-message="err('certDate')" />
            </div>
            <q-input v-model="b.certificate.statement" class="wp-field" outlined dense autogrow type="textarea" label="Certificate Statement"
              :error="!!err('certStatement')" :error-message="err('certStatement')" />
            <div class="row items-center" style="gap: 10px">
              <q-btn outline color="primary" icon="visibility" label="Preview Certificate" :to="`/runs/${run.id}/certificate`" />
              <span class="text-caption text-grey-7">
                <q-icon name="draw" class="q-mr-xs" />
                {{ b.signature.include && b.signature.image ? `Signed by ${b.signature.name || 'you'} (from the Signature section below).` : 'The certificate uses the signature below.' }}
              </span>
            </div>
          </div>
        </q-card-section>
      </q-card>

      <!-- Branding: the company's brand, copied into this report -->
      <q-card id="sec-branding" class="q-mb-md">
        <q-card-section>
          <div class="row items-center">
            <div class="wp-bsec-title q-mb-none"><q-icon name="branding_watermark" />Company Branding</div>
            <q-space />
            <q-btn v-if="run.companyId" flat dense no-caps size="sm" icon="tune" label="Edit Company Branding" :to="`/company/${run.companyId}`" class="q-mr-xs" />
            <q-btn flat dense no-caps size="sm" icon="sync" label="Reload From Company" :loading="reloadingBrand" @click="reloadBranding">
              <q-tooltip>Use the company's current logo, colours and templates. Your wording on this report is kept.</q-tooltip>
            </q-btn>
          </div>
          <div class="text-caption text-grey-6 q-mb-sm">
            This report keeps the brand it was built with, so documents you've issued never change. Changes to the company's
            branding only reach this report when you press “Reload From Company”.
          </div>
          <div class="row q-col-gutter-md items-center">
            <div class="col-12 col-sm-4">
              <div class="wp-brand-paper">
                <img v-if="b.branding?.logo" :src="b.branding.logo" alt="Company logo" />
                <span v-else class="text-caption text-grey-7">No logo</span>
              </div>
              <!-- A logo for this report only: the company's own logo is left as it is -->
              <div class="row q-mt-xs" style="gap: 4px">
                <q-btn flat dense no-caps size="sm" color="primary" icon="upload" :label="b.branding?.logo ? 'Change Logo' : 'Add Logo'" @click="logoInput.click()">
                  <q-tooltip>Use a different logo on this report only (PNG, JPG or WebP)</q-tooltip>
                </q-btn>
                <q-btn v-if="b.branding?.logo" flat dense no-caps size="sm" color="negative" icon="delete" label="Remove Logo" @click="b.branding.logo = ''; b.branding.customLogo = true" />
                <q-btn v-if="b.branding?.customLogo && runCompany" flat dense no-caps size="sm" icon="undo" label="Use Company Logo"
                       @click="b.branding.customLogo = false; syncCompanyLogo(b.branding, runCompany)" />
              </div>
              <input ref="logoInput" type="file" accept="image/png,image/jpeg,image/webp" hidden
                     @change="(e) => { useLogoFile(e.target.files[0]); e.target.value = '' }" />
              <div class="row items-center q-mt-xs" style="gap: 6px">
                <span v-for="c in [b.branding?.primary, b.branding?.secondary].filter(Boolean)" :key="c" class="wp-brand-swatch" :style="{ background: c }" />
                <span class="text-caption text-grey-6 ellipsis">{{ b.branding?.name || 'No company name' }}</span>
              </div>
            </div>
            <div class="col-12 col-sm-8 column" style="gap: 2px">
              <q-input v-model="b.branding.name" class="wp-field q-mb-xs" outlined dense label="Company Name On This Report" />
              <q-toggle v-model="b.branding.report.showLogo" color="primary" label="Show The Logo On The Report" :disable="!b.branding?.logo" />
              <q-toggle v-model="b.branding.certificate.showLogo" color="primary" label="Show The Logo On The Certificate" :disable="!b.branding?.logo || !b.certificate.issue">
                <q-tooltip v-if="!b.certificate.issue">Tick “Issue A Certificate Of Authenticity” first</q-tooltip>
              </q-toggle>
              <q-toggle v-model="b.branding.report.showContact" color="primary" label="Show Contact Details" />
            </div>
          </div>
        </q-card-section>
      </q-card>

      <q-card id="sec-signature">
        <q-card-section>
          <div class="wp-bsec-title"><q-icon name="draw" />Signature</div>
          <q-toggle v-model="b.signature.include" color="primary" label="Sign This Report" class="q-mb-sm" />
          <div v-if="err('certSigned')" class="wp-sec-error"><q-icon name="error_outline" class="q-mr-xs" />{{ err('certSigned') }}</div>
          <div v-if="b.signature.include" class="column" style="gap: 10px">
            <q-input v-model="b.signature.statement" class="wp-field" outlined dense autogrow type="textarea" label="Statement" />
            <div class="row q-col-gutter-sm">
              <q-input v-model="b.signature.name" class="wp-field col-12 col-sm-5" outlined dense label="Name" :error="!!err('sigName')" :error-message="err('sigName')" />
              <q-input v-model="b.signature.role" class="wp-field col-12 col-sm-4" outlined dense label="Role (E.g. Owner, Examiner)" />
              <q-input v-model="b.signature.date" class="wp-field col-12 col-sm-3" outlined dense type="date" label="Date" stack-label
                :error="!!err('sigDate')" :error-message="err('sigDate')" />
            </div>

            <!-- Saved signatures from the profile, or draw one -->
            <div class="wp-sig-pick-head">
              <span>{{ profile?.signatures?.length ? 'Choose One Of Your Signatures, Or Draw One' : 'Draw Your Signature' }}</span>
              <router-link to="/profile" class="text-primary">{{ profile?.signatures?.length ? 'Manage Signatures' : 'Save Signatures In My Profile' }}</router-link>
            </div>
            <div class="wp-sig-pick">
              <button v-for="s in profile?.signatures || []" :key="s.id" type="button" class="wp-sig-option"
                :class="{ 'wp-sig-option--on': b.signature.savedId === s.id }" @click="useSignature(s)">
                <span class="wp-sig-option-paper"><img :src="`/api/profile/signatures/${s.id}/file`" :alt="s.label" /></span>
                <span class="wp-sig-option-label">
                  <q-icon v-if="b.signature.savedId === s.id" name="check_circle" color="primary" size="16px" />{{ s.label }}
                  <q-badge v-if="s.isDefault" outline color="primary" label="Default" class="q-ml-xs" />
                </span>
              </button>
              <button type="button" class="wp-sig-option" :class="{ 'wp-sig-option--on': !b.signature.savedId }" @click="drawInstead">
                <span class="wp-sig-option-paper wp-sig-option-draw"><q-icon name="gesture" size="28px" /></span>
                <span class="wp-sig-option-label"><q-icon v-if="!b.signature.savedId" name="check_circle" color="primary" size="16px" />Draw Here</span>
              </button>
            </div>

            <div v-if="b.signature.savedId && b.signature.image" class="wp-brand-paper wp-sig-chosen" :class="{ 'wp-sign--error': err('sigImage') }">
              <img :src="b.signature.image" alt="Your signature" />
            </div>
            <SignaturePad v-else v-model="b.signature.image" :class="{ 'wp-sign--error': err('sigImage') }" />
            <div v-if="err('sigImage')" class="wp-sec-error q-mt-none"><q-icon name="error_outline" class="q-mr-xs" />{{ err('sigImage') }}</div>
          </div>
        </q-card-section>
      </q-card>

      <q-card>
        <q-card-section>
          <q-toggle v-model="b.includeMethod" color="primary" :label="`Include “${b.branding.report.headings.method}” At The End`" />
        </q-card-section>
      </q-card>
    </div>

    <!-- ===================== Preview ===================== -->
    <div v-else>
      <FinalReport :run="run" :b="b" />
      <div v-if="b.certificate.issue" class="text-center q-my-md">
        <q-btn outline color="primary" icon="workspace_premium" label="Preview The Certificate" :to="`/runs/${run.id}/certificate`" />
        <div class="text-caption text-grey-7 q-mt-xs">The certificate is generated as a separate landscape PDF.</div>
      </div>
    </div>

    <!-- A4 layouts used to make the PDFs, hidden under an overlay while they are captured -->
    <div v-if="generating" class="wp-pdf-overlay"><q-spinner-dots size="48px" color="primary" />{{ generatingWhat }}</div>
    <div v-if="generating" class="wp-pdf-stage" aria-hidden="true">
      <FinalReport ref="paperReport" :run="run" :b="b" paper />
      <CertificateOfAuthenticity v-if="b.certificate.issue" ref="paperCert" paper :branding="b.branding" :cert="b.certificate" :title="b.title" :subtitle="b.subtitle"
        :signature="b.signature" :image-id="certificateImageId(run)" :report-ref="reportRef(run, b)" />
    </div>

    <PhotoViewer :photos="viewerPhotos" v-model:index="viewerIndex" />

    <!-- Fixed action bar: save status, start over, generate -->
    <div class="wp-builder-foot no-print">
      <div class="wp-builder-foot-inner">
        <div class="wp-builder-foot-save text-caption text-grey-7 row items-center">
          <q-spinner v-if="saveState === 'saving'" size="14px" class="q-mr-xs" />
          <q-icon v-else-if="saveState === 'saved'" name="cloud_done" size="16px" class="q-mr-xs" color="positive" />
          <q-icon v-else-if="saveState === 'error'" name="error" size="16px" class="q-mr-xs" color="negative" />
          {{ { saving: 'Saving…', saved: 'All changes saved', error: 'Not saved, retrying…', idle: '' }[saveState] }}
        </div>
        <q-space />
        <q-btn flat icon="restart_alt" label="Start Over" color="grey-8" @click="startOver" />
        <q-btn color="primary" unelevated icon="picture_as_pdf" label="Generate Documents" :disable="issues.length > 0" :loading="generating" @click="generate">
          <template #loading><q-spinner size="16px" class="q-mr-sm" />{{ generatingWhat }}</template>
          <q-tooltip v-if="issues.length">Fix the {{ issues.length }} item{{ issues.length === 1 ? '' : 's' }} listed above first</q-tooltip>
        </q-btn>
      </div>
    </div>
  </div>
  <PageSkeleton v-else />
</template>

<script setup>
import { ref, computed, watch, nextTick, onMounted, onBeforeUnmount } from 'vue'
import { useQuasar } from 'quasar'
import { api, viewLabel, verdictColor, verdictLabel, confidenceColor, eventResult, splitWords, dialogButtons, numberFeatures, runFeatureIds } from '../lib.js'
import { on, uid, item, reportHelpers, reportRef, certificateImageId, validateBuilder, builderFromReport, loadBuilder, saveBuilder, groupByGame,
  loadProfile, applyNewReportDefaults, applyCompanyBranding, applySavedSignature, loadRunCompany, templateContext,
  photoExcluded, eventExcluded, DEFAULT_CIRCLE_COLOR } from '../reportDoc.js'
import { fill, brandStamp, syncCompanyLogo } from '../branding.js'
import BuilderItem from '../components/BuilderItem.vue'
import SignaturePad from '../components/SignaturePad.vue'
import FinalReport from '../components/FinalReport.vue'
import CertificateOfAuthenticity from '../components/CertificateOfAuthenticity.vue'
import PhotoViewer from '../components/PhotoViewer.vue'
import CloseUpGallery from '../components/CloseUpGallery.vue'

const props = defineProps({ id: String })
const $q = useQuasar()
const run = ref(null)
const b = ref(null) // the builder document (saved as JSON on the run)
const tab = ref('build')
const saveState = ref('idle')

const h = computed(() => reportHelpers(run.value))
const count = (list) => `${on(list).length} of ${list.length}`
function addTo(list, { title, text }) { list.push(item(title, text)) }

// The shirt section: which reference photos are shown (photoIds null = all of them).
const shirtPhotoOn = (id) => { const ids = b.value?.shirtSection?.photoIds; return !Array.isArray(ids) || ids.includes(id) }
function toggleShirtPhoto(id) {
  const all = (run.value?.referenceImages || []).map((r) => r.id)
  const cur = Array.isArray(b.value.shirtSection.photoIds) ? b.value.shirtSection.photoIds : all
  b.value.shirtSection.photoIds = cur.includes(id) ? cur.filter((x) => x !== id) : all.filter((x) => x === id || cur.includes(x))
}

// The comparison behind a photo item, and picking its close-up pairs (your shirt next to the match photo).
const comp = (it) => run.value?.comparisons?.find((c) => c.id === it.comparisonId)
function toggleCloseup(it, key, on) {
  // "on" is what is ticked right now (the default picks, the first time); flip this one in it.
  const cur = it.closeups ?? on ?? []
  it.closeups = cur.includes(key) ? cur.filter((k) => k !== key) : [...cur, key]
}
// A circle dragged to a new spot (centre in thousandths of its picture), or put back (null). Saved with the report.
function moveCircle(it, key, centre) {
  const moves = { ...(it.circleMoves || {}) }
  if (centre) moves[key] = centre
  else delete moves[key]
  it.circleMoves = moves
}

// The circle colour choices: the usual green, the company's own colours, and a few that stand out on most kits.
const sameColour = (a, c) => (a || '').toUpperCase() === (c || '').toUpperCase()
const circleColours = computed(() => {
  const list = [{ value: DEFAULT_CIRCLE_COLOR, label: 'Green (Default)' }]
  const add = (value, label) => { if (/^#[0-9a-f]{6}$/i.test(value || '') && !list.some((c) => sameColour(c.value, value))) list.push({ value, label }) }
  add(b.value?.branding?.primary, 'Company Primary Colour')
  add(b.value?.branding?.secondary, 'Company Secondary Colour')
  for (const [value, label] of [['#E5484D', 'Red'], ['#2B59FF', 'Blue'], ['#F5B400', 'Yellow'], ['#FF6B00', 'Orange'], ['#D946EF', 'Pink'], ['#FFFFFF', 'White'], ['#0E1012', 'Black']]) add(value, label)
  return list
})

// The photos grouped by game, each game rated from all of its photos.
// Games excluded on the evidence page are not offered here at all.
const events = computed(() => (b.value?.events || []).filter((e) => !eventExcluded(b.value, run.value, e)))
const photos = computed(() => (b.value?.photos || []).filter((p) => !photoExcluded(b.value, run.value, p)))
const photoGroups = computed(() => groupByGame(photos.value, (it) => comp(it)?.image.event, run.value))

// ---- Photo viewer (thumbnail click) ----
const viewerIndex = ref(null)
const viewerPhotos = computed(() => (b.value?.photos || []).map((p) => ({
  src: `/api/source-images/${p.imageId}/file`, title: p.title, subtitle: `${verdictLabel(p.verdict)} · ${p.score}/100`,
})))
function viewPhoto(it) { viewerIndex.value = b.value.photos.indexOf(it) }

// ---- Checks ----
const issues = computed(() => validateBuilder(b.value, run.value))
const err = (field) => issues.value.find((i) => i.field === field)?.message || ''
async function goTo(section) {
  tab.value = 'build'
  await nextTick()
  const el = document.getElementById(section)
  el?.scrollIntoView({ behavior: 'smooth', block: 'start' })
  el?.classList.add('wp-flash')
  setTimeout(() => el?.classList.remove('wp-flash'), 1600)
}

// Issuing the certificate stamps today as its issue date (it can still be changed).
watch(() => b.value?.certificate?.issue, (now, before) => { if (now && before === false) b.value.certificate.issuedOn = new Date().toISOString().slice(0, 10) })

// ---- Autosave ----
let timer = null
let ready = false
watch(b, () => {
  if (!ready) return
  saveState.value = 'saving'
  clearTimeout(timer)
  timer = setTimeout(save, 900)
}, { deep: true })
async function save() {
  try { await saveBuilder(props.id, b.value); saveState.value = 'saved' } catch { saveState.value = 'error'; timer = setTimeout(save, 4000) }
}
onBeforeUnmount(() => { if (saveState.value === 'saving') { clearTimeout(timer); save() } })

function startOver() {
  $q.dialog({
    title: 'Start Over?',
    message: 'This puts every item back to the AI report’s original wording and selection, and clears your provenance and certificate. The company’s branding and your default signature are put back.',
    ...dialogButtons('Start Over', 'restart_alt', 'negative'),
  }).onOk(async () => {
    const fresh = builderFromReport(run.value)
    await applyNewReportDefaults(fresh, run.value, profile.value, await loadRunCompany(run.value))
    b.value = fresh
  })
}

// ---- Your profile (saved signatures) and the company's branding ----
const profile = ref(null)
const reloadingBrand = ref(false)
// The report keeps its own copy of the brand; when the company's has changed since, offer to bring it up to date.
const runCompany = ref(null)
const brandOutdated = computed(() => !!runCompany.value && !!b.value && b.value.branding?.stamp !== brandStamp(runCompany.value))
async function reloadBranding() {
  reloadingBrand.value = true
  try {
    const company = await loadRunCompany(run.value)
    if (!company) { $q.notify({ type: 'negative', message: 'The company’s branding couldn’t be loaded.' }); return }
    runCompany.value = company
    await applyCompanyBranding(b.value, run.value, company)
    $q.notify({ type: 'positive', icon: 'check', message: `Branding updated from ${company.name}` })
  } finally { reloadingBrand.value = false }
}
// The line at the foot of every PDF page: the template's footer, then the company website (unless the footer
// already has it, e.g. through {website}).
function pdfFooter() {
  const text = fill(b.value.branding.report.footerText, templateContext(run.value, b.value)).replace(/^\s*·\s*/, '').trim()
  const site = (b.value.branding.website || '').trim()
  return site && !text.includes(site) ? [text, site].filter(Boolean).join(' · ') : text
}

// A logo picked for this report only. It is stored inside the report (like the company logo it replaces), so it is
// scaled down to keep the saved report small; "Reload From Company" puts the company's logo back.
const logoInput = ref(null)
const LOGO_EDGE = 600
async function useLogoFile(file) {
  if (!file) return
  if (!/^image\/(png|jpeg|webp)$/.test(file.type)) { $q.notify({ type: 'negative', message: 'Please choose a PNG, JPG or WebP image.' }); return }
  try {
    const bitmap = await createImageBitmap(file)
    const scale = Math.min(1, LOGO_EDGE / Math.max(bitmap.width, bitmap.height))
    const canvas = document.createElement('canvas')
    canvas.width = Math.round(bitmap.width * scale)
    canvas.height = Math.round(bitmap.height * scale)
    canvas.getContext('2d').drawImage(bitmap, 0, 0, canvas.width, canvas.height)
    b.value.branding.logo = canvas.toDataURL('image/png')   // PNG keeps a transparent background
    b.value.branding.customLogo = true
    b.value.branding.report.showLogo = true
    $q.notify({ type: 'positive', icon: 'check', message: 'Logo updated for this report.' })
  } catch {
    $q.notify({ type: 'negative', message: 'That image couldn’t be read. Please try another.' })
  }
}
async function useSignature(s) {
  try { await applySavedSignature(b.value, s) } catch { $q.notify({ type: 'negative', message: 'That signature couldn’t be loaded. Please try again.' }) }
}
function drawInstead() {
  if (b.value.signature.savedId) { b.value.signature.savedId = null; b.value.signature.image = '' }
}

// ---- Generate the documents (PDF downloads) ----
const generating = ref(false)
const generatingWhat = ref('')
const paperReport = ref(null)
const paperCert = ref(null)
async function generate() {
  if (issues.value.length) return
  generating.value = true
  try {
    // The PDF libraries are big, so they are only loaded when needed.
    const { imagesReady, reportPdf, certificatePdf, fileName } = await import('../pdf.js')
    generatingWhat.value = 'Preparing…'
    await nextTick()
    const stage = document.querySelector('.wp-pdf-stage')
    await imagesReady(stage)
    const ref_ = reportRef(run.value, b.value)
    const name = fileName(b.value.title)
    const made = []

    generatingWhat.value = 'Making the report…'
    const report = await reportPdf({ cover: paperReport.value.cover, sheet: paperReport.value.sheet, footer: pdfFooter() })
    report.save(`${name} - Report ${ref_}.pdf`)
    made.push('report')

    if (b.value.certificate.issue) {
      generatingWhat.value = 'Making the certificate…'
      const cert = await certificatePdf(paperCert.value.card, b.value.branding.certificate.paperColor)
      cert.save(`${name} - Certificate Of Authenticity ${b.value.certificate.number}.pdf`)
      made.push('certificate of authenticity')
    }
    $q.notify({ type: 'positive', icon: 'download_done', message: `Downloaded the ${made.join(' and the ')} as PDF${made.length > 1 ? 's' : ''}.` })
  } catch (e) {
    $q.notify({ type: 'negative', message: `Couldn't generate the documents: ${e.message}` })
  } finally {
    generating.value = false
  }
}

onMounted(async () => {
  const loaded = await api.get(`/api/runs/${props.id}`)
  numberFeatures(runFeatureIds(loaded))
  run.value = loaded
  try { profile.value = await loadProfile() } catch { /* the builder works without it */ }
  runCompany.value = await loadRunCompany(run.value)
  const { b: doc, isNew } = await loadBuilder(run.value, profile.value, runCompany.value)
  b.value = doc
  setTimeout(() => { ready = true; if (isNew) save() }, 0)
})
</script>

<style scoped>
/* Fixed action bar at the bottom of the builder */
.wp-builder-page { padding-bottom: 92px; }
.wp-builder-foot { position: fixed; left: 0; right: 0; bottom: 0; z-index: 2000; background: var(--wp-surface);
  border-top: 1px solid var(--wp-line); box-shadow: 0 -4px 18px rgba(10, 20, 16, 0.07); }
.wp-builder-foot-inner { display: flex; align-items: center; gap: 10px; padding: 10px clamp(16px, 3vw, 48px); }
.wp-builder-foot-save { min-width: 0; }
@media (max-width: 599px) { .wp-builder-foot-inner .q-btn { padding: 6px 12px; } }

.wp-bsec-title { display: flex; align-items: center; gap: 8px; font-weight: 600; font-size: 16px; margin-bottom: 10px; }
.wp-bsec-title .q-icon { color: var(--q-primary); font-size: 20px; }
.wp-bsec-count { font-weight: 500; font-size: 12px; color: var(--wp-muted); margin-left: 4px; }
.wp-shirt-pick { position: relative; width: 110px; border-radius: 10px; overflow: hidden; border: 2px solid var(--wp-line); cursor: pointer; opacity: 0.55; }
.wp-shirt-pick--on { border-color: var(--q-primary); opacity: 1; }
.wp-shirt-pick img { display: block; width: 100%; height: 110px; object-fit: cover; }
.wp-shirt-pick-box { position: absolute; top: 4px; left: 4px; background: rgba(255, 255, 255, 0.9); border-radius: 4px; }
.wp-shirt-pick-view { font-size: 11px; text-align: center; padding: 2px 0; }
.wp-cert-card--on { box-shadow: 0 0 0 2px var(--q-primary) !important; }
.wp-ring-colours { display: flex; align-items: center; flex-wrap: wrap; gap: 6px; }
.wp-ring-swatch { width: 24px; height: 24px; border-radius: 50%; border: 2px solid var(--wp-line-strong); padding: 0; cursor: pointer;
  display: inline-flex; align-items: center; justify-content: center; background: var(--wp-surface-2); color: var(--wp-muted); }
.wp-ring-swatch:hover { transform: scale(1.1); }
.wp-ring-swatch--on { box-shadow: 0 0 0 2px var(--wp-surface), 0 0 0 4px var(--q-primary); }
.wp-bgame { display: flex; align-items: center; gap: 6px; margin: 14px 0 6px; flex-wrap: wrap; }
.wp-prov { border: 1px solid var(--wp-line); border-radius: 12px; padding: 10px; margin-bottom: 8px; background: var(--wp-surface-2); }

.wp-brand-banner { border-left: 4px solid var(--q-primary); background: rgba(var(--wp-lime-rgb), 0.08); }
.wp-checks { border-left: 4px solid; }
.wp-checks--todo { border-left-color: #D64545; background: #FDF0F0; color: #8A1F1F; }
.wp-checks--ok { border-left-color: var(--q-positive); background: #EEF8F1; color: #14532D; }
.wp-check-row { display: flex; align-items: center; font-size: 13.5px; padding: 1px 0; }
.wp-sec-error { color: #C1272D; font-size: 13px; margin: -4px 0 8px; display: flex; align-items: center; }
.wp-sign--error { border-color: #E5484D !important; }
:deep(.wp-flash) { animation: wp-flash 1.6s ease-out; }
.wp-flash { animation: wp-flash 1.6s ease-out; }
@keyframes wp-flash { 0%, 40% { box-shadow: 0 0 0 3px #E5484D; } 100% { box-shadow: 0 0 0 0 rgba(229, 72, 77, 0); } }

/* The A4 layouts sit at the top-left of the page, under a full-screen overlay, while the PDF is captured. */
.wp-pdf-stage { position: absolute; left: 0; top: 0; width: 1200px; pointer-events: none; z-index: 0; }
.wp-pdf-overlay { position: fixed; inset: 0; z-index: 7000; background: var(--wp-bg, #F3EFE2); display: flex; flex-direction: column;
  align-items: center; justify-content: center; gap: 14px; font-weight: 600; color: var(--q-primary); }
/* Logo and chosen signature shown on white, the way they print */
.wp-brand-paper { height: 110px; border-radius: 10px; background: #fff; display: flex; align-items: center; justify-content: center; padding: 12px; border: 1px solid var(--wp-line); }
.wp-brand-paper img { max-width: 100%; max-height: 100%; object-fit: contain; }
.wp-sig-chosen { height: 150px; }
.wp-brand-swatch { width: 16px; height: 16px; border-radius: 4px; border: 1px solid var(--wp-line-strong); flex: none; }
.wp-sig-pick-head { display: flex; justify-content: space-between; align-items: center; gap: 8px; font-size: 13px; font-weight: 600; color: var(--wp-muted); }
.wp-sig-pick { display: grid; grid-template-columns: repeat(auto-fill, minmax(150px, 1fr)); gap: 8px; }
.wp-sig-option { display: flex; flex-direction: column; gap: 6px; padding: 6px; border-radius: 10px; border: 1px solid var(--wp-line); background: var(--wp-surface-2);
  color: var(--wp-text); font: inherit; cursor: pointer; text-align: left; transition: border-color 0.15s, box-shadow 0.15s; }
.wp-sig-option:hover { border-color: var(--wp-line-strong); }
.wp-sig-option--on { border-color: var(--q-primary); box-shadow: 0 0 0 1px var(--q-primary); }
.wp-sig-option-paper { height: 56px; border-radius: 6px; background: #fff; display: flex; align-items: center; justify-content: center; padding: 6px; }
.wp-sig-option-paper img { max-width: 100%; max-height: 100%; object-fit: contain; }
.wp-sig-option-draw { color: #5B655F; }
.wp-sig-option-label { display: flex; align-items: center; gap: 4px; font-size: 12.5px; font-weight: 600; padding: 0 2px 2px; }
</style>

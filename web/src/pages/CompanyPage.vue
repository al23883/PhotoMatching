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
      <q-tab name="ai" icon="auto_awesome" label="AI">
        <q-badge v-if="!company.hasClaudeApiKey" color="warning" text-color="black" floating rounded label="!" />
      </q-tab>
    </q-tabs>

    <!-- ===================== AI (the company's Claude API key) ===================== -->
    <q-card v-if="tab === 'ai'">
      <q-card-section>
        <div class="wp-csec-title"><q-icon name="key" />Claude API Key</div>
        <div class="text-caption text-grey-6 q-mb-md">
          {{ PRODUCT.name }} uses Claude to study your shirts and compare them with match photos. Every AI request for this
          company’s shirts and reports is made with this company’s own key, so the usage is billed to your Anthropic account.
          The key is stored encrypted and is never shown again once saved.
        </div>
        <q-banner rounded dense class="q-mb-md" :class="company.hasClaudeApiKey ? 'wp-key-ok' : 'wp-key-missing'">
          <template #avatar><q-icon :name="company.hasClaudeApiKey ? 'verified' : 'key_off'" /></template>
          <template v-if="company.hasClaudeApiKey">
            A key is set<span v-if="company.claudeApiKeyHint"> (ending <b>{{ company.claudeApiKeyHint }}</b>)</span><span
              v-if="company.claudeApiKeyUpdatedUtc">, saved {{ new Date(company.claudeApiKeyUpdatedUtc).toLocaleDateString('en-GB', { dateStyle: 'medium' }) }}</span>.
          </template>
          <template v-else>
            No key yet: shirts can’t be studied and reports can’t be run until {{ canManage ? 'you add one' : 'an owner or admin adds one' }}.
          </template>
        </q-banner>
        <q-form v-if="canManage" class="column" style="gap: 10px; max-width: 640px" @submit.prevent="saveClaudeKey">
          <q-input v-model="claudeKey" class="wp-field" outlined :type="showKey ? 'text' : 'password'" autocomplete="off"
            :label="company.hasClaudeApiKey ? 'Replace The Key' : 'API Key'" placeholder="sk-ant-..."
            hint="Paste the key you created on the Claude Platform.">
            <template #append>
              <q-icon :name="showKey ? 'visibility_off' : 'visibility'" class="cursor-pointer" @click="showKey = !showKey" />
            </template>
          </q-input>
          <div class="row q-gutter-sm items-center">
            <q-btn flat no-caps color="primary" icon="help_outline" label="How Do I Get A Key?" @click="keyHelp = true" />
            <q-space />
            <q-btn v-if="company.hasClaudeApiKey" flat no-caps color="negative" icon="delete" label="Remove Key" @click="removeClaudeKey" />
            <q-btn type="submit" color="primary" unelevated icon="save" label="Save Key" :disable="!claudeKey.trim()" :loading="saving === 'key'" />
          </div>
        </q-form>

        <!-- How to get a key -->
        <q-dialog v-model="keyHelp">
          <q-card class="wp-key-guide">
            <q-card-section class="row items-center q-pb-sm">
              <q-icon name="key" color="primary" size="22px" class="q-mr-sm" />
              <div class="text-h6">How To Get A Claude API Key</div>
              <q-space />
              <q-btn flat round dense icon="close" v-close-popup aria-label="Close" />
            </q-card-section>
            <q-card-section class="q-pt-sm">
            <ol class="wp-key-steps">
              <li>
                <b>Sign in to the Claude Platform</b> at
                <a :href="CLAUDE_PLATFORM" target="_blank" rel="noopener noreferrer">platform.claude.com</a>.
                If you don’t have an account yet, sign up there: it’s free to create.
              </li>
              <li>
                <b>Set up billing.</b> On the Billing page, add a payment method or buy some credits. API usage is
                paid for separately from a Claude.ai Pro or Max subscription.
              </li>
              <li>
                <b>Create a key.</b> Open <a :href="CLAUDE_KEYS" target="_blank" rel="noopener noreferrer">API Keys</a>, click
                <i>Create Key</i> and give it a name you’ll recognise, e.g. “{{ PRODUCT.name }}”.
              </li>
              <li>
                <b>Copy the key straight away.</b> It starts with <code>sk-ant-</code> and is only shown once. If you lose it,
                create a new one.
              </li>
              <li><b>Paste it into the API Key box</b> on this page and press <i>Save Key</i>. Everyone in {{ company.name }} can then study shirts and run reports.</li>
            </ol>
            <div class="wp-key-tips text-caption">
              <div><q-icon name="savings" size="16px" class="q-mr-xs" />Set a monthly spend limit on the Claude Platform’s Limits page so costs can’t run away. Each report shows what it cost.</div>
              <div><q-icon name="lock" size="16px" class="q-mr-xs" />Treat the key like a password: don’t email it or put it in a document. If it may have leaked, delete it on the Claude Platform and paste a new one here.</div>
            </div>
            </q-card-section>
            <q-card-actions align="right" class="q-px-md q-pb-md">
              <q-btn flat no-caps label="Close" color="grey-8" v-close-popup />
              <q-btn unelevated no-caps color="primary" icon-right="open_in_new" label="Open Claude API Keys"
                :href="CLAUDE_KEYS" target="_blank" rel="noopener noreferrer" />
            </q-card-actions>
          </q-card>
        </q-dialog>
      </q-card-section>
    </q-card>

    <!-- ===================== Details ===================== -->
    <q-card v-else-if="tab === 'details'">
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
              <b>Primary</b> is your main colour: buttons and highlights in the app, headings, borders and badges on reports, and
              the certificate seal. <b>Secondary</b> is the report cover. Colours are adjusted automatically where they’d be hard
              to read, so pick the colours you actually use. Leave both blank for {{ PRODUCT.name }}’s colours.
            </div>

            <!-- Colours found in the logo: one click to use them -->
            <div v-if="canManage && logoColours.length" class="q-mb-md">
              <div class="text-caption text-weight-bold q-mb-xs">From Your Logo</div>
              <div class="row items-center" style="gap: 8px">
                <button v-for="c in logoColours" :key="c" type="button" class="wp-chip-swatch" :style="{ background: c }">
                  <q-tooltip>{{ c }}</q-tooltip>
                  <q-menu auto-close>
                    <q-list dense style="min-width: 190px">
                      <q-item clickable @click="form.primaryColor = c"><q-item-section avatar><span class="wp-swatch" :style="{ background: c }" /></q-item-section><q-item-section>Use As Primary</q-item-section></q-item>
                      <q-item clickable @click="form.secondaryColor = c"><q-item-section avatar><span class="wp-swatch" :style="{ background: c }" /></q-item-section><q-item-section>Use As Secondary</q-item-section></q-item>
                    </q-list>
                  </q-menu>
                </button>
                <q-btn flat dense no-caps size="sm" icon="auto_fix_high" label="Use The Top Two" color="primary" @click="useLogoPair" />
              </div>
            </div>

            <div class="row q-col-gutter-md">
              <div v-for="c in colourFields" :key="c.key" class="col-12 col-sm-6">
                <q-input v-model="form[c.key]" class="wp-field" outlined :label="c.label" :placeholder="`${PRODUCT.name} default`" :readonly="!canManage"
                  :rules="[(v) => !v || /^#([0-9a-f]{6}|[0-9a-f]{8})$/i.test(v) || 'Use a hex colour like #123D26']"
                  @update:model-value="(v) => (form[c.key] = normaliseHex(v))">
                  <template #prepend><span class="wp-swatch" :style="{ background: form[c.key] || c.fallback }" /></template>
                  <template v-if="canManage" #append>
                    <q-icon v-if="form[c.key]" name="close" class="cursor-pointer q-mr-xs" @click="form[c.key] = ''"><q-tooltip>Use the default</q-tooltip></q-icon>
                    <q-icon name="colorize" class="cursor-pointer">
                      <q-popup-proxy transition-show="scale" transition-hide="scale">
                        <q-color v-model="form[c.key]" no-header-tabs default-view="spectrum" format-model="hex" />
                      </q-popup-proxy>
                    </q-icon>
                  </template>
                </q-input>
                <div class="wp-colour-note">{{ colourNote(c.key) }}</div>
              </div>
            </div>

            <div v-if="canManage" class="q-mt-sm">
              <div class="text-caption text-weight-bold q-mb-xs">Or Start From A Ready-Made Pair</div>
              <div class="row" style="gap: 6px">
                <button v-for="p in presets" :key="p.name" type="button" class="wp-preset" @click="form.primaryColor = p.primary; form.secondaryColor = p.secondary">
                  <span class="wp-preset-dot" :style="{ background: p.primary }" /><span class="wp-preset-dot" :style="{ background: p.secondary }" />{{ p.name }}
                </button>
              </div>
            </div>

            <div v-if="canManage" class="row items-center q-mt-md" style="gap: 8px">
              <q-btn flat dense no-caps icon="swap_horiz" label="Swap" color="grey-6" :disable="!form.primaryColor && !form.secondaryColor"
                @click="[form.primaryColor, form.secondaryColor] = [form.secondaryColor, form.primaryColor]" />
              <q-btn flat dense no-caps icon="undo" label="Undo Changes" color="grey-6" :disable="!colourChanged"
                @click="form.primaryColor = company.primaryColor || ''; form.secondaryColor = company.secondaryColor || ''" />
              <q-space />
              <q-btn color="primary" unelevated icon="save" label="Save Colours" :loading="saving === 'details'" :disable="!detailsChanged" @click="saveDetails" />
            </div>
            <div v-if="canManage && colourChanged" class="text-caption text-warning q-mt-xs text-right">
              Not saved yet. You’re seeing a preview of the new colours.
            </div>
          </q-card-section>
        </q-card>
      </div>

      <!-- ===== Previews: the app, the report cover and the certificate in these colours ===== -->
      <div class="col-12 col-lg-6">
        <div class="wp-csec-title"><q-icon name="visibility" />How It Looks</div>

        <div class="text-caption text-weight-bold q-mb-xs">In The App</div>
        <div class="wp-app-sample" :style="appSampleStyle">
          <div class="wp-app-sample-bar">
            <span class="wp-app-sample-tab wp-app-sample-tab--on">Shirts</span>
            <span class="wp-app-sample-tab">Photo Libraries</span>
            <span class="wp-app-sample-tab">Reports</span>
          </div>
          <div class="row items-center q-pa-md" style="gap: 10px; background: #fff; margin: 12px; border-radius: 8px; border: 1px solid var(--wp-line)">
            <span class="wp-app-sample-btn">Start Investigation</span>
            <span class="wp-app-sample-badge">Match · 92</span>
            <span class="wp-app-sample-link">View report</span>
          </div>
        </div>

        <div class="text-caption text-weight-bold q-mt-md q-mb-xs">Report Cover And First Page</div>
        <div ref="coverBox" class="wp-preview-fit">
          <div :style="{ zoom: coverZoom }">
            <FinalReport :run="sampleRun" :b="{ ...sampleDoc, includeCover: true }" paper class="wp-preview-cover" />
          </div>
        </div>

        <div class="text-caption text-weight-bold q-mt-md q-mb-xs">Certificate</div>
        <CertificateOfAuthenticity :branding="sampleDoc.branding" :cert="sampleDoc.certificate" :title="sampleDoc.title" :subtitle="sampleDoc.subtitle"
          :signature="sampleDoc.signature" :image-id="null" :report-ref="reportRef(sampleRun, sampleDoc)" class="wp-cert-preview" />
      </div>
    </div>

    <!-- ===================== Report template ===================== -->
    <div v-else-if="tab === 'report'" class="row q-col-gutter-lg">
      <div class="col-12 col-lg-6 column" style="gap: 16px">
        <TemplateSaveBar :dirty="templatesChanged" :saved="justSaved" :can-manage="canManage" :saving="saving === 'templates'" @save="saveTemplates" @reset="resetTemplate('report')" />

        <q-card>
          <q-card-section>
            <div class="wp-csec-title"><q-icon name="checklist" />What’s On The Report</div>
            <div class="column">
              <q-toggle v-model="rt.showLogo" :disable="!canManage" color="primary" label="Show The Company Logo" />
              <q-toggle v-model="rt.showCompanyName" :disable="!canManage" color="primary" label="Show The Company Name Next To The Logo" />
              <q-toggle v-model="rt.showProductBrand" :disable="!canManage" color="primary" :label="`Show The ${PRODUCT.name} Brand`" />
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
              <q-select v-model="rt.headingFont" :options="documentFonts" emit-value map-options outlined dense class="wp-field col-12" label="Heading Font" :readonly="!canManage" />
              <q-select v-model="rt.bodyFont" :options="documentFonts" emit-value map-options outlined dense class="wp-field col-12" label="Text Font" :readonly="!canManage" />
            </div>
          </q-card-section>
        </q-card>

        <q-card>
          <q-card-section class="column" style="gap: 10px">
            <div class="wp-csec-title"><q-icon name="edit_note" />Wording</div>
            <PlaceholderHelp />
            <div class="row q-col-gutter-sm">
              <q-input v-model="rt.kicker" class="wp-field col-12" outlined dense label="Document Type Line" :readonly="!canManage" />
              <q-input v-model="rt.preparedByLabel" class="wp-field col-12" outlined dense label="“Prepared By” Label" :readonly="!canManage" />
              <q-input v-model="rt.refPrefix" class="wp-field col-12" outlined dense label="Reference Prefix" :readonly="!canManage" :hint="`e.g. ${rt.refPrefix}000123`" />
            </div>
            <q-input v-model="rt.introText" class="wp-field" outlined dense autogrow type="textarea" label="Introduction Under The Title (Optional)" :readonly="!canManage" />
            <q-input v-model="rt.signatureStatement" class="wp-field" outlined dense autogrow type="textarea" label="Signature Statement (New Reports)" :readonly="!canManage" />
            <q-input v-model="rt.methodText" class="wp-field" outlined dense autogrow type="textarea" :label="`“${rt.headings.method}” Text`" :readonly="!canManage" />
            <q-input v-model="rt.disclaimer" class="wp-field" outlined dense autogrow type="textarea" label="Small Print At The End (Optional)" :readonly="!canManage" />
            <q-input v-model="rt.footerText" class="wp-field" outlined dense label="Footer On Every PDF Page" :readonly="!canManage" />
          </q-card-section>
        </q-card>

        <q-card>
          <q-card-section class="column" style="gap: 10px">
            <div class="wp-csec-title"><q-icon name="workspace_premium" />Authentication Report (Graded)</div>
            <div class="text-caption text-grey-7">The graded report, its certificate and the verify page carry your name, logo, colours and contact
              details from these settings, so every partner issues under its own brand. The reference prefix above (e.g. IC-) is used for the report,
              the certificate and the hologram label.</div>
            <PlaceholderHelp />
            <q-input v-model="rt.shortName" class="wp-field wp-required" outlined dense label="Short Name" :readonly="!canManage" :placeholder="form.name"
              :hint="`{shortName} reads: ${rt.shortName?.trim() || form.name || 'your company name'}. Used where the full name is too long, e.g. “Iconic Grade”.`"
              :error="gv.error('shortName')" :error-message="gv.message('shortName')" @blur="gv.touch('shortName')" />
            <q-input v-model="rt.gradeKicker" class="wp-field wp-required" outlined dense label="Above The Grade" :readonly="!canManage" :hint="fillSample(rt.gradeKicker)"
              :error="gv.error('gradeKicker')" :error-message="gv.message('gradeKicker')" @blur="gv.touch('gradeKicker')" />
            <q-input v-model="rt.scaleTitle" class="wp-field wp-required" outlined dense label="Grading Scale Heading" :readonly="!canManage" :hint="fillSample(rt.scaleTitle)"
              :error="gv.error('scaleTitle')" :error-message="gv.message('scaleTitle')" @blur="gv.touch('scaleTitle')" />
            <q-input v-model="rt.verifyAddress" class="wp-field wp-required" outlined dense label="Your Own Verify Page" :readonly="!canManage"
              placeholder="yoursite.co.uk/verify" hint="The QR code and address point here, followed by the reference."
              :error="gv.error('verifyAddress')" :error-message="gv.message('verifyAddress')" @blur="gv.touch('verifyAddress')" />
            <q-input v-model="rt.contactLabel" class="wp-field wp-required" outlined dense label="Contact Label" :readonly="!canManage"
              placeholder="WhatsApp" :hint="contactHint"
              :error="gv.error('contactLabel')" :error-message="gv.message('contactLabel')" @blur="gv.touch('contactLabel')" />
            <div class="text-caption text-grey-7">The two boxes on the last page. Wrap words in **two asterisks** to print them in bold.</div>
            <q-input v-model="rt.checkGenuineHeading" class="wp-field wp-required" outlined dense label="“Check It’s Genuine” Heading" :readonly="!canManage"
              :error="gv.error('checkGenuineHeading')" :error-message="gv.message('checkGenuineHeading')" @blur="gv.touch('checkGenuineHeading')" />
            <q-input v-model="rt.checkGenuineText" class="wp-field wp-required" outlined dense autogrow type="textarea" label="“Check It’s Genuine” Text" :readonly="!canManage"
              :hint="fillSample(rt.checkGenuineText)"
              :error="gv.error('checkGenuineText')" :error-message="gv.message('checkGenuineText')" @blur="gv.touch('checkGenuineText')" />
            <q-input v-model="rt.hologramLine" class="wp-field wp-required" outlined dense autogrow type="textarea" label="Hologram Line" :readonly="!canManage"
              :hint="fillSample(rt.hologramLine)"
              :error="gv.error('hologramLine')" :error-message="gv.message('hologramLine')" @blur="gv.touch('hologramLine')" />
            <q-input v-model="rt.questionsHeading" class="wp-field wp-required" outlined dense label="“Questions” Heading" :readonly="!canManage"
              :error="gv.error('questionsHeading')" :error-message="gv.message('questionsHeading')" @blur="gv.touch('questionsHeading')" />
            <q-input v-model="rt.questionsText" class="wp-field wp-required" outlined dense autogrow type="textarea" label="“Questions” Text" :readonly="!canManage"
              :hint="fillSample(rt.questionsText)"
              :error="gv.error('questionsText')" :error-message="gv.message('questionsText')" @blur="gv.touch('questionsText')" />
            <q-input v-model="rt.reportSmallPrint" class="wp-field wp-required" outlined dense autogrow type="textarea" label="Small Print On The Last Page" :readonly="!canManage"
              :error="gv.error('reportSmallPrint')" :error-message="gv.message('reportSmallPrint')" @blur="gv.touch('reportSmallPrint')" />
            <q-input v-model="rt.coSignerName" class="wp-field wp-required" outlined dense label="Second Signatory" :readonly="!canManage"
              hint="Printed beside the person who signs off each report"
              :error="gv.error('coSignerName')" :error-message="gv.message('coSignerName')" @blur="gv.touch('coSignerName')" />
            <q-input v-model="rt.coSignerRole" class="wp-field wp-required" outlined dense label="Their Role" :readonly="!canManage"
              :error="gv.error('coSignerRole')" :error-message="gv.message('coSignerRole')" @blur="gv.touch('coSignerRole')" />
            <q-input v-model="rt.highlightColor" class="wp-field" outlined dense label="Highlight Colour On Dark (Optional)" :readonly="!canManage"
              placeholder="#F0C46E" hint="The light gold of the grade and page titles on the dark band. Empty: your primary colour, lightened." style="max-width: 360px">
              <template #prepend><span class="wp-swatch" :style="{ background: rt.highlightColor || 'transparent' }" style="width: 18px; height: 18px; border-radius: 4px; border: 1px solid #ccc; display: inline-block" /></template>
            </q-input>
            <q-toggle v-model="rt.showWatermark" :disable="!canManage" color="primary" label="Print “SAMPLE” Across Every Page" />
          </q-card-section>
        </q-card>

        <q-card>
          <q-card-section>
            <div class="wp-csec-title"><q-icon name="title" />Section Headings</div>
            <div class="row q-col-gutter-sm">
              <q-input v-for="h in headingFields" :key="h.key" v-model="rt.headings[h.key]" class="wp-field col-12" outlined dense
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
    <div v-else-if="tab === 'certificate'" class="row q-col-gutter-lg">
      <div class="col-12 col-lg-6 column" style="gap: 16px">
        <TemplateSaveBar :dirty="templatesChanged" :saved="justSaved" :can-manage="canManage" :saving="saving === 'templates'" @save="saveTemplates" @reset="resetTemplate('certificate')" />

        <q-card>
          <q-card-section>
            <div class="wp-csec-title"><q-icon name="checklist" />What’s On The Certificate</div>
            <div class="column">
              <q-toggle v-model="ct.showLogo" :disable="!canManage" color="primary" label="Show The Company Logo" />
              <q-toggle v-model="ct.showProductBrand" :disable="!canManage" color="primary" :label="`Show The ${PRODUCT.name} Brand`" />
              <q-toggle v-model="ct.showPhoto" :disable="!canManage" color="primary" label="Show The Shirt Photo" />
              <q-toggle v-model="ct.showSeal" :disable="!canManage" color="primary" label="Show The Seal" />
              <q-toggle v-model="ct.showContact" :disable="!canManage" color="primary" label="Show Contact Details In The Small Print" />
            </div>
          </q-card-section>
        </q-card>

        <q-card>
          <q-card-section class="column" style="gap: 10px">
            <div class="wp-csec-title"><q-icon name="format_paint" />Look</div>
            <q-input v-for="c in certColourFields" :key="c.key" v-model="ct[c.key]" class="wp-field" outlined dense :label="c.label" :readonly="!canManage">
              <template #prepend><span class="wp-swatch" :style="{ background: ct[c.key] }" /></template>
              <template v-if="canManage" #append>
                <q-icon name="colorize" class="cursor-pointer">
                  <q-popup-proxy cover transition-show="scale" transition-hide="scale">
                    <q-color v-model="ct[c.key]" no-header-tabs format-model="hex" />
                  </q-popup-proxy>
                </q-icon>
              </template>
            </q-input>
            <q-select v-model="ct.border" :options="borders" emit-value map-options outlined dense class="wp-field" label="Border" :readonly="!canManage" />
            <q-select v-model="ct.photoShape" :options="photoShapes" emit-value map-options outlined dense class="wp-field" label="Photo Shape" :readonly="!canManage" />
            <q-select v-model="ct.headingFont" :options="documentFonts" emit-value map-options outlined dense class="wp-field" label="Heading Font" :readonly="!canManage" />
            <q-select v-model="ct.bodyFont" :options="documentFonts" emit-value map-options outlined dense class="wp-field" label="Text Font" :readonly="!canManage" />
            <div class="text-caption text-grey-6">The seal and border use the company’s primary colour (Logo &amp; Colours tab).</div>
          </q-card-section>
        </q-card>

        <q-card>
          <q-card-section class="column" style="gap: 10px">
            <div class="wp-csec-title"><q-icon name="edit_note" />Wording</div>
            <PlaceholderHelp />
            <q-input v-model="ct.title" class="wp-field" outlined dense label="Title" :readonly="!canManage" />
            <q-input v-model="ct.kicker" class="wp-field" outlined dense label="Line Under The Title" :readonly="!canManage" />
            <q-input v-model="ct.statement" class="wp-field" outlined dense autogrow type="textarea" label="Statement (New Certificates)" :readonly="!canManage"
              hint="Each certificate can still be reworded in the report builder" />
            <q-input v-model="ct.commentsLabel" class="wp-field" outlined dense label="Comments Label" :readonly="!canManage" />
            <q-input v-model="ct.sealText" class="wp-field" outlined dense autogrow type="textarea" label="Seal Text" :readonly="!canManage" />
            <q-input v-model="ct.signatureLabel" class="wp-field" outlined dense label="Signature Line (Unsigned)" :readonly="!canManage" />
            <q-input v-model="ct.numberPrefix" class="wp-field" outlined dense label="Number Prefix" :readonly="!canManage" :hint="`e.g. ${ct.numberPrefix}000123`" />
            <q-input v-model="ct.numberLabel" class="wp-field" outlined dense label="Number Label" :readonly="!canManage" />
            <q-input v-model="ct.issuedLabel" class="wp-field" outlined dense label="Date Label" :readonly="!canManage" />
            <q-input v-model="ct.reportLabel" class="wp-field" outlined dense label="Report Label" :readonly="!canManage" />
            <q-input v-model="ct.smallPrint" class="wp-field" outlined dense autogrow type="textarea" label="Small Print" :readonly="!canManage" />
          </q-card-section>
        </q-card>

        <q-card>
          <q-card-section class="column" style="gap: 10px">
            <div class="wp-csec-title"><q-icon name="workspace_premium" />Certificate Of A Graded Report</div>
            <div class="text-caption text-grey-7">Uses the title above, the paper and text colours, your logo and primary colour. The grade, shirt, game,
              signatories and reference come from the issued report.</div>
            <PlaceholderHelp />
            <q-input v-model="ct.inspectedText" class="wp-field" outlined dense label="“Inspected” Line" :readonly="!canManage" :hint="fillSample(ct.inspectedText)" />
            <q-input v-model="ct.motto" class="wp-field" outlined dense label="Motto (Back)" :readonly="!canManage" />
            <q-input v-model="ct.partnerLine" class="wp-field" outlined dense label="Line Beside The Motto (Optional)" :readonly="!canManage"
              placeholder="Proud partner of …" />
            <q-input v-model="ct.verifyHeading" class="wp-field" outlined dense label="“Check It’s Genuine” Heading (Back)" :readonly="!canManage" />
            <q-input v-model="ct.verifyLead" class="wp-field" outlined dense label="Before The Verify Address" :readonly="!canManage" :hint="fillSample(ct.verifyLead)" />
            <q-input v-model="ct.verifyText" class="wp-field" outlined dense autogrow type="textarea" label="Under The Verify Address" :readonly="!canManage"
              :hint="fillSample(ct.verifyText)" />
            <q-input v-model="ct.hologramText" class="wp-field" outlined dense autogrow type="textarea" label="Under The Hologram" :readonly="!canManage" />
            <q-input v-model="ct.gradedSmallPrint" class="wp-field" outlined dense autogrow type="textarea" label="Small Print (Back)" :readonly="!canManage" :hint="fillSample(ct.gradedSmallPrint)" />
            <q-input v-model="ct.questionsLine" class="wp-field" outlined dense label="“Questions” Line After The Small Print (Optional)" :readonly="!canManage"
              :hint="fillSample(ct.questionsLine) || 'Left out'" />
          </q-card-section>
        </q-card>
      </div>
      <div class="col-12 col-lg-6">
        <div class="wp-csec-title"><q-icon name="visibility" />Preview <span class="text-caption text-grey-6 q-ml-sm">(with example content)</span></div>
        <div class="wp-preview-sticky">
          <div class="wp-gc-preview"><GradedCertificate :branding="sampleDoc.branding" :data="sampleGradedCert" /></div>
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
import { PRODUCT, PRODUCT_WORD } from '../product.js'
import { ref, computed, watch, onMounted, onBeforeUnmount, defineComponent, h } from 'vue'
import { useRouter, useRoute } from 'vue-router'
import { useQuasar, QBtn, QIcon, QBanner, QChip } from 'quasar'
import { api, dialogButtons } from '../lib.js'
import { auth, refreshMe, currentCompany } from '../auth.js'
import { item, reportRef } from '../reportDoc.js'
import { reportTemplate, certificateTemplate, reportDefaults, certificateDefaults, changedOnly, documentFonts, placeholders, fill, contactOf, bareUrl, richText, brandContext,
  appTheme, applyAppTheme, loadAppTheme, restoreAppTheme, docPrimary, isColour, contrast, APP_BG, APP_ACCENT, APP_HEADER, APP_HEADER_ACCENT } from '../branding.js'
import FinalReport from '../components/FinalReport.vue'
import CertificateOfAuthenticity from '../components/CertificateOfAuthenticity.vue'
import GradedCertificate from '../components/GradedCertificate.vue'
import PhotoCropper from '../components/PhotoCropper.vue'
import { useValidation, required, scrollToFirstError } from '../validation.js'

const props = defineProps({ id: String })
const $q = useQuasar()
const router = useRouter()
// ?tab=ai opens a tab directly (e.g. from the "no API key" banner).
const tabs = ['details', 'brand', 'report', 'certificate', 'members', 'ai']
const tab = ref(tabs.includes(useRoute().query.tab) ? useRoute().query.tab : 'details')
const company = ref(null)
const members = ref([])
const form = ref({})
const rt = ref(reportDefaults())      // report template being edited
const ct = ref(certificateDefaults()) // certificate template being edited
const savedTemplates = ref('')

// Authentication Report (Graded): every field is required, checked like the shirt set-up steps.
const GRADED_FIELDS = {
  shortName: 'Short name', gradeKicker: 'Above the grade', scaleTitle: 'Grading scale heading', verifyAddress: 'Your own verify page',
  contactLabel: 'Contact label', checkGenuineHeading: '“Check it’s genuine” heading', checkGenuineText: '“Check it’s genuine” text',
  hologramLine: 'Hologram line', questionsHeading: '“Questions” heading', questionsText: '“Questions” text',
  reportSmallPrint: 'Small print on the last page', coSignerName: 'Second signatory', coSignerRole: 'Their role',
}
const gv = useValidation(() => rt.value, Object.fromEntries(Object.entries(GRADED_FIELDS).map(([k, label]) => [k, [required(label)]])))
const saving = ref(null)
const canManage = computed(() => !!company.value?.canManage)

const detailKeys = ['name', 'legalName', 'tagline', 'registrationNumber', 'email', 'phone', 'website', 'address', 'primaryColor', 'secondaryColor']
const colourFields = [
  { key: 'primaryColor', label: 'Primary Colour', fallback: '#0F7A52' },
  { key: 'secondaryColor', label: 'Secondary Colour', fallback: '#0A1410' },
]
const certColourFields = [{ key: 'paperColor', label: 'Paper' }, { key: 'inkColor', label: 'Text' }]
const coverStyles = [
  { value: 'secondary', label: 'Secondary Brand Colour' }, { value: 'primary', label: 'Primary Brand Colour' },
  { value: 'dark', label: `${PRODUCT.name} Black` }, { value: 'light', label: 'White' },
]
const borders = [{ value: 'double', label: 'Double Line' }, { value: 'single', label: 'Single Line' }, { value: 'none', label: 'No Border' }]
const photoShapes = [{ value: 'circle', label: 'Circle' }, { value: 'rounded', label: 'Rounded Square' }, { value: 'square', label: 'Square' }]
const roles = ['Member', 'Admin', 'Owner']
const headingFields = [
  { key: 'shortAnswer', label: 'The Short Answer' }, { key: 'shirt', label: 'Your Shirt' }, { key: 'events', label: 'Where It Was Worn' },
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
  props: { dirty: Boolean, saved: Boolean, canManage: Boolean, saving: Boolean },
  emits: ['save', 'reset'],
  setup: (p, { emit }) => () => p.canManage ? h(QBanner, { dense: true, rounded: true, inlineActions: true, class: ['wp-savebar', p.dirty && 'wp-savebar--dirty', !p.dirty && !p.saved && 'wp-savebar--idle'] }, {
    // The message says what has happened: unsaved edits, or a save just made. On load there is nothing to say.
    avatar: p.dirty || p.saved ? () => h(QIcon, { name: p.dirty ? 'edit' : 'cloud_done', color: p.dirty ? 'warning' : 'positive' }) : undefined,
    default: () => (p.dirty ? 'You have unsaved changes to the templates.' : p.saved ? 'Templates saved. New reports and certificates use them.' : ''),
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
// True from a successful template save until the next edit.
const justSaved = ref(false)
watch(templatesChanged, (dirty) => { if (dirty) justSaved.value = false })

function setCompany(c) {
  company.value = c
  form.value = Object.fromEntries(detailKeys.map((k) => [k, c[k] || '']))
  rt.value = reportTemplate(c.reportTemplate)
  ct.value = certificateTemplate(c.certificateTemplate)
  savedTemplates.value = templatesJson()
  gv.reset()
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
    if (isCurrentCompany.value) loadAppTheme(company.value.id)
    $q.notify({ type: 'positive', icon: 'check', message: 'Saved' })
  } finally { saving.value = null }
}
async function saveTemplates() {
  if (!gv.validate()) {
    tab.value = 'report'
    $q.notify({ type: 'negative', message: 'Fill in the required fields in Authentication Report (Graded) before saving.' })
    scrollToFirstError()
    return
  }
  saving.value = 'templates'
  try {
    const keepForm = { ...form.value }
    setCompany(await api.put(`/api/companies/${props.id}/templates`, JSON.parse(templatesJson())))
    form.value = keepForm
    justSaved.value = true
    $q.notify({ type: 'positive', icon: 'check', message: 'Templates saved. New reports will use them; use “Reload From Company” in the report builder to update an existing one.' })
  } finally { saving.value = null }
}
function resetTemplate(which) {
  $q.dialog({ title: 'Reset To The Defaults?', message: `This puts the ${which} template back to ${PRODUCT.name}’s standard wording and layout. Nothing is saved until you press “Save Templates”.`,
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

// ---- AI: the company's Claude API key (write-only: the server never sends it back) ----
// Where keys are made (console.anthropic.com/settings/keys now redirects to the API Keys page here).
const CLAUDE_PLATFORM = 'https://platform.claude.com'
const CLAUDE_KEYS = 'https://platform.claude.com/keys/api-keys'
const keyHelp = ref(false) // the "How To Get A Claude API Key" modal
const claudeKey = ref('')
const showKey = ref(false)
const keyFields = (c) => ({ hasClaudeApiKey: c.hasClaudeApiKey, claudeApiKeyHint: c.claudeApiKeyHint, claudeApiKeyUpdatedUtc: c.claudeApiKeyUpdatedUtc })
async function saveClaudeKey() {
  saving.value = 'key'
  try {
    const c = await api.put(`/api/companies/${props.id}/claude-key`, { apiKey: claudeKey.value.trim() })
    company.value = { ...company.value, ...keyFields(c) }
    claudeKey.value = ''
    showKey.value = false
    refreshMe() // the "no API key" banner checks again
    $q.notify({ type: 'positive', icon: 'check', message: 'Claude API key saved' })
  } catch { /* the error is shown already */ } finally { saving.value = null }
}
function removeClaudeKey() {
  $q.dialog({ title: 'Remove The API Key?', message: 'Shirts can’t be studied and reports can’t be run for this company until a new key is added.', ...dialogButtons('Remove', 'delete', 'negative') })
    .onOk(async () => {
      const c = await api.del(`/api/companies/${props.id}/claude-key`)
      company.value = { ...company.value, ...keyFields(c) }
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
// The partner wording as it will read, for the hints under its fields.
const fillSample = (text) => richText(text, {
  ...brandContext({ name: form.value.name || 'Your company', website: form.value.website, phone: form.value.phone, email: form.value.email, report: rt.value }),
  reportRef: `${rt.value.refPrefix}000123`, certificateNumber: `${rt.value.refPrefix}000123`,
  verifyUrl: `${bareUrl(rt.value.verifyAddress) || (bareUrl(form.value.website) ? `${bareUrl(form.value.website)}/verify` : 'this site/verify')}/${rt.value.refPrefix}000123`,
  verifyAddress: bareUrl(rt.value.verifyAddress) || (bareUrl(form.value.website) ? `${bareUrl(form.value.website)}/verify` : 'this site/verify'),
  hologram: `${rt.value.refPrefix}000123, inside wash label`,
}).map((p) => p.t).join('')
const contactHint = computed(() => {
  const c = contactOf({ phone: form.value.phone, email: form.value.email, website: form.value.website, report: rt.value })
  return c ? `{contact} reads: ${c}` : 'Add a phone or email on Details & Contact'
})
// The graded certificate with example content.
const sampleGradedCert = computed(() => ({
  grade: '10★', gradeName: 'Iconic', gradeSummary: 'Photo-matched in 3 images · Unwashed', signatureBadge: 'Authentic',
  player: 'Sam Smith', shirtLine: ['Example FC', '2025/26', 'Home', 'Short sleeve', 'SMITH 9'],
  matchedGame: 'Example FC v Sample Town', matchDate: '17 May 2026', signature: 'Authentic', issuedOn: today,
  reference: `${rt.value.refPrefix}000123`, verifyUrl: '',
  signers: [{ name: 'Alex Example', role: 'Head of Authentication' }, ...(rt.value.coSignerName ? [{ name: rt.value.coSignerName, role: rt.value.coSignerRole }] : [])],
}))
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

// ---- Brand colours: helpers, suggestions and live previews ----
const normaliseHex = (v) => {
  const s = String(v || '').trim()
  if (/^[0-9a-f]{6}$/i.test(s)) return `#${s}`.toUpperCase()
  return /^#[0-9a-f]{6}$/i.test(s) ? s.toUpperCase() : s
}
const colourChanged = computed(() => !!company.value && ((form.value.primaryColor || '') !== (company.value.primaryColor || '')
  || (form.value.secondaryColor || '') !== (company.value.secondaryColor || '')))

// What happens to each colour, so nobody wonders why the app's button isn't exactly their colour.
function colourNote(key) {
  const v = form.value[key]
  if (!isColour(v)) return key === 'primaryColor' ? `Not set: ${PRODUCT.name} emerald in the app, pitch green on documents.` : `Not set: the header and cover use ${PRODUCT.name} black (or your primary colour on the cover).`
  if (key === 'secondaryColor') {
    return appTheme(null, v)['--wp-header'].toUpperCase() === v.toUpperCase()
      ? 'Used for the header bar and the report cover.'
      : 'Used for the report cover. Too light for the header bar (white text wouldn’t read on it), so that stays black.'
  }
  // The app uses it as picked unless it's nearly white; text on paper needs more contrast.
  const inApp = appTheme(v)['--q-primary']
  const adjusted = docPrimary({ primary: v })
  return adjusted.toUpperCase() !== v.toUpperCase()
    ? `${inApp.toUpperCase() === v.toUpperCase() ? 'Used as picked in the app.' : `Darkened to ${inApp} in the app, so it shows on white.`} On documents it's darkened to ${adjusted} for text, so it reads on paper.`
    : 'Shown exactly as picked, in the app and on documents.'
}

const presets = [
  { name: 'Navy & Gold', primary: '#1F3A93', secondary: '#0B1E3F' },
  { name: 'Claret & Blue', primary: '#7A263A', secondary: '#1B458F' },
  { name: 'Red & Black', primary: '#C8102E', secondary: '#111111' },
  { name: 'Royal Blue', primary: '#034694', secondary: '#0A1F44' },
  { name: 'Racing Green', primary: '#1E6B3A', secondary: '#0D2B1A' },
  { name: 'Black & Gold', primary: '#C9A227', secondary: '#111111' },
  { name: 'Charcoal', primary: '#3A4A5C', secondary: '#1C232B' },
  { name: 'Sky Blue', primary: '#2E79C4', secondary: '#152A54' },
  { name: 'Amber & Black', primary: '#E8A317', secondary: '#1A1A1A' },
  { name: 'Cherry Red', primary: '#C8102E', secondary: '#2B2B2B' },
  { name: 'Purple & Gold', primary: '#6A2C91', secondary: '#2A1540' },
  { name: 'Teal & Slate', primary: '#0E8A7D', secondary: '#0C2E2A' },
  { name: 'Orange & Navy', primary: '#E4621E', secondary: '#0B2545' },
  { name: 'Burgundy', primary: '#8A1F3D', secondary: '#2A0E16' },
  { name: 'Forest & Cream', primary: '#2E6B3E', secondary: '#13331F' },
  { name: 'Monochrome', primary: '#2B2B2B', secondary: '#111111' },
  { name: 'Crimson & Navy', primary: '#B01030', secondary: '#101B3A' },
  { name: 'Emerald', primary: '#0F7A52', secondary: '#0A1410' },
]

// The logo's main colours (ignoring white, black, greys and transparency), most used first.
const logoColours = ref([])
async function readLogoColours() {
  logoColours.value = []
  if (!company.value?.hasLogo) return
  try {
    const img = new Image()
    img.src = logoUrl.value
    await img.decode()
    const size = 80
    const canvas = document.createElement('canvas')
    const scale = Math.min(1, size / Math.max(img.naturalWidth, img.naturalHeight))
    canvas.width = Math.max(1, Math.round(img.naturalWidth * scale)); canvas.height = Math.max(1, Math.round(img.naturalHeight * scale))
    const ctx = canvas.getContext('2d', { willReadFrequently: true })
    ctx.drawImage(img, 0, 0, canvas.width, canvas.height)
    const data = ctx.getImageData(0, 0, canvas.width, canvas.height).data
    const buckets = new Map()
    for (let i = 0; i < data.length; i += 4) {
      const [r, g, b, a] = [data[i], data[i + 1], data[i + 2], data[i + 3]]
      if (a < 128) continue
      const max = Math.max(r, g, b), min = Math.min(r, g, b)
      if (max - min < 28 || max < 30 || min > 225) continue // greys, black, white
      const key = `${r >> 4},${g >> 4},${b >> 4}`
      const e = buckets.get(key) || { n: 0, r: 0, g: 0, b: 0 }
      e.n++; e.r += r; e.g += g; e.b += b
      buckets.set(key, e)
    }
    const ranked = [...buckets.values()].sort((x, y) => y.n - x.n)
      .map((e) => `#${[e.r, e.g, e.b].map((v) => Math.round(v / e.n).toString(16).padStart(2, '0')).join('')}`.toUpperCase())
    // Keep colours that are visibly different from those already picked.
    const picked = []
    for (const c of ranked) {
      if (picked.every((p) => contrast(p, c) > 1.35 || Math.abs(parseInt(p.slice(1), 16) - parseInt(c.slice(1), 16)) > 0x303030)) picked.push(c)
      if (picked.length === 6) break
    }
    logoColours.value = picked
  } catch { /* no suggestions then */ }
}
// The top two logo colours: the more vivid as primary, the darker as the cover.
function useLogoPair() {
  const [a, b] = logoColours.value
  if (!a) return
  if (!b) { form.value.primaryColor = a; return }
  const darker = contrast(a, '#FFFFFF') > contrast(b, '#FFFFFF') ? a : b
  form.value.primaryColor = darker === a ? b : a
  form.value.secondaryColor = darker
}
watch(() => [company.value?.id, company.value?.logoVersion, company.value?.hasLogo], readLogoColours)

// The app sample uses the colours being edited; when it's the company you're working in, the whole app previews
// them too, and goes back to the saved colour if you leave without saving.
const appSampleStyle = computed(() => {
  const t = { '--wp-lime': APP_ACCENT, '--wp-ink': '#FFFFFF', '--wp-lime-rgb': '15, 122, 82', '--wp-header': APP_HEADER, '--wp-header-accent': APP_HEADER_ACCENT,
    ...(appTheme(form.value.primaryColor, form.value.secondaryColor) || {}) }
  return { '--s-accent': t['--wp-lime'], '--s-ink': t['--wp-ink'], '--s-rgb': t['--wp-lime-rgb'], '--s-bg': APP_BG,
    '--s-header': t['--wp-header'], '--s-header-accent': t['--wp-header-accent'] }
})
const isCurrentCompany = computed(() => company.value && company.value.id === auth.user?.currentCompanyId)
watch(() => [form.value.primaryColor, form.value.secondaryColor], ([p, s]) => {
  if (isCurrentCompany.value && (!p || isColour(p)) && (!s || isColour(s))) applyAppTheme(p, s)
})
onBeforeUnmount(restoreAppTheme)

// The A4 cover preview, shrunk to fit its column.
const coverBox = ref(null)
const coverZoom = ref(0.6)
let ro = null
watch(coverBox, (el) => {
  ro?.disconnect()
  if (!el) return
  ro = new ResizeObserver(() => { coverZoom.value = Math.max(0.3, Math.min(1, el.clientWidth / 794)) })
  ro.observe(el)
})
onBeforeUnmount(() => ro?.disconnect())
</script>

<style scoped>
.wp-key-ok { border-left: 4px solid var(--q-positive); background: #EEF8F1; color: #14532D; }
.wp-key-missing { border-left: 4px solid #D9A400; background: #FFF8E1; color: #6B4E00; }
.wp-key-guide { width: 600px; max-width: 94vw; border-radius: 14px; }
.wp-key-steps { margin: 0 0 12px; padding-left: 20px; line-height: 1.55; }
.wp-key-steps li { margin-bottom: 8px; }
.wp-key-steps code { font-size: 12px; padding: 1px 5px; border-radius: 4px; background: var(--wp-surface); border: 1px solid var(--wp-line); }
.wp-key-tips { display: flex; flex-direction: column; gap: 6px; color: var(--wp-muted); }
.wp-key-tips > div { display: flex; align-items: flex-start; }
.wp-csec-title { display: flex; align-items: center; gap: 8px; font-family: var(--wp-display); font-weight: 700; font-size: 20px; margin-bottom: 12px; }
.wp-csec-title .q-icon { color: var(--q-primary); font-size: 20px; }
.wp-logo-drop { position: relative; display: flex; align-items: center; justify-content: center; height: 180px; padding: 20px; border-radius: 10px;
  background: #fff; border: 2px dashed rgba(0, 0, 0, 0.12); transition: border-color 0.2s, box-shadow 0.2s; }
.wp-logo-drop.cursor-pointer:hover, .wp-logo-drop--over { border-color: var(--q-primary); box-shadow: 0 0 0 4px var(--wp-lime-soft); }
.wp-logo-drop img { max-width: 100%; max-height: 100%; object-fit: contain; }
.wp-logo-empty { text-align: center; color: #5B655F; }
.wp-swatch { display: inline-block; width: 22px; height: 22px; border-radius: 6px; border: 1px solid var(--wp-line-strong); }
.wp-placeholders { display: flex; flex-wrap: wrap; align-items: center; gap: 2px; margin-top: -4px; }
.wp-savebar { background: rgba(61, 214, 140, 0.08); border-left: 4px solid var(--q-positive); }
.wp-savebar--idle { background: transparent; border-left-color: transparent; }
.wp-savebar--dirty { background: rgba(245, 165, 36, 0.1); border-left-color: var(--q-warning); }
/* The A4 report preview, shrunk to fit beside the settings. */
.wp-preview-sticky { position: sticky; top: 80px; max-height: calc(100vh - 100px); overflow: auto; border-radius: 12px; background: #E9ECE6; padding: 14px; }
.wp-preview-scale { zoom: 0.62; }
/* The report cover plus the top of the first page, sized to the column (zoom set from its width). */
.wp-preview-fit { border-radius: 12px; overflow: hidden; max-height: 560px; background: #E9ECE6; }
.wp-preview-cover :deep(.wp-final-cover) { margin: 0 !important; height: 760px !important; }
.wp-preview-cover :deep(.wp-final-sheet) { padding-top: 28px !important; }
/* Colour picking */
.wp-colour-note { font-size: 11.5px; color: var(--wp-muted); margin-top: -14px; line-height: 1.35; }
.wp-chip-swatch { width: 30px; height: 30px; border-radius: 8px; border: 2px solid var(--wp-line-strong); cursor: pointer; padding: 0; }
.wp-chip-swatch:hover { border-color: var(--wp-text); transform: translateY(-1px); }
.wp-preset { display: inline-flex; align-items: center; gap: 4px; padding: 4px 10px 4px 6px; border-radius: 999px; font: inherit; font-size: 12px;
  border: 1px solid var(--wp-line-strong); background: var(--wp-surface-2); color: var(--wp-text); cursor: pointer; }
.wp-preset:hover { border-color: var(--q-primary); }
.wp-preset-dot { width: 14px; height: 14px; border-radius: 50%; border: 1px solid var(--wp-line-strong); }
/* A miniature of the app in the colours being edited */
.wp-app-sample { border-radius: 12px; overflow: hidden; background: #F3F5F9; border: 1px solid var(--wp-line); }
.wp-app-sample-bar { display: flex; gap: 18px; padding: 10px 16px 0; background: var(--s-header); }
.wp-app-sample-tab { padding-bottom: 8px; font-size: 13px; font-weight: 600; color: rgba(255, 255, 255, 0.68); border-bottom: 3px solid transparent; }
.wp-app-sample-tab--on { color: #fff; border-bottom-color: var(--s-header-accent); }
.wp-app-sample-btn { background: var(--s-accent); color: var(--s-ink); font-weight: 700; font-size: 13px; padding: 7px 16px; border-radius: 8px;
}
.wp-app-sample-badge { background: rgba(var(--s-rgb), 0.16); color: var(--s-accent); border: 1px solid rgba(var(--s-rgb), 0.4); font-size: 12px;
  font-weight: 600; padding: 2px 8px; border-radius: 6px; }
.wp-app-sample-link { color: var(--s-accent); font-size: 13px; text-decoration: underline; }
.wp-cert-preview :deep(.wp-cert) { width: min(100%, 1000px); }
/* The graded certificate is laid out at full A4 (1123 px wide, two sides), shown scaled down. */
.wp-gc-preview { zoom: 0.52; }
.wp-gc-preview > * { width: 1123px; }
/* Block layout: a flex column would squash the certificate preview (its height comes from its width). */
</style>

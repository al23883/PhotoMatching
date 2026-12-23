<template>
  <div class="page" :class="{ 'wp-embedded': embedded }" v-if="run">
    <!-- Branded cover, print only -->
    <div class="wp-print-cover print-only" v-if="run.report">
      <div class="wp-print-cover-brand">
        <BrandLogo :height="58" />
      </div>
      <div>
        <div class="wp-print-cover-kicker">Photo-Match Results</div>
        <div class="wp-print-cover-title">{{ run.shirt.title }}</div>
        <div class="wp-print-cover-sub">{{ shirtLine }}</div>
        <div class="wp-print-cover-verdict">{{ candidateHeadline }}</div>
      </div>
      <div class="wp-print-cover-foot">
        <div>Results #{{ run.id }}</div>
        <div>{{ fmtDate(run.finishedUtc || run.createdUtc) }}</div>
      </div>
    </div>

    <Breadcrumbs v-if="!embedded" :items="[{ label: 'Results', to: companyPath('/results') }, { label: `Results #${run.id}${run.shirt?.title ? ' · ' + run.shirt.title : ''}` }]" />
    <PageHeader no-print :back="embedded ? undefined : companyPath('/results')" icon="fact_check" :title="`Results #${run.id}`"
      :tab-title="`Results #${run.id}${run.shirt?.title ? ' · ' + run.shirt.title : ''}`"
      :subtitle="run.shirt?.title">
      <!-- The buttons used less often, so the main ones fit on one line -->
      <q-btn v-if="finished || canManageCompany()" outline color="primary" icon="more_horiz" label="More" :loading="rewriting">
        <q-menu anchor="bottom right" self="top right" :offset="[0, 6]">
          <q-list style="width: 320px; max-width: 90vw">
            <q-item v-if="canManageCompany()" clickable v-close-popup @click="openAiLog()">
              <q-item-section avatar><q-icon name="smart_toy" color="primary" /></q-item-section>
              <q-item-section>
                <q-item-label>AI Log</q-item-label>
                <q-item-label caption>Every request sent to the AI for these results, and what came back.</q-item-label>
              </q-item-section>
            </q-item>
            <q-item v-if="run.status === 'Completed'" clickable v-close-popup @click="rewriteReport">
              <q-item-section avatar><q-icon name="auto_fix_high" color="primary" /></q-item-section>
              <q-item-section>
                <q-item-label>Rewrite Summary</q-item-label>
                <q-item-label caption>Writes the summary again from the checks already done. Nothing is scanned or compared again.</q-item-label>
              </q-item-section>
            </q-item>
            <template v-if="finished">
              <q-separator />
              <q-item clickable v-close-popup class="text-negative" @click="remove">
                <q-item-section avatar><q-icon name="delete" /></q-item-section>
                <q-item-section>Delete Results</q-item-section>
              </q-item>
            </template>
          </q-list>
        </q-menu>
      </q-btn>
      <q-btn v-if="finished" outline color="warning" icon="restart_alt" label="Run Again From Scratch" :loading="restarting" @click="runFromScratch">
        <q-tooltip max-width="280px">Start a new analysis of the same shirt and photo library, scanning and comparing every photo again. Nothing is reused, so it costs a full run.</q-tooltip>
      </q-btn>
      <q-btn v-if="run.status === 'Completed'" outline color="primary" icon="folder_zip" label="Evidence Pack" :href="apiUrl(`/api/runs/${run.id}/evidence-pack`)">
        <q-tooltip max-width="280px">Download everything behind these results as a zip: the checked photos, every finding and the shirt's fingerprint (as spreadsheets), and your shirt photos. For buyers, auction houses or an independent expert.</q-tooltip>
      </q-btn>
      <q-btn v-if="REPORT_ENABLED && run.status === 'Completed'" outline color="primary" icon="edit_note" label="Report Builder" class="q-mr-sm" :to="companyPath(`/results/${run.id}/builder`)" />
      <q-btn v-if="run.status === 'Completed'" color="primary" unelevated icon="print" label="Print / Save As PDF" @click="print" />
    </PageHeader>

    <!-- Why the shirt doesn't fit, when the grade or the photos say so, and how to override it -->
    <InconsistencyBanner v-if="run.status === 'Completed' && run.shirt?.id" :shirt-id="Number(run.shirt.id)" :comparisons="run.comparisons || []" />

    <!-- Print-only header: brand, ref, title, shirt facts (the hero below is screen-only) -->
    <div v-if="run.report" class="wp-report-head print-only-block q-mb-md" style="padding: 16px 18px">
      <div class="row items-center no-wrap q-mb-md">
        <div>
          <BrandLogo :height="30" tone="onLight" />
          <div class="wp-eyebrow q-mt-xs" style="font-size: 10px">Photo-Match Results</div>
        </div>
        <q-space />
        <div class="wp-ref text-right">Results #{{ run.id }}<br />{{ fmtDate(run.finishedUtc || run.createdUtc) }}</div>
      </div>
      <div class="wp-title">{{ run.shirt.title }}</div>
      <div class="text-body2 text-grey-4">{{ shirtLine }}</div>
      <div class="text-caption text-grey-5 q-mt-xs">
        Searched {{ run.totalImages }} photos in “{{ run.library.name }}” · found {{ run.candidateCount }} possible
        sighting{{ run.candidateCount === 1 ? '' : 's' }} · checked each against {{ run.featureCount }} identifying
        details · {{ fmtDate(run.finishedUtc || run.createdUtc) }}
      </div>
      <div v-if="run.failedScans" class="text-caption text-negative q-mt-xs">
        <q-icon name="warning" class="q-mr-xs" />{{ run.failedScans }} photo(s) could not be scanned, so they were not checked.
      </div>
    </div>

    <!-- Evidence hero (screen): the candidate match and what was searched. Nothing here confirms a match. -->
    <q-card v-if="run.status === 'Completed'" class="wp-hero-report no-print q-mb-md">
      <div class="wp-hero-main">
        <div class="wp-hero-top">
          <span class="wp-pill wp-pill--probable">{{ candidateLabel }}</span>
          <span class="wp-ref">Results #{{ run.id }}</span>
          <span>·</span>
          <span>{{ fmtDate(run.finishedUtc || run.createdUtc) }}</span>
        </div>
        <Transition name="wp-swap" mode="out-in"><div :key="candidate?.game || 'none'" class="wp-hero-headline">{{ candidateHeadline }}</div></Transition>
        <div class="wp-hero-shirt">{{ shirtLine }}</div>
        <div class="wp-stats">
          <div class="wp-stat">
            <div class="wp-stat-n"><q-icon name="photo_library" class="wp-stat-icon" />{{ (run.totalImages || 0).toLocaleString() }}</div>
            <div class="wp-stat-l">Photos searched</div>
          </div>
          <div class="wp-stat">
            <div class="wp-stat-n"><q-icon name="person_search" class="wp-stat-icon" />{{ run.candidateCount }}</div>
            <div class="wp-stat-l">Sighting{{ run.candidateCount === 1 ? '' : 's' }} found</div>
          </div>
          <div class="wp-stat" v-if="games.length">
            <div class="wp-stat-n"><q-icon name="stadium" class="wp-stat-icon" />{{ games.length }}</div>
            <div class="wp-stat-l">Game{{ games.length === 1 ? '' : 's' }} with candidates</div>
          </div>
          <div class="wp-stat">
            <div class="wp-stat-n"><q-icon name="fact_check" class="wp-stat-icon" />{{ run.featureCount }}</div>
            <div class="wp-stat-l">Details checked</div>
          </div>
          <!-- What this run cost in AI calls, highlighted so it's seen -->
          <div class="wp-stat wp-stat--cost" v-if="run.costUsd != null">
            <div class="wp-stat-n"><q-icon name="payments" class="wp-stat-icon" />${{ Number(run.costUsd || 0).toFixed(2) }}</div>
            <div class="wp-stat-l">API cost for this run<span v-if="run.economy"> · economy mode</span></div>
            <q-tooltip v-if="run.economy && run.prescreenedOut">{{ run.prescreenedOut }} candidate(s) ruled out by the pre-screen</q-tooltip>
          </div>
        </div>
        <div class="wp-hero-notes">
          <div v-if="run.reusedScans || run.reusedComparisons">
            <q-icon name="savings" />Reused {{ run.reusedScans }} photo scans and {{ run.reusedComparisons }} comparisons from earlier searches, at no cost this time.
          </div>
          <div v-if="run.failedScans" class="text-negative">
            <q-icon name="warning" />{{ run.failedScans }} photo(s) could not be scanned. Run it again to retry them.
          </div>
          <div v-if="run.sleeveExcluded">
            <q-icon name="block" />{{ run.sleeveExcluded }} player(s) ruled out because their sleeve length differs from this shirt's ({{ run.shirt.sleeveLength === 'Long' ? 'long-sleeved' : 'short-sleeved' }}).
          </div>
        </div>
      </div>
    </q-card>

    <!-- While running, or failed (screen only) -->
    <q-card v-if="!finished || run.status === 'Failed'" class="q-mb-md no-print">
      <q-card-section>
        <div class="row items-center no-wrap q-mb-sm">
          <BrandMark :height="26" tone="onLight" />
          <div class="q-ml-sm wp-title" style="font-size: 24px">{{ run.shirt.title }}</div>
          <q-space />
          <div class="wp-ref text-right">Results #{{ run.id }}</div>
        </div>
        <div class="text-body2 text-grey-5 q-mb-md">{{ shirtLine }}</div>
        <template v-if="!finished">
          <div class="row items-center q-mb-xs">
            <q-spinner-dots color="primary" size="24px" class="q-mr-sm" />
            <b>{{ run.status }}</b><span class="q-ml-sm text-grey-4">{{ run.statusMessage }}</span>
          </div>
          <q-linear-progress :value="progress" color="primary" track-color="grey-3" rounded size="8px" />
        </template>
        <div v-if="run.status === 'Failed'" class="text-negative q-mt-sm">{{ run.error || run.statusMessage }}</div>
      </q-card-section>
    </q-card>

    <!-- Live candidate processing: each sighting as it is compared -->
    <q-card v-if="!finished && run.candidates && run.candidates.length" class="q-mb-md no-print">
      <q-card-section>
        <div class="row items-center q-mb-sm">
          <div class="text-subtitle1 text-weight-medium">
            {{ run.status === 'Comparing' ? 'Comparing Candidates' : 'Candidates Found So Far' }}
          </div>
          <q-space />
          <div class="text-caption text-grey-5">{{ run.comparedCount }} / {{ run.candidateCount }} compared</div>
        </div>
        <!-- Grouped by match (game), the match with the most candidates first -->
        <div v-for="grp in liveGroups" :key="grp.game" class="q-mb-md">
          <div class="wp-live-game">
            <q-icon name="stadium" size="18px" color="primary" />
            <span class="text-weight-medium">{{ grp.game }}</span>
            <span class="text-caption text-grey-6">· {{ grp.items.length }} candidate{{ grp.items.length === 1 ? '' : 's' }}<span v-if="grp.compared"> · {{ grp.compared }} compared</span></span>
          </div>
        <div class="row q-col-gutter-sm">
          <div v-for="c in grp.items" :key="c.sightingId" class="col-6 col-sm-4 col-md-3 col-lg-2">
            <div class="wp-cand" :class="{ 'wp-cand--done': c.compared }">
              <div class="wp-cand-media">
                <img :src="apiUrl(`/api/source-images/${c.image.id}/file`)" class="wp-cand-img cursor-pointer" @click="openCandidate(run.candidates.indexOf(c))">
                <!-- Being compared: a spinner over the photo until its result comes in -->
                <div v-if="!c.compared && run.status === 'Comparing'" class="wp-cand-busy"><q-spinner color="white" size="26px" /></div>
              </div>
              <q-tooltip>Click to view full size</q-tooltip>
              <div class="wp-cand-foot">
                <template v-if="c.compared">
                  <span class="text-caption text-grey-6">Compared</span>
                  <q-space />
                  <q-icon :name="(c.score ?? 0) >= 2 ? 'verified' : 'fingerprint'" :color="(c.score ?? 0) >= 2 ? 'positive' : 'grey-6'" size="16px" />
                  <span class="text-caption text-grey-6">{{ c.score ?? 0 }} unique matching</span>
                </template>
                <template v-else>
                  <q-spinner-dots color="primary" size="18px" /><span class="text-caption text-grey-5 q-ml-xs">Queued</span>
                </template>
              </div>
            </div>
          </div>
        </div>
        </div>
      </q-card-section>
    </q-card>

    <!-- Closest match: the games ranked by matching attributes, with the checklist behind each -->
    <ClosestMatch v-if="finished && run.comparisons.length" :comparisons="run.comparisons" :reference-images="run.referenceImages || []" :shirt-landmarks="run.shirtLandmarks" />

    <!-- Photos the run scanned but never compared, and why, so none silently disappear -->
    <q-card v-if="finished && notComparedGroups.length" class="q-mb-md no-print">
      <q-expansion-item dense-toggle header-class="wp-nc-head">
        <template #header>
          <q-item-section avatar><q-icon name="block" color="grey-6" /></q-item-section>
          <q-item-section>
            <div class="text-subtitle1 text-weight-medium">Photos not compared ({{ run.notCompared.length }})</div>
            <div class="text-caption text-grey-6">{{ notComparedGroups.map((g) => `${g.game} (${g.items.length})`).join(' · ') }}</div>
          </q-item-section>
        </template>
        <q-card-section class="q-pt-none">
          <div v-for="g in notComparedGroups" :key="g.game" class="q-mb-md">
            <div class="wp-live-game">
              <q-icon name="stadium" size="18px" color="grey-6" />
              <span class="text-weight-medium">{{ g.game }}</span>
              <span class="text-caption text-grey-6">· {{ g.items.length }} photo{{ g.items.length === 1 ? '' : 's' }}</span>
            </div>
            <div v-for="p in g.items" :key="p.imageId" class="wp-nc-row">
              <a :href="apiUrl(`/api/source-images/${p.imageId}/file`)" target="_blank" rel="noopener">
                <img :src="apiUrl(`/api/source-images/${p.imageId}/file`)" class="wp-nc-img" loading="lazy">
                <q-tooltip>Open full size</q-tooltip>
              </a>
              <div class="wp-nc-reason">{{ p.reason }}</div>
            </div>
          </div>
        </q-card-section>
      </q-expansion-item>
    </q-card>



    <!-- Evidence: each game's photos in full. Hidden for now: the games list above, with Details, is the results. -->
    <div v-if="SHOW_EVIDENCE" class="wp-evidence">
    <div class="row items-center q-mb-sm q-mt-lg" v-if="reportable.length">
      <div class="wp-sec-head">
        <span class="wp-sec-icon"><q-icon name="photo_library" /></span>
        <div><div class="wp-eyebrow">Evidence</div><div class="text-h6">By Game</div></div>
      </div>
      <q-space />
      <q-toggle v-model="showAll" class="no-print" color="primary" v-if="hiddenCount" :label="`Also Show Inconclusive Photos (${hiddenCount})`" />
    </div>

    <template v-for="g in shownGroups" :key="g.game">
      <!-- One game: its combined rating, then its photos -->
      <div class="wp-game-head" :id="gameAnchor(g.game)" :class="{ 'wp-game-head--excluded': gameOff(g.game) }">
        <q-icon :name="gameOff(g.game) ? 'block' : 'stadium'" size="22px" :color="gameOff(g.game) ? 'grey-6' : 'primary'" />
        <div style="min-width: 0">
          <div class="wp-game-name">{{ g.game }}</div>
          <div v-if="gameOff(g.game)" class="wp-game-meta">Excluded from the report · {{ g.items.length }} photo{{ g.items.length === 1 ? '' : 's' }} hidden</div>
          <div v-else class="wp-game-meta">{{ g.items.length }} photo{{ g.items.length === 1 ? '' : 's' }} checked<span v-if="g.game === candidate?.game"> · candidate match</span></div>
        </div>
        <q-btn v-if="REPORT_ENABLED && builder && g.game !== UNKNOWN_GAME" class="no-print q-ml-sm" flat dense no-caps size="sm"
               :color="gameOff(g.game) ? 'primary' : 'negative'" :icon="gameOff(g.game) ? 'undo' : 'block'"
               :label="gameOff(g.game) ? 'Include Game' : 'Exclude Game'" @click="excludeGame(g.game, !gameOff(g.game))">
          <q-tooltip>{{ gameOff(g.game) ? 'Put this game back in the report' : 'Leave this game out of the summary, the report builder and the final report' }}</q-tooltip>
        </q-btn>
        <div v-if="!gameOff(g.game)" class="wp-game-ring">
          <span v-if="g.game === candidate?.game" class="wp-pill wp-pill--probable">Candidate match</span>
          <span class="wp-ai-chip" v-if="aiGameConf(g)"><q-icon name="smart_toy" />AI confidence: {{ aiGameConf(g) }}<q-tooltip max-width="280px">The AI's own confidence across this game's photos. Advisory only.</q-tooltip></span>
        </div>
      </div>
      <!-- The variables the grading needs for this game -->
      <GradingEvidence v-if="!gameOff(g.game)" :game="gameResult(g.game)" :photos="g.items.length" :sleeve="run.shirt.sleeveLength" />

      <q-card v-for="c in (gameOff(g.game) ? [] : g.items)" :key="c.id" class="q-mb-md" :id="`img-${c.image.id}`">
        <q-card-section>
          <!-- The photo's grading evidence: counts only, no verdict and no confirmation -->
          <div class="wp-ev-head">
            <span class="wp-ev-score">{{ photoEvidence(c).uniqueMatched }}<small> unique feature{{ photoEvidence(c).uniqueMatched === 1 ? '' : 's' }} matching (2 needed)</small></span>
            <span class="wp-ev-fact" :class="photoEvidence(c).contradictions ? 'is-bad' : ''"><q-icon :name="photoEvidence(c).contradictions ? 'cancel' : 'check'" />{{ photoEvidence(c).contradictions }} not matching</span>
            <span class="wp-ev-fact"><q-icon name="landscape" />{{ photoEvidence(c).mud }} mud/stain</span>
            <span v-if="photoEvidence(c).alignment" class="wp-ev-fact"><q-icon name="straighten" />{{ photoEvidence(c).alignment }} alignment<q-tooltip max-width="300px">Where a badge or print sits is nearly the same on every shirt, so these count for less: together they make one feature at most, and one on its own doesn’t count.</q-tooltip></span>
            <span v-if="photoEvidence(c).meetsPhotoRule" class="wp-pill wp-pill--probable">Meets the photo rule</span>
            <q-badge v-if="c.review !== 'Unreviewed'" color="grey-7" outline>
              <q-icon name="person" size="12px" class="q-mr-xs" />{{ c.review === 'Confirmed' ? 'Marked a match earlier' : 'Marked not a match earlier' }}
            </q-badge>
            <span class="wp-ai-chip" v-if="c.modelConfidence"><q-icon name="smart_toy" />AI confidence: {{ aiConfLabel(c.modelConfidence) }}<q-tooltip max-width="280px">The AI's own confidence for this photo. Advisory only.</q-tooltip></span>
            <div class="wp-chips" v-if="detailChips(c).length">
              <span v-for="(ch, i) in detailChips(c)" :key="i" class="wp-chip" :class="chipClass(ch)"><q-icon :name="chipIcon(ch)" />{{ ch.label }}</span>
            </div>
            <q-space />
            <div class="wp-ev-actions no-print">
              <q-btn round flat size="sm" color="primary" icon="compare" @click="openCompare(c)"><q-tooltip>Compare side by side</q-tooltip></q-btn>
              <q-btn v-if="canManageCompany()" round flat size="sm" color="grey-7" icon="smart_toy" @click="openAiLog(c)"><q-tooltip>AI log for this photo: its scan, comparison and fine check</q-tooltip></q-btn>
            </div>
          </div>

          <!-- Main photo beside its always-shown close-up thumbnails -->
          <div class="wp-ev-images" :class="{ 'wp-ev-images--solo': !hasCloseups(c) }">
            <div class="wp-ev-main">
              <!-- Zoom in place (hover buttons, Ctrl+wheel, drag to pan); a click opens the large zoomable viewer. -->
              <ZoomPane fluid class="rounded-borders">
                <BoxOverlay block :src="apiUrl(`/api/source-images/${c.image.id}/file`)" :boxes="matchBoxes(c)" class="cursor-pointer"
                            @click="zoom = shown.indexOf(c)" @select="(id) => openCompare(c, id)" />
              </ZoomPane>
              <!-- Pick this photo for the final report (the report builder) -->
              <div v-if="REPORT_ENABLED && inReport(c)" class="wp-in-report no-print" :class="{ 'wp-in-report--on': inReport(c).include }">
                <q-checkbox v-model="inReport(c).include" dense color="primary" class="text-weight-medium" label="In Final Report" @update:model-value="queueSave" />
              </div>
              <div class="wp-photo-cap">{{ c.image.event }}<span v-if="c.image.credit"> · {{ c.image.credit }}</span></div>
            </div>
            <div class="wp-ev-panel" v-if="hasCloseups(c)">
              <div class="wp-ev-panel-scroll">
                <CloseUpGallery compact zoomable :image-id="c.image.id" :landmark-regions="c.landmarkRegions || []" :shirt-landmarks="run.shirtLandmarks"
                                :findings="c.findings" :selectable="REPORT_ENABLED && !!inReport(c)" :selected="inReport(c)?.closeups ?? null"
                                @toggle="(key, on) => toggleCloseup(c, key, on)" />
              </div>
            </div>
          </div>

          <div v-if="c.reviewNote" class="text-caption q-mt-sm"><b>Examiner note:</b> {{ c.reviewNote }}</div>
          <div v-if="c.review !== 'Unreviewed' && c.reviewedBy" class="text-caption text-grey-6 q-mt-xs">{{ c.review === 'Confirmed' ? 'Confirmed' : 'Rejected' }} by {{ c.reviewedBy }}<span v-if="c.reviewedUtc"> on {{ fmtDate(c.reviewedUtc) }}</span></div>
          <DetailsButton class="q-mt-md" :open="expanded.has(c.id)" @click="toggleDetail(c.id)" />
        </q-card-section>

        <!-- Written findings: collapsed on screen, always shown when printing -->
        <div class="wp-collapse" :class="{ 'wp-open': expanded.has(c.id) }">
          <q-separator />
          <div class="q-pa-md">
            <div class="text-caption text-grey-5 q-mb-sm">Image {{ c.image.id }} · {{ c.image.externalKey }}<span v-if="c.image.caption"> · {{ c.image.caption }}</span> · Checked {{ c.sighting.positionInFrame }} ({{ splitWords(c.sighting.viewAngle) }})</div>
            <PointList class="text-body2" :items="toPoints(c.assessment)" />
            <PointList dense class="q-mt-xs text-caption" :items="photoMore(c)" />
          </div>
          <div class="q-mx-md q-mb-md">
            <div class="text-caption text-grey-6 q-mb-xs no-print" v-if="visibleFindings(c).length">Tap a detail to see what we spotted in this photo.</div>
            <div v-for="f in visibleFindings(c)" :key="f.shirtFeatureId" class="wp-finding" :class="{ 'wp-finding--rejected': f.rejected, 'wp-finding--open': openFindings.has(`${c.id}-${f.shirtFeatureId}`), 'cursor-pointer': f.observation }"
              @click="f.observation && toggleFinding(`${c.id}-${f.shirtFeatureId}`)">
              <div class="wp-finding-top">
                <span class="wp-finding-num font-mono">{{ featureNo(f.shirtFeatureId) }}</span>
                <span class="text-weight-medium">{{ splitWords(f.category) }}</span>
                <span class="text-caption text-grey-5">· {{ areaLabel(f.area) }}</span>
                <q-space />
                <q-icon v-if="f.observation" name="expand_more" size="18px" class="wp-finding-chev no-print" />
                <q-btn v-if="f.matchBox || f.refBox" class="no-print" flat round dense size="sm" icon="center_focus_strong" @click.stop="openCompare(c, f.shirtFeatureId)">
                  <q-tooltip>Show this feature on both photos</q-tooltip>
                </q-btn>
              </div>
              <div class="wp-finding-desc">{{ f.featureDescription }}</div>
              <div class="wp-finding-meta">
                <q-badge :color="answerColor(answerOf(f))">{{ answerLabel(answerOf(f)) }}<template v-if="f.examinerAnswer || f.rejected"> (you)</template></q-badge>
                <span v-if="f.examinerAnswer || f.rejected" class="text-caption text-grey-5">AI said: {{ answerLabel(aiAnswer(f)) }}, {{ f.certainty }} certainty</span>
                <span v-else class="text-caption text-grey-5">{{ f.certainty }} certainty</span>
                <q-space />
                <span class="font-mono wp-finding-weight" :class="f.weight > 0 ? 'text-positive' : f.weight < 0 ? 'text-negative' : 'text-grey-6'">{{ f.weight > 0 ? '+' : '' }}{{ f.weight }}</span>
              </div>
              <div v-if="f.observation" class="wp-finding-seen"><b>What we spotted:</b> {{ f.observation }}</div>
            </div>
          </div>
          <div class="q-px-md q-pb-md text-caption text-grey-5" v-if="notVisibleCount(c) || designLevelCount(c)">
            <span v-if="notVisibleCount(c)">{{ notVisibleCount(c) }} detail(s) the AI couldn't see in this photo.
              <a href="#" class="no-print" @click.prevent="toggleShowAll(c.id)">{{ showUnseen.has(c.id) ? 'Hide them' : 'Show them to answer yourself' }}</a>. </span>
            <span v-if="designLevelCount(c)">{{ designLevelCount(c) }} detail(s) that every shirt of this kit has are left out, as they prove nothing on their own.</span>
          </div>
        </div>
      </q-card>
    </template>

    <div v-if="finished && !run.comparisons.length && run.status === 'Completed'" class="text-grey-5 q-pa-lg text-center">
      No photo in the library showed a candidate wearing this kit and number.
    </div>

    </div><!-- /.wp-evidence -->


    <PhotoViewer :photos="viewerPhotos" v-model:index="zoom" />
    <PhotoViewer :photos="candidatePhotos" v-model:index="candZoom" />
    <MatchCompare :comparison="compare.c" :initial-feature="compare.featureId" :reference-images="run.referenceImages || []" :shirt-landmarks="run.shirtLandmarks"
                  @close="compare = { c: null, featureId: null }" />
    <AiLogDialog class="no-print" :filter="aiLog.filter" :title="aiLog.title" @close="aiLog = { filter: null, title: '' }" />
  </div>
  <PageSkeleton v-else />
</template>

<script setup>
import { companyPath, apiUrl } from '../stores/companyAddress.js'
import { ref, computed, watch, onMounted, onUnmounted } from 'vue'
import { noteCandidate } from '../stores/candidate.js'
import { useRouter } from 'vue-router'
import { useQuasar } from 'quasar'
import BrandLogo from '../components/BrandLogo.vue'
import BrandMark from '../components/BrandMark.vue'
import PhotoViewer from '../components/PhotoViewer.vue'
import ZoomPane from '../components/ZoomPane.vue'
import BoxOverlay from '../components/BoxOverlay.vue'
import MatchCompare from '../components/MatchCompare.vue'
import AiLogDialog from '../components/AiLogDialog.vue'
import { canManageCompany } from '../stores/auth.js'
import CloseUpGallery from '../components/CloseUpGallery.vue'
import ClosestMatch from '../components/ClosestMatch.vue'
import DetailsButton from '../components/DetailsButton.vue'
import InconsistencyBanner from '../components/InconsistencyBanner.vue'
import { rankGames, photoEvidence } from '../utils/closestMatch.js'
import { answerOf, aiAnswer } from '../utils/findingAnswer.js'
import { checkPhotosBeforeRun } from '../utils/shirtPhotos.js'
import GradingEvidence from '../components/GradingEvidence.vue'
import { REPORT_ENABLED } from '../constants/features.js'
import { api } from '../services/api.js'
import { verdictColor, verdictLabel, resultColor, confidenceColor, eventResult, splitWords, fmtDate, dialogButtons, toPoints, featureNo, numberFeatures, runFeatureIds, areaLabel, isUniqueMatch, isStandardArea, answerLabel, answerColor } from '../utils/lib.js'
import PointList from '../components/PointList.vue'
import { loadBuilder, saveBuilder, groupByGame, isGameExcluded, eventExcluded, setGameExcluded, refreshScores, refreshFromReport, UNKNOWN_GAME } from '../utils/reportDoc.js'

const props = defineProps({ id: String, embedded: Boolean })
// The photo-by-photo evidence under the games list. Off for now: the results show as games, with Details on each.
const SHOW_EVIDENCE = false
const emit = defineEmits(['restarted'])
const router = useRouter()
const $q = useQuasar()
const run = ref(null)
// While the report is hidden, every checked photo of this shirt is shown, so the closest match can be looked at in full.
const showAll = ref(!REPORT_ENABLED)
// Side-by-side comparison: which evidence photo, and which feature to highlight first.
const compare = ref({ c: null, featureId: null })
function openCompare(c, featureId = null) { compare.value = { c, featureId } }
// The AI log dialog: the whole run, or one photo of it (its scan, pre-screen, comparison and fine check).
const aiLog = ref({ filter: null, title: '' })
function openAiLog(c = null) {
  aiLog.value = c
    ? { filter: { runId: run.value.id, sourceImageId: c.image.id }, title: `Results #${run.value.id} · Image ${c.image.id}` }
    : { filter: { runId: run.value.id }, title: `Results #${run.value.id}` }
}
// Matching features are circled on the evidence photo.
const matchBoxes = (c) => c.findings.filter((f) => f.matchBox && isUniqueMatch(f)).map((f) => ({
  key: f.shirtFeatureId, label: featureNo(f.shirtFeatureId), box: f.matchBox,
  tone: 'match', shape: 'circle', tooltip: `${splitWords(f.category)}: ${f.observation}`,
}))

// The shirt descriptor line (club · season · kit · player · #number · name).
const shirtLine = computed(() => {
  const s = run.value?.shirt || {}
  return [s.club, s.season, s.kitType, s.playerName, s.squadNumber && `#${s.squadNumber}`, s.nameOnBack].filter(Boolean).join(' · ')
})

// ---- Verdict hero: overall verdict, best game score, counts ----
const RANK = { Match: 0, ProbableMatch: 1, Inconclusive: 2, NotMatch: 3 }
// Games the examiner excluded from the report are left out of the headline verdict, the dial and the counts.
// (Excluding games is a report decision, so it only applies while the report is shown.)
const gameOff = (game) => REPORT_ENABLED && isGameExcluded(builder.value, game)
const games = computed(() => (run.value?.games || []).filter((g) => !gameOff(g.game)))
const toneClass = (v) => ({ Match: 'wp-pill--match', ProbableMatch: 'wp-pill--probable', Inconclusive: 'wp-pill--inconc', NotMatch: 'wp-pill--notmatch' }[v] || 'wp-pill--inconc')
// The candidate match: the game the grade is set by, when the shirt has been graded on these results, so it is always
// the game the report names. Otherwise the closest game: the most confirmed photos, then the most matching features.
// It stays a candidate until a user confirms it, which never happens on this page: the results only compile evidence.
const gradeGame = ref(null)
const candidate = computed(() => {
  const ranked = rankGames(run.value?.comparisons).filter((g) => !gameOff(g.game))
  return ranked.find((g) => g.game === gradeGame.value) || ranked[0] || null
})
async function loadGradeGame() {
  try {
    const d = await api.get(`/api/shirts/${run.value.shirt.id}/grading`)
    gradeGame.value = d.gradedRunId === run.value.id ? d.result?.matchedGames?.find((g) => g.setsGrade)?.game ?? null : null
  } catch { gradeGame.value = null }
}
// There is always one when any photo was checked; with nothing matching clearly it is only called the closest game.
const candidateLabel = computed(() => !candidate.value ? 'No candidate match' : candidate.value.attributesMatched ? 'Candidate match' : 'Closest game')
const candidateHeadline = computed(() => !candidate.value ? 'No candidate match: no photo could be checked against your shirt'
  : `${candidateLabel.value}: ${candidate.value.game}${candidate.value.attributesMatched ? '' : ' (no feature matches clearly)'}`)
// The run's result for a game (the grading variables the server counted from the AI's readings).
const gameResult = (game) => (run.value?.games || []).find((g) => g.game === game) || null
// The candidate game's photos meeting the photo rule, against the 3 a full photo match needs (no scores out of 100).
const overallScore = computed(() => candidate.value ? gameResult(candidate.value.game)?.photosCombined ?? 0 : null)
// While the analysis runs: the candidates grouped by match (game), the match with the most candidates first.
// Photos scanned but never compared, grouped by game (most first), each with the reason.
const notComparedGroups = computed(() => {
  const by = new Map()
  for (const p of run.value?.notCompared || []) {
    if (!by.has(p.game)) by.set(p.game, [])
    by.get(p.game).push(p)
  }
  return [...by].map(([game, items]) => ({ game, items })).sort((a, b) => b.items.length - a.items.length || a.game.localeCompare(b.game))
})

const liveGroups = computed(() => {
  const groups = new Map()
  for (const c of run.value?.candidates || []) {
    const g = c.image?.event || UNKNOWN_GAME
    if (!groups.has(g)) groups.set(g, [])
    groups.get(g).push(c)
  }
  return [...groups].map(([game, items]) => ({ game, items, compared: items.filter((c) => c.compared).length }))
    .sort((a, b) => b.items.length - a.items.length || a.game.localeCompare(b.game))
})
const DIAL_C = 2 * Math.PI * 62
const dialColor = '#0B7A46'
const dialOffset = computed(() => DIAL_C * (1 - Math.min(1, (overallScore.value ?? 0) / 3)))

// Index into the evidence photos currently shown (null = viewer closed); previous/next steps through them in order.
const zoom = ref(null)
const viewerPhotos = computed(() => (run.value ? shown.value : []).map((c) => ({
  src: apiUrl(`/api/source-images/${c.image.id}/file`),
  title: `Image ${c.image.id} · ${verdictLabel(c.verdict)} (${c.score} matching)`,
  subtitle: [c.image.event, c.image.externalKey].filter(Boolean).join(' · '),
})))

// ---- Bullet points (PointList) ----
// Newer reports come with bullet points; older ones are split into points from their paragraphs.
const summaryPoints = computed(() => run.value?.report?.summary?.length ? run.value.report.summary : toPoints(run.value?.report?.conclusion).slice(0, 6))
// Every checked detail on a photo (except generic kit-level ones), as one chip per category: green = agrees,
// red = doesn't, grey = couldn't be seen. A category with several features takes its strongest signal
// (a clear mismatch outranks an agreement), so the same detail never shows as both a tick and a cross.
const detailChips = (c) => {
  const rank = { Inconsistent: 0, Consistent: 1, NotVisible: 2 }
  const byLabel = new Map()
  for (const f of c.findings) {
    if (f.rejected || isStandardArea(f.area)) continue
    const label = splitWords(f.category)
    const cur = byLabel.get(label)
    if (!cur || (rank[f.result] ?? 3) < (rank[cur.result] ?? 3)) byLabel.set(label, { label, result: f.result })
  }
  return [...byLabel.values()]
}
const chipClass = (ch) => (ch.result === 'Consistent' ? '' : ch.result === 'Inconsistent' ? 'wp-chip--neg' : 'wp-chip--neutral')
const chipIcon = (ch) => (ch.result === 'Consistent' ? 'check' : ch.result === 'Inconsistent' ? 'close' : 'visibility_off')
// The AI's own confidence (its "second opinion"), shown advisory next to the fixed-rule verdict.
const AI_CONF = { VeryLow: 1, Low: 2, Medium: 3, High: 4, VeryHigh: 5 }
const AI_LABEL = { 1: 'Very low', 2: 'Low', 3: 'Medium', 4: 'High', 5: 'Very high' }
const aiConfLabel = (c) => AI_LABEL[AI_CONF[c]] || ''
// A game's AI confidence as a 1-5 number (average of its photos) and as a label.
const aiGameNum = (g) => {
  const vals = (g.items || []).map((c) => AI_CONF[c.modelConfidence]).filter(Boolean)
  return vals.length ? Math.round(vals.reduce((a, b) => a + b, 0) / vals.length) : 0
}
const aiGameConf = (g) => AI_LABEL[aiGameNum(g)] || ''
// Direction each side leans: +1 "is the shirt", -1 "isn't", 0 neutral. Flag only when they point opposite ways,
// so Inconclusive/Medium cases never raise a flag — it lights up only when a second look is genuinely warranted.
const ruleDir = (v) => (v === 'Match' || v === 'ProbableMatch' ? 1 : v === 'NotMatch' ? -1 : 0)
const aiDirNum = (n) => (n >= 4 ? 1 : n > 0 && n <= 2 ? -1 : 0)
const photoDisagrees = (c) => ruleDir(c.verdict) * aiDirNum(AI_CONF[c.modelConfidence] || 0) < 0
const gameDisagrees = (g) => ruleDir(g.verdict) * aiDirNum(aiGameNum(g)) < 0
const AI_TIP = 'The AI’s own confidence that this is your shirt. The verdict and score are set by fixed rules — this is a second opinion.'
// Which way the clash runs, for the tooltip when AI and rules disagree.
const clashTip = (leansMatch) => leansMatch
  ? 'The AI is confident this is your shirt, but the fixed rules were not. The verdict stays rule-based — worth a closer look.'
  : 'The fixed rules lean towards a match, but the AI is not confident. The verdict stays rule-based — worth a closer look.'
const photoAiTip = (c) => (photoDisagrees(c) ? clashTip(aiDirNum(AI_CONF[c.modelConfidence] || 0) > 0) : AI_TIP)
const gameAiTip = (g) => (gameDisagrees(g) ? clashTip(aiDirNum(aiGameNum(g)) > 0) : AI_TIP)
// Whether a photo has any close-up pairs to show beside it (located matching details, or matched pattern landmarks).
const hasCloseups = (c) => c.findings.some((f) => isUniqueMatch(f) && f.matchBox && f.refBox && f.refImageId)
  || !!((c.landmarkRegions?.length) && run.value?.shirtLandmarks)
// First key point of a report event, for the event row's one-liner.
const firstKey = (e) => e.keyPoints?.[0]?.point || ''
// The extra per-photo explanations, each behind a click.
function photoMore(c) {
  return [
    c.scoringExplanation && { point: 'Why we gave this verdict', detail: c.scoringExplanation },
    c.angleAndConditions && { point: 'What made this photo easier or harder to read', detail: c.angleAndConditions },
    c.additionalObservations?.length && {
      point: `Other marks on the shirt in this photo (${c.additionalObservations.length})`,
      detail: c.additionalObservations.map((o) => `• ${splitWords(o.category)} at ${o.region}: ${o.description}.`).join('\n'),
    },
  ].filter(Boolean)
}
// "What was seen" under each finding opens on click.
const openFindings = ref(new Set())
function toggleFinding(key) {
  const s = new Set(openFindings.value)
  s.has(key) ? s.delete(key) : s.add(key)
  openFindings.value = s
}
// Per-photo findings & close-ups, collapsed on screen (always printed).
const expanded = ref(new Set())
function toggleDetail(id) {
  const s = new Set(expanded.value)
  s.has(id) ? s.delete(id) : s.add(id)
  expanded.value = s
}
// Per-event reasoning, collapsed on screen (always printed).
const expEvents = ref(new Set())
function toggleEvent(i) {
  const s = new Set(expEvents.value)
  s.has(i) ? s.delete(i) : s.add(i)
  expEvents.value = s
}
// The three-step "how this works" strip; the full method stays available below it.
const methodStrip = [
  'We study your photos to list what makes your shirt one of a kind.',
  'Every library photo is searched for a player in your kit and number.',
  'Each sighting is scored by fixed rules — not an AI opinion — detail by detail.',
]
const methodFoot = 'Have a person check the findings before you rely on them. You can confirm or reject each photo above.'
const methodPoints = [
  { point: 'We studied your photos to find what makes your shirt one of a kind.',
    detail: 'Your reference photos were used to list the details that set your shirt apart from every other copy of the same kit, such as marks and stains, damage, printing flaws and where the fabric pattern falls, starting with what you asked the AI to look for. Each detail is rated on how permanent and how unusual it is.' },
  { point: 'Every photo was searched for a player wearing your kit and number.',
    detail: 'Each photo in the set was scanned for players in the same kit, and the possible sightings were kept for a closer look.' },
  { point: 'Each possible sighting was checked detail by detail.',
    detail: 'An AI vision model (Claude) compared every sighting with your shirt one detail at a time, taking the camera angle, movement and photo quality into account.' },
  { point: "Scores come from fixed rules, not the AI's opinion.",
    detail: 'The verdict and score for each photo are worked out by set rules from those findings. Marks, damage, printing flaws and where a random pattern falls count the most, and a clear mismatch on one of those rules a photo out. Where the badge, sponsor, name or number sits counts for much less, because it is nearly the same on every shirt.' },
  { point: "Mud and stains never count against a match.",
    detail: "They change from game to game, so a clean shirt in one photo and a muddy one in another can still be the same shirt. They're used to link photos from the same match together instead." },
  { point: 'Have a person check the findings before you rely on them.',
    detail: 'The AI can be wrong. You can confirm or reject each photo above, and those decisions are shown on the report.' },
]

// The live candidate grid (while a run is in progress) has its own viewer, stepping through the candidates in order.
// The grid re-sorts as scores arrive, so the order is frozen when a photo is opened; verdicts still update live.
const candZoom = ref(null)
const candOrder = ref([]) // sightingIds, in the order they were shown when opened
function openCandidate(i) {
  candOrder.value = run.value.candidates.map((c) => c.sightingId)
  candZoom.value = i
}
const candidatePhotos = computed(() => candOrder.value
  .map((id) => run.value?.candidates?.find((c) => c.sightingId === id)).filter(Boolean).map((c) => ({
  src: apiUrl(`/api/source-images/${c.image.id}/file`),
  title: `Image ${c.image.id} · ${c.compared ? `${verdictLabel(c.verdict)} (${c.score} matching)` : 'Waiting to be compared'}`,
  subtitle: [c.image.event, c.image.externalKey].filter(Boolean).join(' · '),
})))

const finished = computed(() => ['Completed', 'Failed'].includes(run.value?.status))
const progress = computed(() => {
  const r = run.value
  if (!r) return 0
  const stages = { Queued: 0, Fingerprinting: 0.05, Scanning: 0.1, Comparing: 0.6, Reporting: 0.95 }
  let p = stages[r.status] ?? 1
  if (r.status === 'Scanning' && r.totalImages) p += 0.5 * (r.scannedImages / r.totalImages)
  if (r.status === 'Comparing' && r.candidateCount) p += 0.35 * (r.comparedCount / r.candidateCount)
  return p
})
// The report is about where the shirt WAS worn: photos ruled out are never shown. Inconclusive ones are optional.
const strong = (c) => ['Match', 'ProbableMatch'].includes(c.verdict)
// While the report is hidden, photos ruled out by a detail are shown too (only photos of someone else or another
// sleeve length, and those you marked not a match, stay hidden), so you can see what didn't match.
const reportable = computed(() => run.value.comparisons.filter((c) => REPORT_ENABLED
  ? c.verdict !== 'NotMatch'
  : c.review !== 'Rejected' && !(c.scoringExplanation || '').includes('Not used:')))
const shown = computed(() => (showAll.value ? reportable.value : reportable.value.filter(strong)))
const hiddenCount = computed(() => reportable.value.filter((c) => !strong(c)).length)
// The photos shown, grouped by game, each game rated from all of its photos. While the report is hidden the games
// follow the closest-match order.
const closestOrder = computed(() => rankGames(run.value?.comparisons).map((g) => g.game))
const shownGroups = computed(() => {
  const groups = groupByGame(shown.value, (c) => c.image.event, run.value)
  if (REPORT_ENABLED) return groups
  const pos = (g) => { const i = closestOrder.value.indexOf(g.game); return i < 0 ? Infinity : i }
  return groups.sort((a, b) => pos(a) - pos(b))
})
// Jump from the closest-match list to a game's photos.
const gameAnchor = (game) => `game-${String(game).replace(/[^a-z0-9]+/gi, '-')}`
function showGame(game) {
  if (!shownGroups.value.some((g) => g.game === game)) showAll.value = true
  setTimeout(() => document.getElementById(gameAnchor(game))?.scrollIntoView({ behavior: 'smooth', block: 'start' }), 50)
}
const matchEvents = computed(() => (run.value.report?.events ?? []).filter((e) => e.confidence !== 'Excluded' && e.supportingImageIds.length && !eventExcluded(builder.value, run.value, e)))
// Only fine details are shown: design-level features (the kit has a sponsor, badge, patch) prove nothing.
const isDesignLevel = (f) => isStandardArea(f.area)
const visibleFindings = (c) => c.findings.filter((f) => !isDesignLevel(f) && (showUnseen.value.has(c.id) || f.result !== 'NotVisible' || f.examinerAnswer || f.rejected))
const notVisibleCount = (c) => c.findings.filter((f) => f.result === 'NotVisible' && !f.examinerAnswer && !f.rejected && !isDesignLevel(f)).length
// Photos where the details the AI couldn't see are shown too, so the examiner can answer them.
const showUnseen = ref(new Set())
function toggleShowAll(id) { const s = new Set(showUnseen.value); s.has(id) ? s.delete(id) : s.add(id); showUnseen.value = s; if (!expanded.value.has(id)) toggleDetail(id) }
const designLevelCount = (c) => c.findings.filter(isDesignLevel).length

let timer
async function load() {
  const loaded = await api.get(`/api/runs/${props.id}`)
  numberFeatures(runFeatureIds(loaded))
  run.value = loaded
  if (finished.value) clearInterval(timer)
  if (run.value.status === 'Completed' && !builder.value) builder.value = (await loadBuilder(run.value)).b
  if (run.value.status === 'Completed' && run.value.shirt?.id) await loadGradeGame()
}

// ---- Choosing photos and close-ups for the final report (saved to the report builder) ----
const builder = ref(null)
// Tell the user when the candidate changes (a detail unticked, a photo or game left out). Only once the results and
// the games left out of the report are both loaded, so opening the page never counts as a change.
watch(() => [candidate.value?.game ?? null, run.value?.status === 'Completed' && (!REPORT_ENABLED || !!builder.value)],
  ([game, ready]) => { if (ready) noteCandidate(run.value.id, game) }, { immediate: true })
const inReport = (c) => builder.value?.photos?.find((p) => p.comparisonId === c.id)
// A close-up comparison (your shirt next to the match photo) picked for the report. Picking one puts its photo in too.
function toggleCloseup(c, key, on) {
  const it = inReport(c)
  const cur = it.closeups ?? on ?? []
  it.closeups = cur.includes(key) ? cur.filter((k) => k !== key) : [...cur, key]
  if (it.closeups.length) it.include = true
  queueSave()
}
let saveTimer = null
function queueSave() {
  clearTimeout(saveTimer)
  saveTimer = setTimeout(() => saveBuilder(props.id, builder.value).catch(() => $q.notify({ type: 'negative', message: 'Couldn’t save your report choices' })), 600)
}

// Leaves a whole game out of the report (or puts it back). Saved with the report choices, so the report builder
// and the final report follow it.
function excludeGame(game, excluded) {
  setGameExcluded(builder.value, run.value, game, excluded)
  queueSave()
  $q.notify({ color: 'primary', textColor: 'white', icon: excluded ? 'block' : 'undo',
    message: excluded ? `${game} excluded from the report.` : `${game} put back in the report.` })
}

function scrollTo(imageId) {
  if (!run.value.comparisons.find((c) => c.image.id === imageId && strong(c))) showAll.value = true
  setTimeout(() => document.getElementById(`img-${imageId}`)?.scrollIntoView({ behavior: 'smooth' }), 50)
}

function review(c, status) {
  if (status === 'Unreviewed') return save(c, status, null)
  $q.dialog({ title: status === 'Confirmed' ? 'Count This Photo As A Match' : 'Mark This Photo Not A Match',
    message: (status === 'Confirmed' ? 'This overrides the AI and the rules for this photo.' : 'This photo will be left out of its game.') + ' Note (optional):', prompt: { model: c.reviewNote || '' }, ...(status === 'Confirmed' ? dialogButtons('Confirm', 'check_circle', 'positive') : dialogButtons('Reject', 'cancel', 'negative')) })
    .onOk((note) => save(c, status, note))
}
async function save(c, status, note) {
  await api.put(`/api/comparisons/${c.id}/review`, { review: status, note })
  c.review = status
  c.reviewNote = note
  c.reviewedBy = status === 'Unreviewed' ? null : 'you'
  c.reviewedUtc = status === 'Unreviewed' ? null : new Date().toISOString()
  const fresh = await api.get(`/api/runs/${props.id}`)
  const fc = fresh.comparisons.find((x) => x.id === c.id)
  if (fc) { c.verdict = fc.verdict; c.score = fc.score; c.scoringExplanation = fc.scoringExplanation }
  const changed = await rescored(c, fresh)
  // Only tell the user the game rescored when it actually did; otherwise just confirm the action.
  if (!changed) {
    const msg = { Confirmed: 'Counted as a match.', Rejected: 'Marked not a match.', Unreviewed: 'Back to the rules\' verdict.' }[status]
    if (msg) $q.notify({ color: 'primary', textColor: 'white', icon: status === 'Confirmed' ? 'check_circle' : status === 'Rejected' ? 'block' : 'undo', message: msg })
  }
}
async function setAnswer(c, f, answer) {
  const r = await api.put(`/api/comparisons/${c.id}/findings/${f.shirtFeatureId}/review`, { rejected: false, answer })
  await afterFindingReview(c, f.shirtFeatureId, r, `${featureNo(f.shirtFeatureId)} ${answer ? 'set to ' + answerLabel(answer) : 'back to the AI\'s answer'}.`)
}
async function rejectDetail(c, featureId, rejected) {
  const r = await api.put(`/api/comparisons/${c.id}/findings/${featureId}/review`, { rejected })
  await afterFindingReview(c, featureId, r, `${featureNo(featureId)} ${rejected ? 'removed' : 'restored'}.`)
}
async function afterFindingReview(c, featureId, r, lead) {
  c.verdict = r.verdict
  c.score = r.score
  c.scoringExplanation = r.scoringExplanation
  const fresh = await api.get(`/api/runs/${props.id}`)
  const fc = fresh.comparisons.find((x) => x.id === c.id)
  if (fc) c.findings = fc.findings
  // The report builder copies each photo's score: keep it in step with the rescore.
  if (builder.value) { refreshScores(builder.value, run.value); queueSave() }
  await rescored(c, fresh, `${lead} This photo: ${verdictLabel(r.verdict)} · ${r.score} unique feature(s) matching.`)
}
// Refreshes the games/report after a review and returns whether this photo's game actually changed. Only notifies when
// it did (or when given a lead line, e.g. a finding was removed), so confirming a match no longer claims a rescore.
async function rescored(c, fresh = null, lead = '') {
  const prev = (run.value.games || []).find((x) => x.game === c.image.event)
  fresh ??= await api.get(`/api/runs/${props.id}`)
  run.value.games = fresh.games
  run.value.report = fresh.report
  const g = (fresh.games || []).find((x) => x.game === c.image.event)
  const changed = !!g && (!prev || prev.score !== g.score || prev.verdict !== g.verdict)
  if (g && (changed || lead))
    $q.notify({ color: 'primary', textColor: 'white', icon: 'calculate', message: `${lead ? lead + ' ' : ''}${c.image.event} ${changed ? 'rescored' : 'unchanged'}: ${verdictLabel(g.verdict)} · ${g.photosCombined} matching photo${g.photosCombined === 1 ? "" : "s"}, ${g.score} unique feature${g.score === 1 ? "" : "s"}` })
  return changed
}

function print() {
  showAll.value = false
  setTimeout(() => window.print(), 100)
}

const rewriting = ref(false)
function rewriteReport() {
  $q.dialog({
    title: 'Rewrite This Summary?',
    message: 'The summary, match notes and next steps are written again in the latest style, from the checks already done. ' +
      'Nothing is scanned or compared again, so it takes about a minute and costs a few cents. The current wording is replaced.' +
      (builder.value?.excludedGames?.length ? ` Games you excluded are left out: ${builder.value.excludedGames.join(', ')}.` : ''),
    ...dialogButtons('Rewrite', 'auto_fix_high'),
  }).onOk(async () => {
    rewriting.value = true
    try {
      // Save any game just excluded first: the rewrite reads the excluded games from the saved report choices.
      if (builder.value) { clearTimeout(saveTimer); await saveBuilder(props.id, builder.value) }
      const oldHeadline = run.value.report?.headline ?? ''
      const { costUsd } = await api.post(`/api/runs/${props.id}/rewrite-report`)
      await load()
      // The report builder's AI-written text follows the rewrite (your own edits are kept).
      if (builder.value) { refreshFromReport(builder.value, run.value, oldHeadline); await saveBuilder(props.id, builder.value) }
      $q.notify({ type: 'positive', message: `Summary rewritten (cost $${Number(costUsd || 0).toFixed(2)})` })
    } finally { rewriting.value = false }
  })
}

// A brand-new run of the same shirt and library that reuses nothing from earlier runs. This run is kept as it is.
const restarting = ref(false)
function runFromScratch() {
  const last = Number(run.value.costUsd || 0)
  $q.dialog({
    title: 'Run Again From Scratch?',
    message: `This analyses your shirt again, then scans and compares every photo in "${run.value.library?.name}" again. Nothing is reused from earlier runs, so it costs a full run${last ? ` (this run cost $${last.toFixed(2)})` : ''}, and takes as long. Results #${run.value.id} is kept, with your decisions on it; the new run doesn't carry them over. The details and circles on your shirt are redone, including any circles you moved; details you added or verified are kept. The shirt's setup steps will show the new run.`,
    ...dialogButtons('Run Again', 'restart_alt', 'warning'),
  }).onOk(async () => {
    restarting.value = true
    try {
      const go = await checkPhotosBeforeRun($q, run.value.shirt.id, true)
      if (!go) return
      const { id } = await api.post('/api/runs', { shirtId: run.value.shirt.id, libraryId: run.value.library.id, economy: run.value.economy, model: run.value.model, fromScratch: true, reanalyse: go.reanalyse })
      $q.notify({ color: 'primary', textColor: 'white', icon: 'restart_alt', message: `Started Results #${id} from scratch.` })
      if (props.embedded) emit('restarted', id)
      else router.push(companyPath(`/results/${id}`))
    } finally { restarting.value = false }
  })
}
function remove() {
  $q.dialog({ title: 'Delete These Results?', message: 'This permanently deletes the results: the summary, every photo check, and your confirm and reject decisions.'
    + ' Any report builder edits and signature go too. Your shirt and its photos, and the photo library, are not affected. This cannot be undone. You can run a new analysis at any time, but it will cost again.', ...dialogButtons('Delete', 'delete', 'negative') }).onOk(async () => { await api.del(`/api/runs/${props.id}`); router.push(companyPath('/results')) })
}

onMounted(async () => { await load(); if (!finished.value) timer = setInterval(load, 3000) })
onUnmounted(() => clearInterval(timer))
</script>

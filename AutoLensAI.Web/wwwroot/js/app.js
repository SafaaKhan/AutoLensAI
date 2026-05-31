// AutoLens AI — App Page JavaScript
// Handles: slot management, EXIF reading, AJAX to Razor Pages handlers, result rendering

const SLOTS = [
  { id: 'front',   label: 'Front View',  icon: '🚗' },
  { id: 'rear',    label: 'Rear View',   icon: '🔙' },
  { id: 'left',    label: 'Left Side',   icon: '◀'  },
  { id: 'right',   label: 'Right Side',  icon: '▶'  },
  { id: 'chassis', label: 'Chassis/VIN', icon: '🔢' },
];

let sessionCode = null;
let sessionId   = null;
let slotFiles   = {};   // slotId → { file, exif }
let results     = {};   // slotId → result object
let running     = false;

// ── Init ──────────────────────────────────────────────────────────────────

window.addEventListener('DOMContentLoaded', async () => {
  const resp = await postJson('/App?handler=CreateSession', { vehicleRef: null });
  sessionCode = resp.sessionCode;
  sessionId   = resp.sessionId;
  document.getElementById('sessionCode').textContent = sessionCode;
  document.getElementById('sessionTime').textContent = 'Started: ' + new Date().toLocaleString();
});

// ── Drag & drop ───────────────────────────────────────────────────────────

function handleDrop(event, slotId) {
  event.preventDefault();
  document.getElementById('drop-' + slotId).classList.remove('drag-over');
  const file = event.dataTransfer.files[0];
  if (file) processFile(slotId, file);
}

function onFileSelected(slotId, input) {
  const file = input.files[0];
  if (file) processFile(slotId, file);
  input.value = '';
}

// ── File processing ───────────────────────────────────────────────────────

async function processFile(slotId, file) {
  if (!file.type.startsWith('image/')) { showToast('Please upload an image file.'); return; }
  if (file.size > 20 * 1024 * 1024)   { showToast('File too large — max 20MB.');    return; }

  const exif = await readExif(file);
  const preview = await readPreview(file);

  slotFiles[slotId] = { file, exif };
  delete results[slotId];

  const slot = document.getElementById('slot-' + slotId);
  slot.className = 'al-slot has-file';

  // Preview
  document.getElementById('drop-' + slotId).style.display = 'none';
  const prevEl = document.getElementById('prev-' + slotId);
  prevEl.style.display = 'block';
  document.getElementById('img-' + slotId).src = preview;
  document.getElementById('scan-' + slotId).style.display = 'none';
  document.getElementById('liveReject-' + slotId).style.display = 'none';
  document.getElementById('reupload-' + slotId).style.display = 'none';

  // EXIF badge
  const badge = document.getElementById('exifBadge-' + slotId);
  badge.style.display = 'inline-block';
  badge.textContent   = exif.hasExif ? 'EXIF ✓' : 'NO EXIF';
  badge.style.background = exif.hasExif ? 'rgba(61,255,160,.15)' : 'rgba(255,69,96,.15)';
  badge.style.color      = exif.hasExif ? 'var(--al-ok)' : 'var(--al-err)';
  badge.style.border     = exif.hasExif ? '1px solid rgba(61,255,160,.3)' : '1px solid rgba(255,69,96,.3)';

  // Dot
  document.getElementById('dot-' + slotId).style.background = 'var(--al-mu2)';

  // Clear tags / reason
  document.getElementById('tags-' + slotId).innerHTML = '';
  const reasonEl = document.getElementById('reason-' + slotId);
  reasonEl.style.display = 'none';
  reasonEl.textContent   = '';

  updateProgress();
}

function clearSlot(slotId) {
  delete slotFiles[slotId];
  delete results[slotId];

  document.getElementById('slot-' + slotId).className = 'al-slot';
  document.getElementById('drop-' + slotId).style.display = '';
  document.getElementById('prev-' + slotId).style.display = 'none';
  document.getElementById('tags-' + slotId).innerHTML = '';
  document.getElementById('dot-' + slotId).style.background = 'var(--al-bd2)';
  const reasonEl = document.getElementById('reason-' + slotId);
  reasonEl.style.display = 'none';
  reasonEl.textContent = '';
  updateProgress();
}

// ── EXIF reader (browser-side, first 64KB) ────────────────────────────────

function readExif(file) {
  return new Promise(resolve => {
    if (!file.type.includes('jpeg') && !file.type.includes('jpg')) {
      resolve({ hasExif: false, hasGps: false, reason: 'Non-JPEG' }); return;
    }
    const reader = new FileReader();
    reader.onload = e => {
      const arr = new Uint8Array(e.target.result);
      let hasExif = false, hasGps = false;
      for (let i = 0; i < Math.min(arr.length - 1, 65536); i++) {
        if (arr[i] === 0xFF && arr[i + 1] === 0xE1) hasExif = true;
        if (arr[i] === 0x88 && arr[i + 1] === 0x25) hasGps  = true;
      }
      resolve({ hasExif, hasGps, reason: hasExif ? 'EXIF found' : 'No EXIF' });
    };
    reader.onerror = () => resolve({ hasExif: false, hasGps: false, reason: 'Read error' });
    reader.readAsArrayBuffer(file.slice(0, 65536));
  });
}

function readPreview(file) {
  return new Promise(resolve => {
    const r = new FileReader();
    r.onload = e => resolve(e.target.result);
    r.readAsDataURL(file);
  });
}

// ── Progress ──────────────────────────────────────────────────────────────

function updateProgress() {
  const n = Object.keys(slotFiles).length;
  document.getElementById('upCount').textContent = n;
  document.getElementById('analyzeBtn').disabled = n === 0 || running;
  document.getElementById('progBar').style.width = (n / 5 * 100) + '%';
}

// ── Analyze ───────────────────────────────────────────────────────────────

async function analyzeAll() {
  if (running || !sessionId) return;
  running = true;
  document.getElementById('analyzeBtn').disabled = true;
  document.getElementById('btnTxt').textContent = 'UPLOADING…';
  document.getElementById('btnSp').style.display = 'inline-block';

  // Show results section
  document.getElementById('resultsSec').style.display = 'block';

  try {
    // 1. Upload each file to server
    for (const [slotId, { file }] of Object.entries(slotFiles)) {
      setSlotAnalyzing(slotId, true);
      const fd = new FormData();
      fd.append('sessionId', sessionId);
      fd.append('slotName',  slotId);
      fd.append('file',      file);
      await fetch('/App?handler=UploadImage', {
        method: 'POST',
        body: fd,
        headers: { 'RequestVerificationToken': getToken() }
      });
    }

    // 2. Trigger analysis
    document.getElementById('btnTxt').textContent = 'ANALYZING…';
    const resp = await postJson('/App?handler=Analyze', { sessionCode });
    
    // 3. Apply results
    for (const img of resp.images) {
      results[img.slot] = img;
      applySlotResult(img.slot, img);
    }

    renderSummary(resp);
    renderOverallVerdict(resp);
    renderCards(resp);
    showToast('Analysis complete ✓', true);

  } catch (err) {
    showToast('Error: ' + err.message);
  } finally {
    running = false;
    document.getElementById('btnTxt').textContent = 'RE-ANALYZE';
    document.getElementById('btnSp').style.display = 'none';
    document.getElementById('analyzeBtn').disabled = false;
    SLOTS.forEach(s => setSlotAnalyzing(s.id, false));
  }
}

function setSlotAnalyzing(slotId, on) {
  const slot = document.getElementById('slot-' + slotId);
  if (!slot) return;
  if (on) {
    slot.className = 'al-slot has-file analyzing';
    document.getElementById('scan-' + slotId).style.display = 'block';
  } else {
    document.getElementById('scan-' + slotId).style.display = 'none';
  }
}

function applySlotResult(slotId, r) {
  const slot = document.getElementById('slot-' + slotId);
  if (!slot) return;
  const isRej = r.verdict === 'Invalid';
  const isWarn = r.verdict === 'Warning';
  slot.className = 'al-slot has-file ' + (isRej ? 'rejected needs-reupload' : isWarn ? 'warning' : 'accepted');

  document.getElementById('dot-' + slotId).style.background =
    isRej ? 'var(--al-err)' : isWarn ? 'var(--al-warn)' : 'var(--al-ok)';

  // Liveness overlay
  if (!r.isLivePhoto) {
    document.getElementById('liveReject-' + slotId).style.display = 'flex';
    document.getElementById('reupload-' + slotId).style.display = 'flex';
  }

  // Reason
  if (isRej && r.rejectionReason) {
    const el = document.getElementById('reason-' + slotId);
    el.textContent   = '↑ ' + r.rejectionReason;
    el.style.display = 'block';
  }

  // Mini tags
  const t = (cls, txt) => `<span class="al-tag al-tag-${cls}">${txt}</span>`;
  let h = '';
  h += t(r.isLivePhoto ? 'g' : 'r', r.isLivePhoto ? '✓ Live' : '✗ Not Live');
  if (r.detectedView) h += t('b', r.detectedView);
  if (!r.matchesSlot) h += t('o', '⚠ Slot');
  if (r.vinNumber)    h += t('y', 'VIN✓');
  if (r.licensePlate) h += t('o', 'Plate✓');
  if (r.damageDetected) h += t('r', 'Damage');
  document.getElementById('tags-' + slotId).innerHTML = h;
}

// ── Summary & Verdict ─────────────────────────────────────────────────────

function renderSummary(r) {
  document.getElementById('sumTotal').textContent = r.totalImages;
  document.getElementById('sumAcc').textContent   = r.acceptedImages;
  document.getElementById('sumRej').textContent   = r.rejectedImages;
  document.getElementById('sumVin').textContent   = r.images.filter(i=>i.vinNumber).length;
  document.getElementById('sumPlate').textContent = r.images.filter(i=>i.licensePlate).length;
}

function renderOverallVerdict(r) {
  const el = document.getElementById('overallVerdict');
  const icon  = document.getElementById('ovIcon');
  const title = document.getElementById('ovTitle');
  const sub   = document.getElementById('ovSub');

  if (r.status === 'Passed') {
    el.style.borderColor = 'rgba(61,255,160,.3)';
    el.style.background  = 'rgba(61,255,160,.04)';
    icon.textContent  = '✅';
    title.textContent = 'INSPECTION PASSED';
    title.style.color = 'var(--al-ok)';
    sub.textContent   = 'All 5 images verified as live photographs.';
  } else if (r.status === 'Failed') {
    el.style.borderColor = 'rgba(255,69,96,.3)';
    el.style.background  = 'rgba(255,69,96,.04)';
    icon.textContent  = '❌';
    title.textContent = 'INSPECTION FAILED';
    title.style.color = 'var(--al-err)';
    sub.textContent   = 'All images rejected. Please reupload live photos.';
  } else {
    el.style.borderColor = 'rgba(255,181,71,.3)';
    el.style.background  = 'rgba(255,181,71,.04)';
    icon.textContent  = '⚠️';
    title.textContent = 'PARTIALLY COMPLETE';
    title.style.color = 'var(--al-warn)';
    sub.textContent   = `${r.acceptedImages}/${r.totalImages} accepted. Reupload highlighted slots.`;
  }
}

function renderCards(r) {
  const con = document.getElementById('rcards');
  con.innerHTML = '';
  for (const img of r.images) {
    const slot = SLOTS.find(s => s.id === img.slot) || { label: img.slot, icon: '📷' };
    const vc   = img.verdict === 'Valid' ? 'vchip-v' : img.verdict === 'Warning' ? 'vchip-w' : 'vchip-i';
    const qc   = img.qualityScore >= 75 ? '#3dffa0' : img.qualityScore >= 50 ? '#ffb547' : '#ff4560';

    const card = document.createElement('div');
    card.className = 'col-md-6 col-xl-4';
    card.innerHTML = `
      <div class="al-result-card">
        <div class="al-result-head">
          <span class="fw-semibold small">${slot.icon} ${slot.label}</span>
          <span class="vchip ${vc}">${img.verdict}</span>
        </div>
        <div class="p-3 d-flex flex-column gap-3">
          ${img.imageUrl ? `<img src="${img.imageUrl}" style="width:100%;height:110px;object-fit:cover;border-radius:8px" alt="">` : ''}
          <div class="bg-s2 rounded-2 p-2 small text-mu2 fst-italic">${img.rejectionReason || img.analysisNotes || '—'}</div>
          ${img.verdict === 'Invalid' ? `
          <div class="d-flex align-items-center gap-2 small p-2 rounded-2" style="background:rgba(255,107,71,.1);border:1px solid rgba(255,107,71,.3);cursor:pointer;color:var(--al-acc3)">
            🔄 <span>Reupload ${slot.label}</span>
            <input type="file" accept="image/*" style="position:absolute;opacity:0;cursor:pointer" onchange="onFileSelected('${img.slot}',this)"/>
          </div>` : ''}
          <div>
            <div class="text-mu" style="font-size:8px;letter-spacing:2px;text-transform:uppercase;margin-bottom:5px;border-bottom:1px solid var(--al-bd);padding-bottom:4px">Classification</div>
            <div class="d-flex flex-wrap gap-1">
              <span class="al-tag ${img.isLivePhoto?'al-tag-g':'al-tag-r'}">${img.isLivePhoto?'📸 Live':'🚫 Not Live'}</span>
              <span class="al-tag ${img.hasExif?'al-tag-g':'al-tag-r'}">${img.hasExif?'EXIF ✓':'No EXIF ✗'}</span>
              <span class="al-tag al-tag-b">👁 ${img.detectedView||'?'} ${img.viewConfidence?`(${img.viewConfidence}%)`:''}
              </span>
              ${!img.matchesSlot?'<span class="al-tag al-tag-o">⚠ Wrong Slot</span>':''}
            </div>
          </div>
          <div>
            <div class="text-mu" style="font-size:8px;letter-spacing:2px;text-transform:uppercase;margin-bottom:5px;border-bottom:1px solid var(--al-bd);padding-bottom:4px">Quality</div>
            <div class="d-flex align-items-center gap-2">
              <div class="al-score-bar flex-grow-1"><div class="al-score-fill" style="width:${img.qualityScore}%;background:${qc}"></div></div>
              <span class="mono small" style="color:${qc}">${img.qualityScore}</span>
            </div>
            <div class="d-flex flex-wrap gap-1 mt-1">
              ${img.isScreenshot?'<span class="al-tag al-tag-r">🖥 Screenshot</span>':''}
              ${img.isBlurry?'<span class="al-tag al-tag-o">〰 Blurry</span>':'<span class="al-tag al-tag-g">✓ Sharp</span>'}
            </div>
          </div>
          <div>
            <div class="text-mu" style="font-size:8px;letter-spacing:2px;text-transform:uppercase;margin-bottom:5px;border-bottom:1px solid var(--al-bd);padding-bottom:4px">OCR</div>
            <div class="bg-s2 rounded-2 p-2 d-flex justify-content-between small mb-1">
              <div><div class="text-mu" style="font-size:8px">VIN</div><div class="mono ${img.vinNumber?'text-acc2':'text-mu'}">${img.vinNumber||'Not found'}</div></div>
              ${img.vinNumber?`<span class="al-tag ${img.vinConfidence>=80?'al-tag-g':img.vinConfidence>=50?'al-tag-y':'al-tag-r'}">${img.vinConfidence}%</span>`:''}
            </div>
            <div class="bg-s2 rounded-2 p-2 d-flex justify-content-between small">
              <div><div class="text-mu" style="font-size:8px">Plate</div><div class="mono ${img.licensePlate?'text-acc2':'text-mu'}">${img.licensePlate||'Not found'}${img.plateCountry?` (${img.plateCountry})`:''}</div></div>
              ${img.licensePlate?`<span class="al-tag ${img.plateConfidence>=80?'al-tag-g':img.plateConfidence>=50?'al-tag-y':'al-tag-r'}">${img.plateConfidence}%</span>`:''}
            </div>
          </div>
          <div>
            <div class="text-mu" style="font-size:8px;letter-spacing:2px;text-transform:uppercase;margin-bottom:5px;border-bottom:1px solid var(--al-bd);padding-bottom:4px">Damage</div>
            <span class="al-tag ${img.damageDetected?'al-tag-r':'al-tag-g'}">${img.damageDetected?`⚠ ${img.damageSeverity}`:'✓ No damage'}</span>
          </div>
        </div>
      </div>`;
    con.appendChild(card);
  }
}

// ── Report & Share ─────────────────────────────────────────────────────────

function downloadReport() {
  const imgs = Object.values(results);
  if (!imgs.length) { showToast('No results yet.'); return; }
  let txt = `AutoLens AI Inspection Report\nSession: ${sessionCode}\nDate: ${new Date().toLocaleString()}\n\n`;
  txt += `=== SUMMARY ===\nTotal: ${imgs.length}\nAccepted: ${imgs.filter(r=>r.verdict==='Valid').length}\nRejected: ${imgs.filter(r=>r.verdict==='Invalid').length}\n\n`;
  txt += `=== PER IMAGE ===\n`;
  for (const r of imgs) {
    txt += `\n[${r.slot}]\nVerdict: ${r.verdict}\nLive: ${r.isLivePhoto}\nVIN: ${r.vinNumber||'N/A'}\nPlate: ${r.licensePlate||'N/A'}\nNotes: ${r.analysisNotes||'—'}\n`;
  }
  const a = document.createElement('a');
  a.href = URL.createObjectURL(new Blob([txt], {type:'text/plain'}));
  a.download = `autolens-${sessionCode}.txt`;
  a.click();
  showToast('Report downloaded ✓', true);
}

function shareSession() {
  const url = location.href + '?session=' + sessionCode;
  navigator.clipboard?.writeText(url).then(() => showToast('Link copied! ' + sessionCode, true));
}

// ── Utilities ─────────────────────────────────────────────────────────────

function getToken() {
  return document.querySelector('input[name="__RequestVerificationToken"]')?.value || '';
}

async function postJson(url, body) {
  const r = await fetch(url, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': getToken() },
    body: JSON.stringify(body),
  });
  if (!r.ok) throw new Error('HTTP ' + r.status);
  return r.json();
}

let toastTimer;
function showToast(msg, ok = false) {
  let el = document.getElementById('al-toast');
  if (!el) {
    el = document.createElement('div');
    el.id = 'al-toast';
    el.style.cssText = 'position:fixed;bottom:20px;right:20px;z-index:9999;padding:10px 16px;border-radius:10px;font-size:12px;transition:all .35s;transform:translateY(80px);opacity:0;max-width:320px';
    document.body.appendChild(el);
  }
  el.textContent = msg;
  el.style.background = ok ? 'rgba(61,255,160,.1)'  : 'rgba(255,69,96,.1)';
  el.style.border     = ok ? '1px solid rgba(61,255,160,.3)' : '1px solid rgba(255,69,96,.3)';
  el.style.color      = ok ? 'var(--al-ok)' : 'var(--al-err)';
  el.style.transform  = 'translateY(0)';
  el.style.opacity    = '1';
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => { el.style.transform='translateY(80px)'; el.style.opacity='0'; }, 4000);
}

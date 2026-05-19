/* ═══════════════════════════════════════════════════════════════
   Smart Appointment System — Global JavaScript
   ═══════════════════════════════════════════════════════════════ */

// ── Sidebar toggle (mobile) ─────────────────────────────────────
function toggleSidebar() {
    document.querySelector('.sidebar').classList.toggle('open');
    document.querySelector('.sidebar-overlay')?.classList.toggle('open');
}

document.querySelector('.sidebar-overlay')?.addEventListener('click', toggleSidebar);

// ── Auto-dismiss Bootstrap alerts ──────────────────────────────
setTimeout(() => {
    document.querySelectorAll('.alert-dismissible').forEach(el => {
        const bsAlert = bootstrap.Alert.getOrCreateInstance(el);
        bsAlert.close();
    });
}, 4500);

// ── Show Bootstrap Toast helper ────────────────────────────────
function showToast(message, type = 'success') {
    const container = document.getElementById('toastContainer');
    if (!container) return;

    const id = 'toast-' + Date.now();
    const icon = type === 'success' ? '✅' : type === 'error' ? '❌' : 'ℹ️';
    const bg   = type === 'success' ? 'text-bg-success' : type === 'error' ? 'text-bg-danger' : 'text-bg-info';

    container.insertAdjacentHTML('beforeend', `
      <div id="${id}" class="toast ${bg} border-0 shadow" role="alert" aria-live="assertive">
        <div class="d-flex align-items-center gap-2 p-3">
          <span>${icon}</span>
          <div class="me-auto fw-semibold">${message}</div>
          <button type="button" class="btn-close btn-close-white" data-bs-dismiss="toast"></button>
        </div>
      </div>`);

    const el = document.getElementById(id);
    const toast = new bootstrap.Toast(el, { delay: 4000 });
    toast.show();
    el.addEventListener('hidden.bs.toast', () => el.remove());
}

// ── Notification badge (poll every 60s) ────────────────────────
async function refreshNotifBadge() {
    try {
        const res = await fetch('/Notification/UnreadCount');
        if (!res.ok) return;
        const data = await res.json();
        const badge = document.getElementById('notifBadge');
        if (!badge) return;
        if (data.count > 0) {
            badge.textContent = data.count > 99 ? '99+' : data.count;
            badge.style.display = 'flex';
        } else {
            badge.style.display = 'none';
        }
    } catch { /* silent */ }
}

if (document.getElementById('notifBadge')) {
    refreshNotifBadge();
    setInterval(refreshNotifBadge, 60000);
}

// ── Confirm delete modal helper ─────────────────────────────────
function confirmAction(message, formId) {
    if (confirm(message)) {
        document.getElementById(formId)?.submit();
    }
}

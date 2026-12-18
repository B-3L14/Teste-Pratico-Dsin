import {
  apiRequest,
  escapeHtml,
  formatCurrency,
  formatDateTime,
  formatDuration,
  getAppointmentStatusMeta,
  getItemStatusMeta,
  localDateTimeToIsoUtc,
  normalizeAppointmentStatus,
  normalizeItemStatus,
  showToast,
  toLocalDateInputValue,
  toLocalDateTimeInputValue
} from './api.js';

let activeTreatments = [];
const selectedTreatmentIds = new Set();
let currentSuggestedAppointmentId = null;
let currentSuggestedDateIso = null;
let onAppointmentCreatedCallback = null;
let editModalOnSaved = null;

export function initClientArea({ onAppointmentCreated } = {}) {
  onAppointmentCreatedCallback = onAppointmentCreated || null;

  initDefaultDateInputs();
  setupBookingEvents();
  setupHistoryEvents();
  setupEditAppointmentModal();
}

function initDefaultDateInputs() {
  const now = new Date();

  const defaultBooking = new Date(now);
  defaultBooking.setDate(defaultBooking.getDate() + 3);
  defaultBooking.setHours(10, 0, 0, 0);
  const bookingInput = document.getElementById('booking-datetime');
  if (bookingInput && !bookingInput.value) {
    bookingInput.value = toLocalDateTimeInputValue(defaultBooking);
  }

  const start = new Date(now);
  start.setDate(start.getDate() - 30);
  const end = new Date(now);
  end.setDate(end.getDate() + 60);

  const startInput = document.getElementById('client-filter-start');
  const endInput = document.getElementById('client-filter-end');
  if (startInput && !startInput.value) startInput.value = toLocalDateInputValue(start);
  if (endInput && !endInput.value) endInput.value = toLocalDateInputValue(end);
}

function setupBookingEvents() {
  const dateInput = document.getElementById('booking-datetime');
  const unifyBtn = document.getElementById('btn-unify-week');
  const confirmBtn = document.getElementById('btn-confirm-booking');

  dateInput.addEventListener('change', () => {
    checkSameWeekSuggestion();
  });

  unifyBtn.addEventListener('click', async () => {
    if (!currentSuggestedAppointmentId || !currentSuggestedDateIso) return;

    if (selectedTreatmentIds.size === 0) {
      showToast('Selecione ao menos um serviço antes de unificar com o primeiro agendamento.', 'warning');
      return;
    }

    unifyBtn.disabled = true;
    try {
      const existing = await apiRequest(`/api/appointments/${currentSuggestedAppointmentId}`);
      if (!existing) return;

      if (!existing.canClientEdit) {
        showToast(
          'O primeiro agendamento da semana está a menos de 2 dias e não pode ser alterado online. Entre em contato pelo telefone (14) 12345-6789.',
          'warning'
        );
        return;
      }

      const existingActiveIds = (existing.items || [])
        .filter((item) => normalizeItemStatus(item.status) !== 3)
        .map((item) => item.treatmentId);

      const mergedIds = Array.from(new Set([...existingActiveIds, ...selectedTreatmentIds]));
      if (mergedIds.length === existingActiveIds.length) {
        showToast('Os serviços selecionados já fazem parte do seu primeiro agendamento desta semana.', 'info');
        return;
      }

      await apiRequest(`/api/appointments/${existing.id}`, {
        method: 'PUT',
        body: {
          serviceDate: existing.serviceDate,
          treatmentIds: mergedIds
        }
      });

      selectedTreatmentIds.clear();
      renderBookingTreatments();
      updateBookingSummary();
      hideSameWeekBanner();
      showToast(
        `Serviços unificados no agendamento de ${formatDateTime(existing.serviceDate)}!`,
        'success'
      );
      if (typeof onAppointmentCreatedCallback === 'function') {
        onAppointmentCreatedCallback();
      }
    } catch {
      // Erro já exibido via toast pelo apiRequest
    } finally {
      unifyBtn.disabled = false;
    }
  });

  confirmBtn.addEventListener('click', async () => {
    if (selectedTreatmentIds.size === 0) {
      showToast('Selecione ao menos um serviço para agendar.', 'warning');
      return;
    }

    const serviceDate = localDateTimeToIsoUtc(dateInput.value);
    if (!serviceDate) {
      showToast('Informe uma data e horário válidos.', 'warning');
      return;
    }

    confirmBtn.disabled = true;
    try {
      await apiRequest('/api/appointments', {
        method: 'POST',
        body: {
          serviceDate,
          treatmentIds: Array.from(selectedTreatmentIds)
        }
      });
      selectedTreatmentIds.clear();
      renderBookingTreatments();
      updateBookingSummary();
      hideSameWeekBanner();
      showToast('Agendamento criado com sucesso! Aguarde a confirmação da Leila.', 'success');
      if (typeof onAppointmentCreatedCallback === 'function') {
        onAppointmentCreatedCallback();
      }
    } catch {
      // Erro já exibido via toast pelo apiRequest
    } finally {
      confirmBtn.disabled = false;
    }
  });
}

function setupHistoryEvents() {
  document.getElementById('btn-client-filter').addEventListener('click', () => {
    loadClientHistory();
  });
}

export async function loadClientBookingCatalog() {
  const grid = document.getElementById('client-treatments-grid');
  grid.innerHTML = '<div class="empty-state">Carregando serviços disponíveis...</div>';

  try {
    activeTreatments = (await apiRequest('/api/treatments')) || [];
    renderBookingTreatments();
    updateBookingSummary();
    await Promise.all([loadClientBusinessHours(), checkSameWeekSuggestion()]);
  } catch {
    grid.innerHTML = '<div class="empty-state">Não foi possível carregar o catálogo de serviços.</div>';
  }
}

async function loadClientBusinessHours() {
  const listEl = document.getElementById('booking-hours-list');
  if (!listEl) return;

  const daysOrder = [
    { value: 1, short: 'Seg' },
    { value: 2, short: 'Ter' },
    { value: 3, short: 'Qua' },
    { value: 4, short: 'Qui' },
    { value: 5, short: 'Sex' },
    { value: 6, short: 'Sáb' },
    { value: 0, short: 'Dom' }
  ];

  try {
    const slots = (await apiRequest('/api/business-hours', { auth: false, suppressToast: true })) || [];
    const byDay = new Map();
    for (const slot of slots) {
      const key = Number(slot.dayOfWeek);
      if (!byDay.has(key)) byDay.set(key, []);
      byDay.get(key).push(`${String(slot.startTime).slice(0, 5)}–${String(slot.endTime).slice(0, 5)}`);
    }

    listEl.innerHTML = daysOrder
      .map((day) => {
        const intervals = byDay.get(day.value);
        return `
          <li>
            <strong>${day.short}</strong>
            <span>${intervals?.length ? intervals.join(' | ') : '<span class="hours-closed">Fechado</span>'}</span>
          </li>
        `;
      })
      .join('');
  } catch {
    listEl.innerHTML = '<li>Não foi possível carregar os horários do salão.</li>';
  }
}

function renderBookingTreatments() {
  const grid = document.getElementById('client-treatments-grid');
  if (!activeTreatments.length) {
    grid.innerHTML = '<div class="empty-state">Nenhum serviço ativo disponível no momento.</div>';
    return;
  }

  grid.innerHTML = activeTreatments
    .map((t) => {
      const checked = selectedTreatmentIds.has(t.id);
      return `
        <article class="treatment-card ${checked ? 'selected' : ''}" data-treatment-id="${escapeHtml(t.id)}" tabindex="0" role="checkbox" aria-checked="${checked}">
          <div>
            <div class="treatment-top">
              <h4 class="treatment-name">${escapeHtml(t.beautyTreatment)}</h4>
              <input type="checkbox" class="treatment-checkbox" ${checked ? 'checked' : ''} tabindex="-1" aria-hidden="true" />
            </div>
            <p class="treatment-desc">${escapeHtml(t.description || 'Procedimento exclusivo do Salão da Leila.')}</p>
          </div>
          <div class="treatment-meta">
            <span class="treatment-price">${formatCurrency(t.price)}</span>
            <span class="treatment-duration">${formatDuration(t.duration)}</span>
          </div>
        </article>
      `;
    })
    .join('');

  grid.querySelectorAll('.treatment-card').forEach((card) => {
    const toggle = () => {
      const id = card.dataset.treatmentId;
      if (selectedTreatmentIds.has(id)) {
        selectedTreatmentIds.delete(id);
      } else {
        selectedTreatmentIds.add(id);
      }
      renderBookingTreatments();
      updateBookingSummary();
    };

    card.addEventListener('click', toggle);
    card.addEventListener('keydown', (e) => {
      if (e.key === 'Enter' || e.key === ' ') {
        e.preventDefault();
        toggle();
      }
    });
  });
}

function updateBookingSummary() {
  const selected = activeTreatments.filter((t) => selectedTreatmentIds.has(t.id));
  const totalPrice = selected.reduce((acc, t) => acc + Number(t.price || 0), 0);
  const totalDuration = selected.reduce((acc, t) => acc + Number(t.duration || 0), 0);

  document.getElementById('summary-count').textContent = String(selected.length);
  document.getElementById('summary-duration').textContent = formatDuration(totalDuration);
  document.getElementById('summary-price').textContent = formatCurrency(totalPrice);

  const listEl = document.getElementById('summary-selected-list');
  if (selected.length === 0) {
    listEl.innerHTML = '<li class="summary-empty">Nenhum serviço selecionado.</li>';
  } else {
    listEl.innerHTML = selected
      .map(
        (t) => `
          <li>
            <span>${escapeHtml(t.beautyTreatment)}</span>
            <strong>${formatCurrency(t.price)}</strong>
          </li>
        `
      )
      .join('');
  }
}

async function checkSameWeekSuggestion() {
  const dateInput = document.getElementById('booking-datetime');
  const isoDate = localDateTimeToIsoUtc(dateInput.value);
  if (!isoDate) {
    hideSameWeekBanner();
    return;
  }

  try {
    const query = new URLSearchParams({ serviceDate: isoDate });
    const suggestion = await apiRequest(`/api/appointments/same-week-suggestion?${query.toString()}`, {
      suppressToast: true
    });

    if (suggestion?.hasAppointmentInWeek && suggestion.firstAppointmentId && suggestion.suggestedServiceDate) {
      currentSuggestedAppointmentId = suggestion.firstAppointmentId;
      currentSuggestedDateIso = suggestion.suggestedServiceDate;
      document.getElementById('same-week-message').textContent =
        suggestion.message ||
        `Você já possui um agendamento nesta semana em ${formatDateTime(suggestion.suggestedServiceDate)}.`;
      document.getElementById('same-week-banner').classList.remove('hidden');
    } else {
      hideSameWeekBanner();
    }
  } catch {
    hideSameWeekBanner();
  }
}

function hideSameWeekBanner() {
  currentSuggestedAppointmentId = null;
  currentSuggestedDateIso = null;
  document.getElementById('same-week-banner').classList.add('hidden');
}

export async function loadClientHistory() {
  const listEl = document.getElementById('client-history-list');
  const startVal = document.getElementById('client-filter-start').value;
  const endVal = document.getElementById('client-filter-end').value;

  if (!startVal || !endVal) {
    showToast('Selecione a data inicial e a data final.', 'warning');
    return;
  }

  const startIso = new Date(`${startVal}T00:00:00`).toISOString();
  const endIso = new Date(`${endVal}T23:59:59`).toISOString();

  listEl.innerHTML = '<div class="empty-state">Carregando seu histórico de agendamentos...</div>';

  try {
    const query = new URLSearchParams({ startDate: startIso, endDate: endIso });
    const appointments = (await apiRequest(`/api/appointments/mine?${query.toString()}`)) || [];
    renderClientHistory(appointments);
  } catch {
    listEl.innerHTML = '<div class="empty-state">Não foi possível carregar seu histórico.</div>';
  }
}

function renderClientHistory(appointments) {
  const listEl = document.getElementById('client-history-list');
  if (!appointments.length) {
    listEl.innerHTML = '<div class="empty-state">Nenhum agendamento encontrado no período selecionado.</div>';
    return;
  }

  listEl.innerHTML = appointments
    .map((appt) => {
      const statusMeta = getAppointmentStatusMeta(appt.status);
      const statusCode = normalizeAppointmentStatus(appt.status);
      const isActive = statusCode === 0 || statusCode === 1;
      const canEdit = Boolean(appt.canClientEdit);

      const itemsHtml = (appt.items || [])
        .map((item) => {
          const itemMeta = getItemStatusMeta(item.status);
          return `
            <div class="appointment-item-row">
              <div>
                <div class="item-title">${escapeHtml(item.treatmentName)}</div>
                <div class="item-sub">${formatCurrency(item.priceSnapshot)} &bull; ${formatDuration(item.durationSnapshot)}</div>
              </div>
              <span class="badge ${itemMeta.badgeClass}">${itemMeta.label}</span>
            </div>
          `;
        })
        .join('');

      return `
        <article class="appointment-card" data-appointment-id="${escapeHtml(appt.id)}">
          <div class="appointment-header">
            <div>
              <div class="appointment-date">${formatDateTime(appt.serviceDate)}</div>
              <div class="appointment-meta">
                Criado em ${formatDateTime(appt.createdAt)} &bull; ${(appt.items || []).length} serviço(s)
              </div>
            </div>
            <div class="appointment-totals">
              <span class="badge ${statusMeta.badgeClass}">${statusMeta.label}</span>
              <span class="appointment-price">${formatCurrency(appt.totalPrice)}</span>
              <span class="treatment-duration">${formatDuration(appt.totalDuration)}</span>
            </div>
          </div>

          ${
            isActive && !canEdit
              ? `<div class="cutoff-warning">
                  Alterações e cancelamentos online são permitidos apenas com até 2 dias de antecedência.
                  Para modificar este agendamento, entre em contato pelo telefone <strong>(14) 12345-6789</strong>.
                </div>`
              : ''
          }

          <button type="button" class="details-toggle" data-toggle-details="${escapeHtml(appt.id)}">
            Ver detalhes dos serviços (${(appt.items || []).length})
          </button>

          <div class="appointment-items-box hidden" id="client-details-${escapeHtml(appt.id)}">
            ${itemsHtml}
          </div>

          ${
            isActive
              ? `<div class="appointment-actions">
                  <button type="button" class="btn btn-outline btn-sm" data-edit-client="${escapeHtml(appt.id)}" ${!canEdit ? 'disabled title="Prazo menor que 2 dias — entre em contato por telefone"' : ''}>
                    Alterar
                  </button>
                  <button type="button" class="btn btn-danger-outline btn-sm" data-cancel-client="${escapeHtml(appt.id)}" ${!canEdit ? 'disabled title="Prazo menor que 2 dias — entre em contato por telefone"' : ''}>
                    Cancelar
                  </button>
                </div>`
              : ''
          }
        </article>
      `;
    })
    .join('');

  listEl.querySelectorAll('[data-toggle-details]').forEach((btn) => {
    btn.addEventListener('click', () => {
      const box = document.getElementById(`client-details-${btn.dataset.toggleDetails}`);
      if (!box) return;
      const hidden = box.classList.toggle('hidden');
      btn.textContent = hidden
        ? btn.textContent.replace('Ocultar', 'Ver')
        : btn.textContent.replace('Ver', 'Ocultar');
    });
  });

  listEl.querySelectorAll('[data-edit-client]').forEach((btn) => {
    btn.addEventListener('click', () => {
      const appt = appointments.find((a) => a.id === btn.dataset.editClient);
      if (!appt) return;
      openEditAppointmentModal(appt, {
        isAdmin: false,
        onSaved: () => loadClientHistory()
      });
    });
  });

  listEl.querySelectorAll('[data-cancel-client]').forEach((btn) => {
    btn.addEventListener('click', async () => {
      if (!window.confirm('Deseja realmente cancelar este agendamento?')) return;
      btn.disabled = true;
      try {
        await apiRequest(`/api/appointments/${btn.dataset.cancelClient}`, { method: 'DELETE' });
        showToast('Agendamento cancelado com sucesso.', 'success');
        await loadClientHistory();
      } catch {
        btn.disabled = false;
      }
    });
  });
}

/* =========================================================
   Modal Compartilhado de Edição de Agendamento (Cliente e Admin)
========================================================= */
function setupEditAppointmentModal() {
  const modal = document.getElementById('edit-appointment-modal');
  const form = document.getElementById('edit-appointment-form');
  const closeModal = () => modal.classList.add('hidden');

  document.getElementById('btn-close-edit-modal').addEventListener('click', closeModal);
  document.getElementById('btn-cancel-edit-modal').addEventListener('click', closeModal);
  modal.addEventListener('click', (e) => {
    if (e.target === modal) closeModal();
  });

  form.addEventListener('submit', async (event) => {
    event.preventDefault();
    const id = document.getElementById('edit-appointment-id').value;
    const serviceDate = localDateTimeToIsoUtc(document.getElementById('edit-appointment-datetime').value);
    const checkedIds = Array.from(
      document.querySelectorAll('#edit-treatments-checklist input[type="checkbox"]:checked')
    ).map((el) => el.value);

    if (!serviceDate) {
      showToast('Informe uma data e horário válidos.', 'warning');
      return;
    }
    if (checkedIds.length === 0) {
      showToast('Selecione ao menos um serviço.', 'warning');
      return;
    }

    const submitBtn = form.querySelector('button[type="submit"]');
    submitBtn.disabled = true;
    try {
      await apiRequest(`/api/appointments/${id}`, {
        method: 'PUT',
        body: {
          serviceDate,
          treatmentIds: checkedIds
        }
      });
      closeModal();
      showToast('Agendamento alterado com sucesso!', 'success');
      if (typeof editModalOnSaved === 'function') {
        await editModalOnSaved();
      }
    } catch {
      // Erro já exibido via toast pelo apiRequest
    } finally {
      submitBtn.disabled = false;
    }
  });
}

export async function openEditAppointmentModal(appointment, { isAdmin = false, onSaved = null } = {}) {
  editModalOnSaved = onSaved;

  let treatments;
  try {
    treatments = (await apiRequest('/api/treatments')) || [];
  } catch {
    return;
  }
  const existingIds = new Set((appointment.items || []).map((i) => i.treatmentId));

  document.getElementById('edit-appointment-id').value = appointment.id;
  document.getElementById('edit-appointment-mode').value = isAdmin ? 'admin' : 'client';
  document.getElementById('edit-modal-title').textContent = isAdmin
    ? `Alterar Agendamento — ${appointment.clientName}`
    : 'Alterar Meu Agendamento';
  document.getElementById('edit-modal-subtitle').textContent = isAdmin
    ? `Telefone da cliente: ${appointment.clientPhone} (alteração administrativa sem restrição de 2 dias)`
    : 'Escolha a nova data/horário e os serviços desejados.';

  document.getElementById('edit-appointment-datetime').value = toLocalDateTimeInputValue(appointment.serviceDate);

  const checklist = document.getElementById('edit-treatments-checklist');
  checklist.innerHTML = treatments
    .map(
      (t) => `
      <label class="checklist-item">
        <input type="checkbox" value="${escapeHtml(t.id)}" data-price="${t.price}" data-duration="${t.duration}" ${existingIds.has(t.id) ? 'checked' : ''} />
        <div>
          <div class="item-title">${escapeHtml(t.beautyTreatment)}</div>
          <div class="item-sub">${formatCurrency(t.price)} &bull; ${formatDuration(t.duration)}</div>
        </div>
      </label>
    `
    )
    .join('');

  const recalc = () => {
    const selected = Array.from(checklist.querySelectorAll('input[type="checkbox"]:checked'));
    const totalPrice = selected.reduce((sum, el) => sum + Number(el.dataset.price || 0), 0);
    const totalDuration = selected.reduce((sum, el) => sum + Number(el.dataset.duration || 0), 0);
    document.getElementById('edit-summary-price').textContent = formatCurrency(totalPrice);
    document.getElementById('edit-summary-duration').textContent = formatDuration(totalDuration);
  };

  checklist.querySelectorAll('input[type="checkbox"]').forEach((cb) => {
    cb.addEventListener('change', recalc);
  });
  recalc();

  document.getElementById('edit-appointment-modal').classList.remove('hidden');
}

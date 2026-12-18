import {
  apiRequest,
  escapeHtml,
  formatCurrency,
  formatDateTime,
  formatDuration,
  getAppointmentStatusMeta,
  getItemStatusMeta,
  normalizeAppointmentStatus,
  normalizeItemStatus,
  showToast
} from './api.js';
import { openEditAppointmentModal } from './client.js';

export function initAdminArea() {
  setupAgendaFilters();
  setupTreatmentModal();
  setupBusinessHoursForm();
}

function setupAgendaFilters() {
  document.getElementById('btn-admin-filter').addEventListener('click', () => {
    loadAdminAppointments();
  });

  document.getElementById('btn-admin-clear-filter').addEventListener('click', () => {
    document.getElementById('admin-filter-start').value = '';
    document.getElementById('admin-filter-end').value = '';
    document.getElementById('admin-filter-status').value = '';
    loadAdminAppointments();
  });
}

export async function loadAdminAppointments() {
  const listEl = document.getElementById('admin-appointments-list');
  listEl.innerHTML = '<div class="empty-state">Carregando agenda operacional...</div>';

  const startVal = document.getElementById('admin-filter-start').value;
  const endVal = document.getElementById('admin-filter-end').value;
  const statusVal = document.getElementById('admin-filter-status').value;

  const query = new URLSearchParams();
  if (startVal) query.set('startDate', new Date(`${startVal}T00:00:00`).toISOString());
  if (endVal) query.set('endDate', new Date(`${endVal}T23:59:59`).toISOString());
  if (statusVal !== '') query.set('status', statusVal);

  const qs = query.toString();
  const url = qs ? `/api/appointments/all?${qs}` : '/api/appointments/all';

  try {
    const appointments = (await apiRequest(url)) || [];
    renderAdminAppointments(appointments);
  } catch {
    listEl.innerHTML = '<div class="empty-state">Não foi possível carregar os agendamentos.</div>';
  }
}

function renderAdminAppointments(appointments) {
  const listEl = document.getElementById('admin-appointments-list');
  if (!appointments.length) {
    listEl.innerHTML = '<div class="empty-state">Nenhum agendamento encontrado com os filtros atuais.</div>';
    return;
  }

  listEl.innerHTML = appointments
    .map((appt) => {
      const statusMeta = getAppointmentStatusMeta(appt.status);
      const statusCode = normalizeAppointmentStatus(appt.status);
      const isPending = statusCode === 0;
      const isActive = statusCode === 0 || statusCode === 1;

      const itemsHtml = (appt.items || [])
        .map((item) => {
          const itemCode = normalizeItemStatus(item.status);
          const itemMeta = getItemStatusMeta(item.status);
          return `
            <div class="appointment-item-row">
              <div>
                <div class="item-title">${escapeHtml(item.treatmentName)}</div>
                <div class="item-sub">${formatCurrency(item.priceSnapshot)} &bull; ${formatDuration(item.durationSnapshot)}</div>
              </div>
              <div style="display:flex;align-items:center;gap:10px;flex-wrap:wrap;">
                <span class="badge ${itemMeta.badgeClass}">${itemMeta.label}</span>
                ${
                  isActive
                    ? `<select class="item-status-select" data-item-status="${escapeHtml(item.id)}" aria-label="Status de ${escapeHtml(item.treatmentName)}">
                        <option value="0" ${itemCode === 0 ? 'selected' : ''}>Agendado</option>
                        <option value="1" ${itemCode === 1 ? 'selected' : ''}>Em andamento</option>
                        <option value="2" ${itemCode === 2 ? 'selected' : ''}>Concluído</option>
                        <option value="3" ${itemCode === 3 ? 'selected' : ''}>Cancelado</option>
                      </select>`
                    : ''
                }
              </div>
            </div>
          `;
        })
        .join('');

      return `
        <article class="appointment-card">
          <div class="appointment-header">
            <div>
              <div class="appointment-date">${formatDateTime(appt.serviceDate)} &mdash; ${escapeHtml(appt.clientName)}</div>
              <div class="appointment-meta">
                Telefone: <strong>${escapeHtml(appt.clientPhone)}</strong> &bull; Solicitado em ${formatDateTime(appt.createdAt)}
              </div>
            </div>
            <div class="appointment-totals">
              <span class="badge ${statusMeta.badgeClass}">${statusMeta.label}</span>
              <span class="appointment-price">${formatCurrency(appt.totalPrice)}</span>
              <span class="treatment-duration">${formatDuration(appt.totalDuration)}</span>
            </div>
          </div>

          <div class="appointment-items-box">
            ${itemsHtml}
          </div>

          ${
            isActive
              ? `<div class="appointment-actions">
                  ${
                    isPending
                      ? `<button type="button" class="btn btn-success btn-sm" data-confirm-appt="${escapeHtml(appt.id)}">
                          Confirmar agendamento
                        </button>`
                      : ''
                  }
                  <button type="button" class="btn btn-outline btn-sm" data-edit-admin="${escapeHtml(appt.id)}">
                    Alterar (via telefone)
                  </button>
                  <button type="button" class="btn btn-danger-outline btn-sm" data-cancel-admin="${escapeHtml(appt.id)}">
                    Cancelar
                  </button>
                </div>`
              : ''
          }
        </article>
      `;
    })
    .join('');

  listEl.querySelectorAll('[data-confirm-appt]').forEach((btn) => {
    btn.addEventListener('click', async () => {
      btn.disabled = true;
      try {
        await apiRequest(`/api/appointments/${btn.dataset.confirmAppt}/confirm`, { method: 'POST' });
        showToast('Agendamento confirmado com sucesso!', 'success');
        await loadAdminAppointments();
      } catch {
        btn.disabled = false;
      }
    });
  });

  listEl.querySelectorAll('[data-edit-admin]').forEach((btn) => {
    btn.addEventListener('click', () => {
      const appt = appointments.find((a) => a.id === btn.dataset.editAdmin);
      if (!appt) return;
      openEditAppointmentModal(appt, {
        isAdmin: true,
        onSaved: () => loadAdminAppointments()
      });
    });
  });

  listEl.querySelectorAll('[data-cancel-admin]').forEach((btn) => {
    btn.addEventListener('click', async () => {
      if (!window.confirm('Deseja realmente cancelar este agendamento?')) return;
      btn.disabled = true;
      try {
        await apiRequest(`/api/appointments/${btn.dataset.cancelAdmin}`, { method: 'DELETE' });
        showToast('Agendamento cancelado.', 'success');
        await loadAdminAppointments();
      } catch {
        btn.disabled = false;
      }
    });
  });

  listEl.querySelectorAll('[data-item-status]').forEach((select) => {
    select.addEventListener('change', async () => {
      const itemId = select.dataset.itemStatus;
      const newStatus = Number(select.value);
      select.disabled = true;
      try {
        await apiRequest(`/api/appointments/items/${itemId}/status`, {
          method: 'PATCH',
          body: { status: newStatus }
        });
        showToast('Status do serviço atualizado.', 'success');
        await loadAdminAppointments();
      } catch {
        await loadAdminAppointments();
      }
    });
  });
}

/* =========================================================
   Catálogo de Serviços (Admin CRUD)
========================================================= */
function setupTreatmentModal() {
  const modal = document.getElementById('treatment-modal');
  const form = document.getElementById('treatment-form');
  const closeModal = () => modal.classList.add('hidden');

  document.getElementById('btn-new-treatment').addEventListener('click', () => openTreatmentModal(null));
  document.getElementById('btn-close-treatment-modal').addEventListener('click', closeModal);
  document.getElementById('btn-cancel-treatment-modal').addEventListener('click', closeModal);
  modal.addEventListener('click', (e) => {
    if (e.target === modal) closeModal();
  });

  form.addEventListener('submit', async (event) => {
    event.preventDefault();
    const id = document.getElementById('treatment-id').value;
    const beautyTreatment = document.getElementById('treatment-name').value.trim();
    const description = document.getElementById('treatment-description').value.trim() || null;
    const price = Number(document.getElementById('treatment-price').value);
    const duration = Number(document.getElementById('treatment-duration').value);
    const isActive = document.getElementById('treatment-active').checked;

    const submitBtn = form.querySelector('button[type="submit"]');
    submitBtn.disabled = true;
    try {
      if (id) {
        await apiRequest(`/api/treatments/${id}`, {
          method: 'PUT',
          body: { beautyTreatment, description, price, duration, isActive }
        });
        showToast('Serviço atualizado com sucesso!', 'success');
      } else {
        await apiRequest('/api/treatments', {
          method: 'POST',
          body: { beautyTreatment, description, price, duration }
        });
        showToast('Novo serviço cadastrado com sucesso!', 'success');
      }
      closeModal();
      await loadAdminCatalog();
    } catch {
      // Erro já exibido via toast pelo apiRequest
    } finally {
      submitBtn.disabled = false;
    }
  });
}

function openTreatmentModal(treatment) {
  const isEdit = Boolean(treatment);
  document.getElementById('treatment-modal-title').textContent = isEdit ? 'Editar Serviço' : 'Novo Serviço';
  document.getElementById('treatment-id').value = treatment?.id || '';
  document.getElementById('treatment-name').value = treatment?.beautyTreatment || '';
  document.getElementById('treatment-description').value = treatment?.description || '';
  document.getElementById('treatment-price').value = treatment ? treatment.price : '';
  document.getElementById('treatment-duration').value = treatment ? treatment.duration : '';
  document.getElementById('treatment-active').checked = treatment ? Boolean(treatment.isActive) : true;
  document.getElementById('treatment-active-group').classList.toggle('hidden', !isEdit);

  document.getElementById('treatment-modal').classList.remove('hidden');
}

export async function loadAdminCatalog() {
  const listEl = document.getElementById('admin-treatments-list');
  listEl.innerHTML = '<div class="empty-state">Carregando catálogo de serviços...</div>';

  try {
    const treatments = (await apiRequest('/api/treatments/all')) || [];
    if (!treatments.length) {
      listEl.innerHTML = '<div class="empty-state">Nenhum serviço cadastrado.</div>';
      return;
    }

    listEl.innerHTML = treatments
      .map(
        (t) => `
        <article class="treatment-card ${t.isActive ? '' : 'inactive'}">
          <div>
            <div class="treatment-top">
              <h4 class="treatment-name">${escapeHtml(t.beautyTreatment)}</h4>
              <span class="badge ${t.isActive ? 'badge-active' : 'badge-inactive'}">
                ${t.isActive ? 'Ativo' : 'Inativo'}
              </span>
            </div>
            <p class="treatment-desc">${escapeHtml(t.description || 'Sem descrição cadastrada.')}</p>
          </div>
          <div>
            <div class="treatment-meta">
              <span class="treatment-price">${formatCurrency(t.price)}</span>
              <span class="treatment-duration">${formatDuration(t.duration)}</span>
            </div>
            <div class="treatment-admin-actions">
              <button type="button" class="btn btn-outline btn-sm" data-edit-treatment="${escapeHtml(t.id)}">
                Editar
              </button>
              <button type="button" class="btn ${t.isActive ? 'btn-danger-outline' : 'btn-secondary'} btn-sm" data-toggle-treatment="${escapeHtml(t.id)}">
                ${t.isActive ? 'Inativar' : 'Ativar'}
              </button>
            </div>
          </div>
        </article>
      `
      )
      .join('');

    listEl.querySelectorAll('[data-edit-treatment]').forEach((btn) => {
      btn.addEventListener('click', () => {
        const treatment = treatments.find((t) => t.id === btn.dataset.editTreatment);
        if (treatment) openTreatmentModal(treatment);
      });
    });

    listEl.querySelectorAll('[data-toggle-treatment]').forEach((btn) => {
      btn.addEventListener('click', async () => {
        const treatment = treatments.find((t) => t.id === btn.dataset.toggleTreatment);
        if (!treatment) return;
        btn.disabled = true;
        try {
          await apiRequest(`/api/treatments/${treatment.id}`, {
            method: 'PUT',
            body: {
              beautyTreatment: treatment.beautyTreatment,
              description: treatment.description,
              price: treatment.price,
              duration: treatment.duration,
              isActive: !treatment.isActive
            }
          });
          showToast(
            treatment.isActive ? 'Serviço inativado.' : 'Serviço reativado com sucesso!',
            'success'
          );
          await loadAdminCatalog();
        } catch {
          btn.disabled = false;
        }
      });
    });
  } catch {
    listEl.innerHTML = '<div class="empty-state">Não foi possível carregar o catálogo.</div>';
  }
}

/* =========================================================
   Horários de Funcionamento (Admin)
========================================================= */
const WEEK_DAYS_ORDERED = [
  { value: 1, label: 'Segunda-feira' },
  { value: 2, label: 'Terça-feira' },
  { value: 3, label: 'Quarta-feira' },
  { value: 4, label: 'Quinta-feira' },
  { value: 5, label: 'Sexta-feira' },
  { value: 6, label: 'Sábado' },
  { value: 0, label: 'Domingo' }
];

function formatTimeShort(timeValue) {
  return String(timeValue || '').slice(0, 5);
}

function setupBusinessHoursForm() {
  const form = document.getElementById('business-hour-form');
  if (!form) return;

  form.addEventListener('submit', async (event) => {
    event.preventDefault();
    const dayOfWeek = Number(document.getElementById('bh-day').value);
    const startTime = document.getElementById('bh-start').value;
    const endTime = document.getElementById('bh-end').value;

    if (!startTime || !endTime) {
      showToast('Informe o horário de início e término.', 'warning');
      return;
    }

    if (startTime >= endTime) {
      showToast('O horário de início deve ser anterior ao horário de término.', 'warning');
      return;
    }

    const submitBtn = form.querySelector('button[type="submit"]');
    submitBtn.disabled = true;
    try {
      await apiRequest('/api/business-hours', {
        method: 'POST',
        body: {
          dayOfWeek,
          startTime: `${startTime}:00`,
          endTime: `${endTime}:00`
        }
      });
      showToast('Turno adicionado com sucesso!', 'success');
      await loadAdminBusinessHours();
    } catch {
      // Erro já exibido via toast pelo apiRequest
    } finally {
      submitBtn.disabled = false;
    }
  });
}

export async function loadAdminBusinessHours() {
  const grid = document.getElementById('admin-business-hours-grid');
  if (!grid) return;

  grid.innerHTML = '<div class="empty-state">Carregando horários de funcionamento...</div>';

  try {
    const slots = (await apiRequest('/api/business-hours')) || [];
    const byDay = new Map();
    for (const slot of slots) {
      const key = Number(slot.dayOfWeek);
      if (!byDay.has(key)) byDay.set(key, []);
      byDay.get(key).push(slot);
    }

    grid.innerHTML = WEEK_DAYS_ORDERED.map((day) => {
      const daySlots = byDay.get(day.value) || [];
      const isOpen = daySlots.length > 0;

      return `
        <article class="day-hours-card">
          <div class="day-hours-header">
            <h3 class="day-hours-title">${day.label}</h3>
            <span class="badge ${isOpen ? 'badge-active' : 'badge-inactive'}">
              ${isOpen ? `${daySlots.length} turno(s)` : 'Fechado'}
            </span>
          </div>
          <div class="slot-list">
            ${
              isOpen
                ? daySlots
                    .map(
                      (slot) => `
                      <div class="slot-row">
                        <span>${formatTimeShort(slot.startTime)} &ndash; ${formatTimeShort(slot.endTime)}</span>
                        <button type="button" class="btn btn-danger-outline btn-sm" data-delete-bh="${escapeHtml(slot.id)}">
                          Remover
                        </button>
                      </div>
                    `
                    )
                    .join('')
                : '<p class="section-subtitle">Sem atendimento neste dia.</p>'
            }
          </div>
        </article>
      `;
    }).join('');

    grid.querySelectorAll('[data-delete-bh]').forEach((btn) => {
      btn.addEventListener('click', async () => {
        btn.disabled = true;
        try {
          await apiRequest(`/api/business-hours/${btn.dataset.deleteBh}`, { method: 'DELETE' });
          showToast('Turno removido.', 'success');
          await loadAdminBusinessHours();
        } catch {
          btn.disabled = false;
        }
      });
    });
  } catch {
    grid.innerHTML = '<div class="empty-state">Não foi possível carregar os horários.</div>';
  }
}

import {
  apiRequest,
  escapeHtml,
  formatCurrency,
  formatDateOnly
} from './api.js';

let currentReferenceDate = new Date();

export function initDashboard() {
  document.getElementById('btn-week-prev').addEventListener('click', () => {
    currentReferenceDate = new Date(currentReferenceDate.getTime() - 7 * 24 * 60 * 60 * 1000);
    loadWeeklyDashboard();
  });

  document.getElementById('btn-week-current').addEventListener('click', () => {
    currentReferenceDate = new Date();
    loadWeeklyDashboard();
  });

  document.getElementById('btn-week-next').addEventListener('click', () => {
    currentReferenceDate = new Date(currentReferenceDate.getTime() + 7 * 24 * 60 * 60 * 1000);
    loadWeeklyDashboard();
  });
}

export async function loadWeeklyDashboard() {
  const rangeEl = document.getElementById('dashboard-week-range');
  const kpisEl = document.getElementById('dashboard-kpis');
  const topBodyEl = document.getElementById('dashboard-top-treatments');

  rangeEl.textContent = 'Carregando indicadores da semana...';
  kpisEl.innerHTML = '';
  topBodyEl.innerHTML = '<tr><td colspan="3" class="text-right">Carregando...</td></tr>';

  try {
    const query = new URLSearchParams({ referenceDate: currentReferenceDate.toISOString() });
    const data = await apiRequest(`/api/dashboard/weekly?${query.toString()}`);

    rangeEl.textContent = `Semana de ${formatDateOnly(data.weekStart)} até ${formatDateOnly(data.weekEnd)}`;

    kpisEl.innerHTML = `
      <div class="kpi-card highlight">
        <div class="kpi-label">Total de Agendamentos</div>
        <div class="kpi-value">${data.totalAppointments}</div>
        <div class="kpi-sub">
          <span class="badge badge-pending">${data.pendingAppointments} pend.</span>
          <span class="badge badge-confirmed">${data.confirmedAppointments} conf.</span>
        </div>
      </div>

      <div class="kpi-card">
        <div class="kpi-label">Concluídos vs. Cancelados</div>
        <div class="kpi-value">${data.completedAppointments} <span style="font-size:1rem;color:var(--text-muted);">/ ${data.cancelledAppointments}</span></div>
        <div class="kpi-sub">
          <span class="badge badge-completed">Concluídos</span>
          <span class="badge badge-cancelled">Cancelados</span>
        </div>
      </div>

      <div class="kpi-card gold">
        <div class="kpi-label">Taxa de Conclusão</div>
        <div class="kpi-value">${Number(data.completionRate || 0).toFixed(2).replace('.', ',')}%</div>
        <div class="kpi-sub">Sobre agendamentos não cancelados</div>
      </div>

      <div class="kpi-card highlight">
        <div class="kpi-label">Faturamento Realizado</div>
        <div class="kpi-value">${formatCurrency(data.realizedRevenue)}</div>
        <div class="kpi-sub">Serviços concluídos na semana</div>
      </div>

      <div class="kpi-card">
        <div class="kpi-label">Faturamento Previsto</div>
        <div class="kpi-value">${formatCurrency(data.expectedRevenue)}</div>
        <div class="kpi-sub">Serviços agendados ou em andamento</div>
      </div>
    `;

    const top = data.topTreatments || [];
    if (top.length === 0) {
      topBodyEl.innerHTML =
        '<tr><td colspan="3" style="text-align:center;color:var(--text-muted);padding:20px;">Nenhum serviço registrado nesta semana.</td></tr>';
      return;
    }

    topBodyEl.innerHTML = top
      .map(
        (item) => `
        <tr>
          <td><strong>${escapeHtml(item.treatmentName)}</strong></td>
          <td class="text-right">${item.requestedCount}</td>
          <td class="text-right">${formatCurrency(item.revenue)}</td>
        </tr>
      `
      )
      .join('');
  } catch {
    rangeEl.textContent = 'Não foi possível carregar o desempenho semanal.';
    topBodyEl.innerHTML =
      '<tr><td colspan="3" style="text-align:center;color:var(--text-muted);padding:20px;">Erro ao carregar dados.</td></tr>';
  }
}

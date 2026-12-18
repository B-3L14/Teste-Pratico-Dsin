const SESSION_KEY = 'leila_salon_session';

let unauthorizedHandler = null;

export function setUnauthorizedHandler(handler) {
  unauthorizedHandler = handler;
}

export function getStoredSession() {
  try {
    const raw = localStorage.getItem(SESSION_KEY);
    if (!raw) return null;
    const parsed = JSON.parse(raw);
    if (!parsed?.token || !parsed?.user) return null;
    if (parsed.expiresAt && new Date(parsed.expiresAt) <= new Date()) {
      localStorage.removeItem(SESSION_KEY);
      return null;
    }
    return parsed;
  } catch {
    localStorage.removeItem(SESSION_KEY);
    return null;
  }
}

export function saveStoredSession(authResponse) {
  localStorage.setItem(SESSION_KEY, JSON.stringify(authResponse));
}

export function clearStoredSession() {
  localStorage.removeItem(SESSION_KEY);
}

export function isAdminRole(role) {
  return role === 0 || role === '0' || String(role).toLowerCase() === 'admin';
}

export async function apiRequest(path, options = {}) {
  const {
    method = 'GET',
    body = undefined,
    auth = true,
    suppressToast = false
  } = options;

  const headers = {
    Accept: 'application/json'
  };

  if (body !== undefined) {
    headers['Content-Type'] = 'application/json';
  }

  if (auth) {
    const session = getStoredSession();
    if (session?.token) {
      headers.Authorization = `Bearer ${session.token}`;
    }
  }

  let response;
  try {
    response = await fetch(path, {
      method,
      headers,
      body: body !== undefined ? JSON.stringify(body) : undefined
    });
  } catch {
    const message = 'Não foi possível conectar ao servidor. Verifique se a API está em execução.';
    if (!suppressToast) showToast(message, 'error');
    throw new Error(message);
  }

  if (response.status === 204) {
    return null;
  }

  const contentType = response.headers.get('content-type') || '';
  const isJson = contentType.includes('application/json') || contentType.includes('application/problem+json');
  const payload = isJson ? await response.json().catch(() => null) : await response.text().catch(() => '');

  if (!response.ok) {
    const message = extractProblemMessage(payload, response.status);

    if (response.status === 401 && auth) {
      clearStoredSession();
      if (!suppressToast) {
        showToast(message || 'Sua sessão expirou. Faça login novamente.', 'warning');
      }
      if (typeof unauthorizedHandler === 'function') {
        unauthorizedHandler();
      }
    } else if (!suppressToast) {
      showToast(message, 'error');
    }

    const error = new Error(message);
    error.status = response.status;
    error.payload = payload;
    throw error;
  }

  return payload;
}

function extractProblemMessage(payload, status) {
  if (payload && typeof payload === 'object') {
    if (payload.detail) return payload.detail;
    if (payload.errors && typeof payload.errors === 'object') {
      const firstError = Object.values(payload.errors).flat().find(Boolean);
      if (firstError) return firstError;
    }
    if (payload.title) return payload.title;
  }
  if (typeof payload === 'string' && payload.trim()) {
    return payload.trim();
  }
  if (status === 401) return 'Sessão expirada ou credenciais inválidas.';
  if (status === 403) return 'Você não tem permissão para realizar esta ação.';
  if (status === 404) return 'Registro não encontrado.';
  return 'Ocorreu um erro ao processar a solicitação.';
}

export function showToast(message, type = 'info') {
  const container = document.getElementById('toast-container');
  if (!container) return;

  const toast = document.createElement('div');
  toast.className = `toast toast-${type}`;
  toast.innerHTML = `
    <span>${escapeHtml(message)}</span>
    <button type="button" class="icon-btn" aria-label="Fechar aviso" style="font-size:1.1rem;padding:0 4px;">&times;</button>
  `;

  const close = () => toast.remove();
  toast.querySelector('button')?.addEventListener('click', close);
  container.appendChild(toast);

  window.setTimeout(close, 5000);
}

export function escapeHtml(value) {
  return String(value ?? '')
    .replaceAll('&', '&amp;')
    .replaceAll('<', '&lt;')
    .replaceAll('>', '&gt;')
    .replaceAll('"', '&quot;')
    .replaceAll("'", '&#39;');
}

export function formatCurrency(value) {
  return new Intl.NumberFormat('pt-BR', {
    style: 'currency',
    currency: 'BRL'
  }).format(Number(value || 0));
}

export function formatDuration(minutes) {
  const total = Number(minutes || 0);
  if (total < 60) return `${total} min`;
  const h = Math.floor(total / 60);
  const m = total % 60;
  return m === 0 ? `${h}h` : `${h}h ${m}min`;
}

export function formatDateTime(isoString) {
  if (!isoString) return '-';
  const date = new Date(isoString);
  return new Intl.DateTimeFormat('pt-BR', {
    dateStyle: 'short',
    timeStyle: 'short'
  }).format(date);
}

export function formatDateOnly(isoString) {
  if (!isoString) return '-';
  const date = new Date(isoString);
  return new Intl.DateTimeFormat('pt-BR', {
    dateStyle: 'short',
    timeZone: 'UTC'
  }).format(date);
}

export function toLocalDateTimeInputValue(isoOrDate) {
  const date = isoOrDate instanceof Date ? isoOrDate : new Date(isoOrDate);
  if (Number.isNaN(date.getTime())) return '';
  const pad = (n) => String(n).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

export function toLocalDateInputValue(date) {
  const pad = (n) => String(n).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

export function localDateTimeToIsoUtc(localValue) {
  if (!localValue) return null;
  const date = new Date(localValue);
  if (Number.isNaN(date.getTime())) return null;
  return date.toISOString();
}

export function normalizeAppointmentStatus(status) {
  if (typeof status === 'number') return status;
  const map = { pending: 0, confirmed: 1, completed: 2, cancelled: 3 };
  const key = String(status).toLowerCase();
  return key in map ? map[key] : Number(status);
}

export function normalizeItemStatus(status) {
  if (typeof status === 'number') return status;
  const map = { scheduled: 0, inprogress: 1, completed: 2, cancelled: 3 };
  const key = String(status).toLowerCase();
  return key in map ? map[key] : Number(status);
}

export function getAppointmentStatusMeta(status) {
  const code = normalizeAppointmentStatus(status);
  switch (code) {
    case 0: return { code: 0, label: 'Pendente', badgeClass: 'badge-pending' };
    case 1: return { code: 1, label: 'Confirmado', badgeClass: 'badge-confirmed' };
    case 2: return { code: 2, label: 'Concluído', badgeClass: 'badge-completed' };
    case 3: return { code: 3, label: 'Cancelado', badgeClass: 'badge-cancelled' };
    default: return { code, label: 'Desconhecido', badgeClass: 'badge-pending' };
  }
}

export function getItemStatusMeta(status) {
  const code = normalizeItemStatus(status);
  switch (code) {
    case 0: return { code: 0, label: 'Agendado', badgeClass: 'badge-scheduled' };
    case 1: return { code: 1, label: 'Em andamento', badgeClass: 'badge-inprogress' };
    case 2: return { code: 2, label: 'Concluído', badgeClass: 'badge-completed' };
    case 3: return { code: 3, label: 'Cancelado', badgeClass: 'badge-cancelled' };
    default: return { code, label: 'Desconhecido', badgeClass: 'badge-scheduled' };
  }
}

import { setUnauthorizedHandler, isAdminRole } from './api.js';
import { getSession, initAuth, loadGuestShowcase } from './auth.js';
import { initClientArea, loadClientBookingCatalog, loadClientHistory } from './client.js';
import { initAdminArea, loadAdminAppointments, loadAdminBusinessHours, loadAdminCatalog } from './admin.js';
import { initDashboard, loadWeeklyDashboard } from './dashboard.js';

const THEME_KEY = 'leila_salon_theme';

const guestView = document.getElementById('guest-view');
const clientView = document.getElementById('client-view');
const adminView = document.getElementById('admin-view');
const userBar = document.getElementById('user-bar');
const userNameEl = document.getElementById('user-name');
const userRoleBadgeEl = document.getElementById('user-role-badge');
const themeToggleBtn = document.getElementById('btn-theme-toggle');

function applyTheme(theme) {
  const isDark = theme === 'dark';
  if (isDark) {
    document.documentElement.setAttribute('data-theme', 'dark');
  } else {
    document.documentElement.removeAttribute('data-theme');
  }

  if (themeToggleBtn) {
    themeToggleBtn.textContent = isDark ? 'Claro' : 'Escuro';
    themeToggleBtn.setAttribute('aria-pressed', String(isDark));
    themeToggleBtn.title = isDark ? 'Alternar para modo claro' : 'Alternar para modo escuro';
  }
}

function initTheme() {
  let savedTheme = null;
  try {
    savedTheme = localStorage.getItem(THEME_KEY);
  } catch {
    savedTheme = null;
  }

  const prefersDark = window.matchMedia?.('(prefers-color-scheme: dark)').matches;
  const initialTheme = savedTheme === 'dark' || savedTheme === 'light'
    ? savedTheme
    : (prefersDark ? 'dark' : 'light');

  applyTheme(initialTheme);

  themeToggleBtn?.addEventListener('click', () => {
    const isCurrentlyDark = document.documentElement.getAttribute('data-theme') === 'dark';
    const nextTheme = isCurrentlyDark ? 'light' : 'dark';
    applyTheme(nextTheme);
    try {
      localStorage.setItem(THEME_KEY, nextTheme);
    } catch {
      // Ignora erro de armazenamento se localStorage estiver bloqueado
    }
  });
}

function showGuestView() {
  guestView.classList.remove('hidden');
  clientView.classList.add('hidden');
  adminView.classList.add('hidden');
  userBar.classList.add('hidden');
  loadGuestShowcase();
}

function showAuthenticatedView(session) {
  const admin = isAdminRole(session.user.role);

  guestView.classList.add('hidden');
  userBar.classList.remove('hidden');
  userNameEl.textContent = session.user.name;
  userRoleBadgeEl.textContent = admin ? 'Administradora (Leila)' : 'Cliente';

  if (admin) {
    clientView.classList.add('hidden');
    adminView.classList.remove('hidden');
    activateAdminTab('agenda');
  } else {
    adminView.classList.add('hidden');
    clientView.classList.remove('hidden');
    activateClientTab('book');
  }
}

function activateClientTab(tabName) {
  document.querySelectorAll('[data-client-tab]').forEach((btn) => {
    btn.classList.toggle('active', btn.dataset.clientTab === tabName);
  });

  document.getElementById('client-tab-book').classList.toggle('hidden', tabName !== 'book');
  document.getElementById('client-tab-history').classList.toggle('hidden', tabName !== 'history');

  if (tabName === 'book') {
    loadClientBookingCatalog();
  } else if (tabName === 'history') {
    loadClientHistory();
  }
}

function activateAdminTab(tabName) {
  document.querySelectorAll('[data-admin-tab]').forEach((btn) => {
    btn.classList.toggle('active', btn.dataset.adminTab === tabName);
  });

  document.getElementById('admin-tab-agenda').classList.toggle('hidden', tabName !== 'agenda');
  document.getElementById('admin-tab-dashboard').classList.toggle('hidden', tabName !== 'dashboard');
  document.getElementById('admin-tab-catalog').classList.toggle('hidden', tabName !== 'catalog');
  document.getElementById('admin-tab-hours').classList.toggle('hidden', tabName !== 'hours');

  if (tabName === 'agenda') {
    loadAdminAppointments();
  } else if (tabName === 'dashboard') {
    loadWeeklyDashboard();
  } else if (tabName === 'catalog') {
    loadAdminCatalog();
  } else if (tabName === 'hours') {
    loadAdminBusinessHours();
  }
}

function setupNavigationTabs() {
  document.querySelectorAll('[data-client-tab]').forEach((btn) => {
    btn.addEventListener('click', () => activateClientTab(btn.dataset.clientTab));
  });

  document.querySelectorAll('[data-admin-tab]').forEach((btn) => {
    btn.addEventListener('click', () => activateAdminTab(btn.dataset.adminTab));
  });
}

function bootstrap() {
  initTheme();

  setUnauthorizedHandler(() => {
    showGuestView();
  });

  setupNavigationTabs();
  initAuth({
    onAuthSuccess: (session) => showAuthenticatedView(session),
    onLogout: () => showGuestView()
  });

  initClientArea({
    onAppointmentCreated: () => activateClientTab('history')
  });
  initAdminArea();
  initDashboard();

  const existingSession = getSession();
  if (existingSession) {
    showAuthenticatedView(existingSession);
  } else {
    showGuestView();
  }
}

bootstrap();

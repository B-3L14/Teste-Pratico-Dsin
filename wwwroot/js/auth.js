import {
  apiRequest,
  clearStoredSession,
  escapeHtml,
  formatCurrency,
  formatDuration,
  getStoredSession,
  isAdminRole,
  saveStoredSession,
  showToast
} from './api.js';

export function getSession() {
  return getStoredSession();
}

export function isLoggedIn() {
  return Boolean(getStoredSession());
}

export function isCurrentUserAdmin() {
  const session = getStoredSession();
  return session ? isAdminRole(session.user.role) : false;
}

export function initAuth({ onAuthSuccess, onLogout }) {
  const tabLogin = document.getElementById('tab-login');
  const tabRegister = document.getElementById('tab-register');
  const loginForm = document.getElementById('login-form');
  const registerForm = document.getElementById('register-form');
  const logoutBtn = document.getElementById('btn-logout');

  const switchAuthTab = (mode) => {
    const isLogin = mode === 'login';
    tabLogin.classList.toggle('active', isLogin);
    tabLogin.setAttribute('aria-selected', String(isLogin));
    tabRegister.classList.toggle('active', !isLogin);
    tabRegister.setAttribute('aria-selected', String(!isLogin));
    loginForm.classList.toggle('hidden', !isLogin);
    registerForm.classList.toggle('hidden', isLogin);
  };

  tabLogin.addEventListener('click', () => switchAuthTab('login'));
  tabRegister.addEventListener('click', () => switchAuthTab('register'));

  loginForm.addEventListener('submit', async (event) => {
    event.preventDefault();
    const email = document.getElementById('login-email').value.trim();
    const password = document.getElementById('login-password').value;

    const submitBtn = loginForm.querySelector('button[type="submit"]');
    submitBtn.disabled = true;
    try {
      const authResponse = await apiRequest('/api/auth/login', {
        method: 'POST',
        auth: false,
        body: { email, password }
      });
      saveStoredSession(authResponse);
      loginForm.reset();
      showToast(`Bem-vinda(o), ${authResponse.user.name}!`, 'success');
      onAuthSuccess(authResponse);
    } catch {
      // Erro já exibido via toast pelo apiRequest
    } finally {
      submitBtn.disabled = false;
    }
  });

  registerForm.addEventListener('submit', async (event) => {
    event.preventDefault();
    const name = document.getElementById('register-name').value.trim();
    const email = document.getElementById('register-email').value.trim();
    const phone = document.getElementById('register-phone').value.trim();
    const password = document.getElementById('register-password').value;

    const submitBtn = registerForm.querySelector('button[type="submit"]');
    submitBtn.disabled = true;
    try {
      const authResponse = await apiRequest('/api/auth/register', {
        method: 'POST',
        auth: false,
        body: { name, email, phone, password }
      });
      saveStoredSession(authResponse);
      registerForm.reset();
      showToast('Cadastro realizado com sucesso!', 'success');
      onAuthSuccess(authResponse);
    } catch {
      // Erro já exibido via toast pelo apiRequest
    } finally {
      submitBtn.disabled = false;
    }
  });

  logoutBtn.addEventListener('click', () => {
    clearStoredSession();
    showToast('Você saiu da sua conta.', 'info');
    onLogout();
  });
}

export async function loadGuestShowcase() {
  const container = document.getElementById('guest-treatments-grid');
  if (!container) return;

  container.innerHTML = '<div class="empty-state">Carregando serviços do salão...</div>';
  try {
    const treatments = await apiRequest('/api/treatments', { auth: false, suppressToast: true });
    if (!treatments || treatments.length === 0) {
      container.innerHTML = '<div class="empty-state">Nenhum serviço disponível no momento.</div>';
      return;
    }

    container.innerHTML = treatments
      .map(
        (t) => `
        <article class="treatment-card">
          <div>
            <div class="treatment-top">
              <h4 class="treatment-name">${escapeHtml(t.beautyTreatment)}</h4>
            </div>
            <p class="treatment-desc">${escapeHtml(t.description || 'Procedimento exclusivo do Salão da Leila.')}</p>
          </div>
          <div class="treatment-meta">
            <span class="treatment-price">${formatCurrency(t.price)}</span>
            <span class="treatment-duration">${formatDuration(t.duration)}</span>
          </div>
        </article>
      `
      )
      .join('');
  } catch {
    container.innerHTML = '<div class="empty-state">Não foi possível carregar os serviços agora.</div>';
  }
}

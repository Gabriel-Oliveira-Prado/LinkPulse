const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || '';
const API_ROOT = `${API_BASE_URL}/api/v1`;
const DEFAULT_TIMEOUT_MS = 10000;
let csrfToken = null;

async function fetchWithTimeout(url, options = {}, timeoutMs = DEFAULT_TIMEOUT_MS) {
  const controller = new AbortController();
  const timeoutId = setTimeout(() => controller.abort(), timeoutMs);

  try {
    const response = await fetch(url, {
      credentials: 'include',
      ...options,
      signal: controller.signal
    });
    return response;
  } catch (error) {
    if (error.name === 'AbortError') {
      throw new Error('A requisição excedeu o tempo limite (timeout).', { cause: error });
    }
    throw new Error(error.message || 'Falha de conexão com o servidor.', { cause: error });
  } finally {
    clearTimeout(timeoutId);
  }
}

async function handleResponse(response, notifyUnauthorized = true) {
  if (!response.ok) {
    let errorMessage = `Erro HTTP ${response.status}`;
    try {
      const errorData = await response.json();
      if (errorData.detail) {
        errorMessage = errorData.detail;
      } else if (errorData.title) {
        errorMessage = errorData.title;
      } else if (errorData.errors) {
        const firstErrorKey = Object.keys(errorData.errors)[0];
        if (firstErrorKey && errorData.errors[firstErrorKey].length > 0) {
          errorMessage = errorData.errors[firstErrorKey][0];
        }
      }
    } catch {
      /* O corpo de uma resposta de erro pode não ser JSON. */
    }
    const error = new Error(errorMessage);
    error.status = response.status;
    if (response.status === 401 && notifyUnauthorized) {
      window.dispatchEvent(new CustomEvent('linkpulse:unauthorized'));
    }
    throw error;
  }

  if (response.status === 204 || response.headers.get('content-length') === '0') {
    return {};
  }

  return response.json();
}

async function refreshCsrfToken() {
  const response = await fetchWithTimeout(`${API_ROOT}/auth/csrf`);
  const data = await handleResponse(response);
  csrfToken = data.token;
  return csrfToken;
}

async function securityHeaders(headers = {}) {
  const token = csrfToken || await refreshCsrfToken();
  return { ...headers, 'X-CSRF-TOKEN': token };
}

export const api = {
  async initializeSecurity() {
    await refreshCsrfToken();
  },

  async getSession() {
    const response = await fetchWithTimeout(`${API_ROOT}/auth/session`);
    return handleResponse(response);
  },

  async ensureSession() {
    const response = await fetchWithTimeout(`${API_ROOT}/auth/session`, {
      method: 'POST',
      headers: await securityHeaders()
    });
    await handleResponse(response);
    /* O token antiforgery pertence à identidade da sessão atual. */
    await refreshCsrfToken();
  },

  async register(email, password) {
    const response = await fetchWithTimeout(`${API_ROOT}/auth/register`, {
      method: 'POST',
      headers: await securityHeaders({ 'Content-Type': 'application/json' }),
      body: JSON.stringify({ email, password })
    });
    const result = await handleResponse(response, false);
    await refreshCsrfToken();
    return result;
  },

  async login(email, password) {
    const response = await fetchWithTimeout(`${API_ROOT}/auth/login`, {
      method: 'POST',
      headers: await securityHeaders({ 'Content-Type': 'application/json' }),
      body: JSON.stringify({ email, password })
    });
    const result = await handleResponse(response, false);
    await refreshCsrfToken();
    return result;
  },

  async forgotPassword(email) {
    const response = await fetchWithTimeout(`${API_ROOT}/auth/forgot-password`, {
      method: 'POST',
      headers: await securityHeaders({ 'Content-Type': 'application/json' }),
      body: JSON.stringify({ email })
    });
    return handleResponse(response, false);
  },

  async resetPassword(token, newPassword) {
    const response = await fetchWithTimeout(`${API_ROOT}/auth/reset-password`, {
      method: 'POST',
      headers: await securityHeaders({ 'Content-Type': 'application/json' }),
      body: JSON.stringify({ token, newPassword })
    });
    const result = await handleResponse(response, false);
    await refreshCsrfToken();
    return result;
  },

  async recover(email, recoveryCode, newPassword) {
    const response = await fetchWithTimeout(`${API_ROOT}/auth/recover`, {
      method: 'POST',
      headers: await securityHeaders({ 'Content-Type': 'application/json' }),
      body: JSON.stringify({ email, recoveryCode, newPassword })
    });
    const result = await handleResponse(response, false);
    await refreshCsrfToken();
    return result;
  },

  async changePassword(currentPassword, newPassword) {
    const response = await fetchWithTimeout(`${API_ROOT}/auth/change-password`, {
      method: 'POST',
      headers: await securityHeaders({ 'Content-Type': 'application/json' }),
      body: JSON.stringify({ currentPassword, newPassword })
    });
    const result = await handleResponse(response, false);
    await refreshCsrfToken();
    return result;
  },

  async revokeSessions() {
    const response = await fetchWithTimeout(`${API_ROOT}/auth/revoke-sessions`, {
      method: 'POST',
      headers: await securityHeaders()
    });
    const result = await handleResponse(response);
    await refreshCsrfToken();
    return result;
  },

  async deleteAccount(password) {
    const response = await fetchWithTimeout(`${API_ROOT}/auth/account`, {
      method: 'DELETE',
      headers: await securityHeaders({ 'Content-Type': 'application/json' }),
      body: JSON.stringify({ password, confirm: true })
    });
    const result = await handleResponse(response, false);
    await refreshCsrfToken();
    return result;
  },

  async logout() {
    const response = await fetchWithTimeout(`${API_ROOT}/auth/logout`, {
      method: 'POST',
      headers: await securityHeaders()
    });
    const result = await handleResponse(response);
    await refreshCsrfToken();
    return result;
  },

  async createLink(payload) {
    const response = await fetchWithTimeout(`${API_ROOT}/links`, {
      method: 'POST',
      headers: await securityHeaders({ 'Content-Type': 'application/json' }),
      body: JSON.stringify(payload)
    });
    return handleResponse(response);
  },

  async getLinks(page = 1, pageSize = 10, filters = {}) {
    const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
    Object.entries(filters).forEach(([key, value]) => {
      if (value !== undefined && value !== null && value !== '' && value !== 'all') {
        params.set(key, String(value));
      }
    });
    const response = await fetchWithTimeout(`${API_ROOT}/links?${params}`);
    return handleResponse(response);
  },

  async getLinkStats(slug, days = 30) {
    const response = await fetchWithTimeout(`${API_ROOT}/links/${encodeURIComponent(slug)}/stats?days=${days}`);
    return handleResponse(response);
  },

  async updateLinkMetadata(slug, folder, tags, customDomain = null) {
    const response = await fetchWithTimeout(`${API_ROOT}/links/${encodeURIComponent(slug)}/metadata`, {
      method: 'PATCH',
      headers: await securityHeaders({ 'Content-Type': 'application/json' }),
      body: JSON.stringify({ folder: folder || null, tags, customDomain: customDomain || null })
    });
    return handleResponse(response);
  },

  async downloadLinksCsv() {
    const response = await fetchWithTimeout(`${API_ROOT}/links/export.csv`);
    if (!response.ok) {
      await handleResponse(response);
    }
    return response.blob();
  },

  async toggleLink(slug) {
    const response = await fetchWithTimeout(`${API_ROOT}/links/${encodeURIComponent(slug)}/toggle`, {
      method: 'PATCH',
      headers: await securityHeaders()
    });
    return handleResponse(response);
  },

  async updateLinkExpiration(slug, expiresAt) {
    const response = await fetchWithTimeout(`${API_ROOT}/links/${encodeURIComponent(slug)}/expiration`, {
      method: 'PATCH',
      headers: await securityHeaders({ 'Content-Type': 'application/json' }),
      body: JSON.stringify({ expiresAt })
    });
    return handleResponse(response);
  },

  async deleteLink(slug) {
    const response = await fetchWithTimeout(`${API_ROOT}/links/${encodeURIComponent(slug)}`, {
      method: 'DELETE',
      headers: await securityHeaders()
    });
    return handleResponse(response);
  },

  async clearAllLinks() {
    const response = await fetchWithTimeout(`${API_ROOT}/links/clear-all?confirm=true`, {
      method: 'DELETE',
      headers: await securityHeaders()
    });
    return handleResponse(response);
  }
};

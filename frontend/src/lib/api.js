const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || '';
const DEFAULT_TIMEOUT_MS = 10000;

async function fetchWithTimeout(url, options = {}, timeoutMs = DEFAULT_TIMEOUT_MS) {
  const controller = new AbortController();
  const timeoutId = setTimeout(() => controller.abort(), timeoutMs);

  try {
    const response = await fetch(url, {
      ...options,
      signal: controller.signal
    });
    return response;
  } catch (error) {
    if (error.name === 'AbortError') {
      throw new Error('A requisição excedeu o tempo limite (timeout).');
    }
    throw new Error(error.message || 'Falha de conexão com o servidor.');
  } finally {
    clearTimeout(timeoutId);
  }
}

async function handleResponse(response) {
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
      // Ignora falha de parse JSON do corpo de erro
    }
    throw new Error(errorMessage);
  }

  if (response.status === 204 || response.headers.get('content-length') === '0') {
    return {};
  }

  return response.json();
}

// Cliente centralizado de API com tratamento de erros, timeout e service discovery
export const api = {
  async createLink(payload) {
    const response = await fetchWithTimeout(`${API_BASE_URL}/api/links`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload)
    });
    return handleResponse(response);
  },

  async getLinks(page = 1, pageSize = 10) {
    const response = await fetchWithTimeout(`${API_BASE_URL}/api/links?page=${page}&pageSize=${pageSize}`);
    return handleResponse(response);
  },

  async getLinkStats(slug) {
    const response = await fetchWithTimeout(`${API_BASE_URL}/api/links/${slug}/stats`);
    return handleResponse(response);
  },

  async toggleLink(slug) {
    const response = await fetchWithTimeout(`${API_BASE_URL}/api/links/${slug}/toggle`, {
      method: 'PATCH'
    });
    return handleResponse(response);
  },

  async updateLinkExpiration(slug, expiresAt) {
    const response = await fetchWithTimeout(`${API_BASE_URL}/api/links/${slug}/expiration`, {
      method: 'PATCH',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ expiresAt })
    });
    return handleResponse(response);
  },

  async deleteLink(slug) {
    const response = await fetchWithTimeout(`${API_BASE_URL}/api/links/${slug}`, {
      method: 'DELETE'
    });
    if (!response.ok) {
      let msg = `Falha ao excluir link (${response.status})`;
      try {
        const err = await response.json();
        if (err.detail) msg = err.detail;
      } catch { }
      throw new Error(msg);
    }
  },

  async clearAllLinks() {
    const response = await fetchWithTimeout(`${API_BASE_URL}/api/links/clear-all?confirm=true`, {
      method: 'DELETE'
    });
    if (!response.ok) {
      let msg = `Falha ao limpar histórico (${response.status})`;
      try {
        const err = await response.json();
        if (err.detail) msg = err.detail;
      } catch { }
      throw new Error(msg);
    }
  }
};
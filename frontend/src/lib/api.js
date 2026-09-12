const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || '';
const API_ROOT = `${API_BASE_URL}/api/v1`;
const DEFAULT_TIMEOUT_MS = 10000;
let csrfToken = null;

async function requisitarComTempoLimite(url, options = {}, timeoutMs = DEFAULT_TIMEOUT_MS) {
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

async function tratarResposta(response, notificarNaoAutorizado = true) {
  if (!response.ok) {
    let errorMessage = `Erro HTTP ${response.status}`;
    let errorData = null;
    try {
      errorData = await response.json();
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
    error.codigo = errorData?.codigo;
    error.limite = errorData?.limite;
    if (response.status === 401 && notificarNaoAutorizado) {
      window.dispatchEvent(new CustomEvent('linkpulse:unauthorized'));
    }
    throw error;
  }

  if (response.status === 204 || response.headers.get('content-length') === '0') {
    return {};
  }

  return response.json();
}

async function atualizarTokenCsrf() {
  const response = await requisitarComTempoLimite(`${API_ROOT}/auth/csrf`);
  const data = await tratarResposta(response);
  csrfToken = data.token;
  return csrfToken;
}

async function cabecalhosSeguranca(headers = {}) {
  const token = csrfToken || await atualizarTokenCsrf();
  return { ...headers, 'X-CSRF-TOKEN': token };
}

export const api = {
  async inicializarSeguranca() {
    await atualizarTokenCsrf();
  },

  async obterSessao() {
    const response = await requisitarComTempoLimite(`${API_ROOT}/auth/session`);
    return tratarResposta(response);
  },

  async garantirSessao() {
    const response = await requisitarComTempoLimite(`${API_ROOT}/auth/session`, {
      method: 'POST',
      headers: await cabecalhosSeguranca()
    });
    await tratarResposta(response);
    /* O token antiforgery pertence à identidade da sessão atual. */
    await atualizarTokenCsrf();
  },

  async cadastrar(email, senha) {
    const response = await requisitarComTempoLimite(`${API_ROOT}/auth/register`, {
      method: 'POST',
      headers: await cabecalhosSeguranca({ 'Content-Type': 'application/json' }),
      body: JSON.stringify({ email, senha })
    });
    const result = await tratarResposta(response, false);
    await atualizarTokenCsrf();
    return result;
  },

  async entrar(email, senha) {
    const response = await requisitarComTempoLimite(`${API_ROOT}/auth/login`, {
      method: 'POST',
      headers: await cabecalhosSeguranca({ 'Content-Type': 'application/json' }),
      body: JSON.stringify({ email, senha })
    });
    const result = await tratarResposta(response, false);
    await atualizarTokenCsrf();
    return result;
  },

  async solicitarRedefinicaoSenha(email) {
    const response = await requisitarComTempoLimite(`${API_ROOT}/auth/forgot-password`, {
      method: 'POST',
      headers: await cabecalhosSeguranca({ 'Content-Type': 'application/json' }),
      body: JSON.stringify({ email })
    });
    return tratarResposta(response, false);
  },

  async redefinirSenha(token, novaSenha) {
    const response = await requisitarComTempoLimite(`${API_ROOT}/auth/reset-password`, {
      method: 'POST',
      headers: await cabecalhosSeguranca({ 'Content-Type': 'application/json' }),
      body: JSON.stringify({ token, novaSenha })
    });
    const result = await tratarResposta(response, false);
    await atualizarTokenCsrf();
    return result;
  },

  async recuperarConta(email, codigoRecuperacao, novaSenha) {
    const response = await requisitarComTempoLimite(`${API_ROOT}/auth/recover`, {
      method: 'POST',
      headers: await cabecalhosSeguranca({ 'Content-Type': 'application/json' }),
      body: JSON.stringify({ email, codigoRecuperacao, novaSenha })
    });
    const result = await tratarResposta(response, false);
    await atualizarTokenCsrf();
    return result;
  },

  async alterarSenha(senhaAtual, novaSenha) {
    const response = await requisitarComTempoLimite(`${API_ROOT}/auth/change-password`, {
      method: 'POST',
      headers: await cabecalhosSeguranca({ 'Content-Type': 'application/json' }),
      body: JSON.stringify({ senhaAtual, novaSenha })
    });
    const result = await tratarResposta(response, false);
    await atualizarTokenCsrf();
    return result;
  },

  async revogarSessoes() {
    const response = await requisitarComTempoLimite(`${API_ROOT}/auth/revoke-sessions`, {
      method: 'POST',
      headers: await cabecalhosSeguranca()
    });
    const result = await tratarResposta(response);
    await atualizarTokenCsrf();
    return result;
  },

  async excluirConta(senha) {
    const response = await requisitarComTempoLimite(`${API_ROOT}/auth/account`, {
      method: 'DELETE',
      headers: await cabecalhosSeguranca({ 'Content-Type': 'application/json' }),
      body: JSON.stringify({ senha, confirmar: true })
    });
    const result = await tratarResposta(response, false);
    await atualizarTokenCsrf();
    return result;
  },

  async sair() {
    const response = await requisitarComTempoLimite(`${API_ROOT}/auth/logout`, {
      method: 'POST',
      headers: await cabecalhosSeguranca()
    });
    const result = await tratarResposta(response);
    await atualizarTokenCsrf();
    return result;
  },

  async criarLink(payload) {
    const response = await requisitarComTempoLimite(`${API_ROOT}/links`, {
      method: 'POST',
      headers: await cabecalhosSeguranca({ 'Content-Type': 'application/json' }),
      body: JSON.stringify(payload)
    });
    return tratarResposta(response);
  },

  async obterLinks(pagina = 1, tamanhoPagina = 10, filtros = {}) {
    const params = new URLSearchParams({
      pagina: String(pagina),
      tamanhoPagina: String(tamanhoPagina)
    });
    Object.entries(filtros).forEach(([key, value]) => {
      if (value !== undefined && value !== null && value !== '' && value !== 'all') {
        params.set(key, String(value));
      }
    });
    const response = await requisitarComTempoLimite(`${API_ROOT}/links?${params}`);
    return tratarResposta(response);
  },

  async obterEstatisticasLink(slug, dias = 30) {
    const response = await requisitarComTempoLimite(`${API_ROOT}/links/${encodeURIComponent(slug)}/stats?dias=${dias}`);
    return tratarResposta(response);
  },

  async atualizarMetadadosLink(slug, pasta, etiquetas, dominioPersonalizado = null) {
    const response = await requisitarComTempoLimite(`${API_ROOT}/links/${encodeURIComponent(slug)}/metadata`, {
      method: 'PATCH',
      headers: await cabecalhosSeguranca({ 'Content-Type': 'application/json' }),
      body: JSON.stringify({
        pasta: pasta || null,
        etiquetas,
        dominioPersonalizado: dominioPersonalizado || null
      })
    });
    return tratarResposta(response);
  },

  async baixarLinksCsv() {
    const response = await requisitarComTempoLimite(`${API_ROOT}/links/export.csv`);
    if (!response.ok) {
      await tratarResposta(response);
    }
    return response.blob();
  },

  async alternarLink(slug) {
    const response = await requisitarComTempoLimite(`${API_ROOT}/links/${encodeURIComponent(slug)}/toggle`, {
      method: 'PATCH',
      headers: await cabecalhosSeguranca()
    });
    return tratarResposta(response);
  },

  async atualizarExpiracaoLink(slug, expiraEm) {
    const response = await requisitarComTempoLimite(`${API_ROOT}/links/${encodeURIComponent(slug)}/expiration`, {
      method: 'PATCH',
      headers: await cabecalhosSeguranca({ 'Content-Type': 'application/json' }),
      body: JSON.stringify({ expiraEm })
    });
    return tratarResposta(response);
  },

  async excluirLink(slug) {
    const response = await requisitarComTempoLimite(`${API_ROOT}/links/${encodeURIComponent(slug)}`, {
      method: 'DELETE',
      headers: await cabecalhosSeguranca()
    });
    return tratarResposta(response);
  },

  async excluirTodosLinks() {
    const response = await requisitarComTempoLimite(`${API_ROOT}/links/clear-all?confirmar=true`, {
      method: 'DELETE',
      headers: await cabecalhosSeguranca()
    });
    return tratarResposta(response);
  }
};

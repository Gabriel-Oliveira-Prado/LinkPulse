const API_BASE_URL = import.meta.env?.VITE_API_BASE_URL || '';
export const API_ROOT = `${API_BASE_URL}/api/v1`;

const DEFAULT_TIMEOUT_MS = 10000;
let csrfToken = null;

export async function requisitarComTempoLimite(url, options = {}, timeoutMs = DEFAULT_TIMEOUT_MS) {
  const controller = new AbortController();
  const timeoutId = setTimeout(() => controller.abort(), timeoutMs);

  try {
    return await fetch(url, {
      credentials: 'include',
      ...options,
      signal: options.signal
        ? AbortSignal.any([options.signal, controller.signal])
        : controller.signal
    });
  } catch (error) {
    if (options.signal?.aborted) throw error;

    if (error.name === 'AbortError') {
      throw new Error('A requisição excedeu o tempo limite (timeout).', { cause: error });
    }

    throw new Error(error.message || 'Falha de conexão com o servidor.', { cause: error });
  } finally {
    clearTimeout(timeoutId);
  }
}

export async function tratarResposta(response, notificarNaoAutorizado = true) {
  if (!response.ok) {
    let errorMessage = `Erro HTTP ${response.status}`;
    let errorData = null;

    try {
      errorData = await response.json();
      if (errorData.detail) {
        errorMessage = errorData.detail;
      } else if (errorData.errors) {
        errorMessage = Object.values(errorData.errors).flat()[0] || errorData.title || errorMessage;
      } else if (errorData.title) {
        errorMessage = errorData.title;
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

export async function atualizarTokenCsrf() {
  const response = await requisitarComTempoLimite(`${API_ROOT}/auth/csrf`);
  const data = await tratarResposta(response);
  csrfToken = data.token;
  return csrfToken;
}

export async function cabecalhosSeguranca(headers = {}) {
  const token = csrfToken || await atualizarTokenCsrf();
  return { ...headers, 'X-CSRF-TOKEN': token };
}

export async function getJson(path, options = {}) {
  const response = await requisitarComTempoLimite(`${API_ROOT}${path}`, options);
  return tratarResposta(response);
}

export async function sendJson(path, method, body, { notificarNaoAutorizado = true } = {}) {
  const response = await requisitarComTempoLimite(`${API_ROOT}${path}`, {
    method,
    headers: await cabecalhosSeguranca(body === undefined ? {} : { 'Content-Type': 'application/json' }),
    body: body === undefined ? undefined : JSON.stringify(body)
  });
  return tratarResposta(response, notificarNaoAutorizado);
}

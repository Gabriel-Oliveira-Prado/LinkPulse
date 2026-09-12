import { API_ROOT, cabecalhosSeguranca, requisitarComTempoLimite, tratarResposta } from './client.js';

export const linksApi = {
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
